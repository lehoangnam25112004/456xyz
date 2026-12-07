using _456xyz.Data;
using _456xyz.Models;
using _456xyz.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace _456xyz.Controllers;

[Authorize]
public class WarehouseController(ApplicationDbContext dbContext) : Controller
{
    private const int PageSize = 10;

    [HttpGet]
    public async Task<IActionResult> Index(string? searchTerm, int page = 1)
    {
        return View(await BuildListAsync(searchTerm, page));
    }

    [HttpGet]
    public async Task<IActionResult> Table(string? searchTerm, int page = 1)
    {
        return PartialView("_WarehouseTable", await BuildListAsync(searchTerm, page));
    }

    [HttpGet]
    public IActionResult Create()
    {
        return PartialView("_CreateModal", new WarehouseFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(WarehouseFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return ValidationFailure();
        }

        NormalizeAndValidate(model);
        if (!ModelState.IsValid)
        {
            return ValidationFailure();
        }

        if (await dbContext.Warehouses.AnyAsync(warehouse => warehouse.Code == model.Code))
        {
            ModelState.AddModelError(nameof(model.Code), "Mã kho đã tồn tại.");
            return ValidationFailure();
        }

        var warehouse = new Warehouse
        {
            Code = model.Code,
            Name = model.Name,
            Location = model.Location,
            IsActive = model.IsActive
        };

        dbContext.Warehouses.Add(warehouse);
        await dbContext.SaveChangesAsync();

        return Ok(new { message = "Đã thêm kho chứa." });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var warehouse = await dbContext.Warehouses
            .AsNoTracking()
            .Where(item => item.Id == id)
            .Select(item => new WarehouseDetailViewModel
            {
                Id = item.Id,
                Code = item.Code,
                Name = item.Name,
                Location = item.Location,
                IsActive = item.IsActive,
                EquipmentCount = item.Equipment.Count()
            })
            .SingleOrDefaultAsync();

        return warehouse is null ? NotFound() : PartialView("_DetailModal", warehouse);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var warehouse = await dbContext.Warehouses
            .AsNoTracking()
            .Where(item => item.Id == id)
            .Select(item => new WarehouseFormViewModel
            {
                Id = item.Id,
                Code = item.Code,
                Name = item.Name,
                Location = item.Location,
                IsActive = item.IsActive
            })
            .SingleOrDefaultAsync();

        return warehouse is null ? NotFound() : PartialView("_EditModal", warehouse);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, WarehouseFormViewModel model)
    {
        if (id != model.Id)
        {
            ModelState.AddModelError(nameof(model.Id), "Thông tin kho không hợp lệ.");
            return ValidationFailure("Không thể cập nhật kho chứa.");
        }

        if (!ModelState.IsValid)
        {
            return ValidationFailure();
        }

        NormalizeAndValidate(model);
        if (!ModelState.IsValid)
        {
            return ValidationFailure();
        }

        var warehouse = await dbContext.Warehouses.FindAsync(id);
        if (warehouse is null)
        {
            return NotFound();
        }

        if (await dbContext.Warehouses.AnyAsync(item => item.Id != id && item.Code == model.Code))
        {
            ModelState.AddModelError(nameof(model.Code), "Mã kho đã tồn tại.");
            return ValidationFailure();
        }

        warehouse.Code = model.Code;
        warehouse.Name = model.Name;
        warehouse.Location = model.Location;
        warehouse.IsActive = model.IsActive;

        await dbContext.SaveChangesAsync();
        return Ok(new { message = "Đã cập nhật kho chứa." });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var warehouse = await dbContext.Warehouses
            .AsNoTracking()
            .Where(item => item.Id == id)
            .Select(item => new WarehouseDeleteViewModel
            {
                Id = item.Id,
                Code = item.Code,
                Name = item.Name,
                EquipmentCount = item.Equipment.Count()
            })
            .SingleOrDefaultAsync();

        return warehouse is null ? NotFound() : PartialView("_DeleteModal", warehouse);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var warehouse = await dbContext.Warehouses.FindAsync(id);
        if (warehouse is null)
        {
            return NotFound();
        }

        if (await dbContext.Equipment.AnyAsync(equipment => equipment.WarehouseId == id))
        {
            const string message = "Không thể xóa kho đang có thiết bị.";
            return BadRequest(new
            {
                message,
                errors = new Dictionary<string, string[]> { [string.Empty] = [message] }
            });
        }

        dbContext.Warehouses.Remove(warehouse);
        await dbContext.SaveChangesAsync();

        return Ok(new { message = "Đã xóa kho chứa." });
    }

    private async Task<WarehouseListViewModel> BuildListAsync(string? searchTerm, int page)
    {
        var normalizedSearch = searchTerm?.Trim() ?? string.Empty;
        var query = dbContext.Warehouses.AsNoTracking().AsQueryable();

        if (normalizedSearch.Length > 0)
        {
            query = query.Where(warehouse =>
                warehouse.Code.Contains(normalizedSearch) ||
                warehouse.Name.Contains(normalizedSearch) ||
                warehouse.Location.Contains(normalizedSearch));
        }

        var totalItems = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalItems / (double)PageSize));
        var currentPage = Math.Clamp(page, 1, totalPages);
        var items = await query
            .OrderBy(warehouse => warehouse.Code)
            .Skip((currentPage - 1) * PageSize)
            .Take(PageSize)
            .Select(warehouse => new WarehouseRowViewModel
            {
                Id = warehouse.Id,
                Code = warehouse.Code,
                Name = warehouse.Name,
                Location = warehouse.Location,
                IsActive = warehouse.IsActive,
                EquipmentCount = warehouse.Equipment.Count()
            })
            .ToListAsync();

        return new WarehouseListViewModel
        {
            SearchTerm = normalizedSearch,
            CurrentPage = currentPage,
            TotalPages = totalPages,
            TotalItems = totalItems,
            Items = items
        };
    }

    private void NormalizeAndValidate(WarehouseFormViewModel model)
    {
        model.Code = model.Code.Trim().ToUpperInvariant();
        model.Name = model.Name.Trim();
        model.Location = model.Location.Trim();

        if (model.Code.Length == 0)
        {
            ModelState.AddModelError(nameof(model.Code), "Vui lòng nhập mã kho.");
        }

        if (model.Name.Length == 0)
        {
            ModelState.AddModelError(nameof(model.Name), "Vui lòng nhập tên kho.");
        }

        if (model.Location.Length == 0)
        {
            ModelState.AddModelError(nameof(model.Location), "Vui lòng nhập địa điểm.");
        }
    }

    private BadRequestObjectResult ValidationFailure(string message = "Vui lòng kiểm tra dữ liệu.")
    {
        var errors = ModelState
            .Where(entry => entry.Value?.Errors.Count > 0)
            .ToDictionary(
                entry => entry.Key,
                entry => entry.Value!.Errors
                    .Select(error => string.IsNullOrWhiteSpace(error.ErrorMessage)
                        ? "Giá trị không hợp lệ."
                        : error.ErrorMessage)
                    .ToArray());

        return BadRequest(new { message, errors });
    }
}
