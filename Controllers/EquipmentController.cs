using _456xyz.Data;
using _456xyz.Models;
using _456xyz.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;




namespace _456xyz.Controllers;

[Authorize]
public class EquipmentController(ApplicationDbContext dbContext) : Controller
{
    private const int PageSize = 10;

    [HttpGet]
    public async Task<IActionResult> Index(string? searchTerm, int? warehouseId, int page = 1)
    {
        return View(await BuildListAsync(searchTerm, warehouseId, page));
    }

    [HttpGet]
    public async Task<IActionResult> Table(string? searchTerm, int? warehouseId, int page = 1)
    {
        return PartialView("_EquipmentTable", await BuildListAsync(searchTerm, warehouseId, page));
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        return PartialView("_CreateModal", new EquipmentFormViewModel
        {
            WarehouseOptions = await GetWarehouseOptionsAsync()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(EquipmentFormViewModel model)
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

        if (!await dbContext.Warehouses.AnyAsync(warehouse => warehouse.Id == model.WarehouseId))
        {
            ModelState.AddModelError(nameof(model.WarehouseId), "Kho chứa không tồn tại.");
            return ValidationFailure();
        }

        if (await dbContext.Equipment.AnyAsync(equipment => equipment.Code == model.Code))
        {
            ModelState.AddModelError(nameof(model.Code), "Mã thiết bị đã tồn tại.");
            return ValidationFailure();
        }

        dbContext.Equipment.Add(new Equipment
        {
            Code = model.Code,
            Name = model.Name,
            Manufacturer = model.Manufacturer,
            UnitPrice = model.UnitPrice,
            StockQuantity = model.StockQuantity,
            WarehouseId = model.WarehouseId
        });
        await dbContext.SaveChangesAsync();

        return Ok(new { message = "Đã thêm thiết bị." });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var equipment = await dbContext.Equipment
            .AsNoTracking()
            .Where(item => item.Id == id)
            .Select(item => new EquipmentDetailViewModel
            {
                Id = item.Id,
                Code = item.Code,
                Name = item.Name,
                Manufacturer = item.Manufacturer,
                UnitPrice = item.UnitPrice,
                StockQuantity = item.StockQuantity,
                WarehouseCode = item.Warehouse.Code,
                WarehouseName = item.Warehouse.Name,
                WarehouseLocation = item.Warehouse.Location
            })
            .SingleOrDefaultAsync();

        return equipment is null ? NotFound() : PartialView("_DetailModal", equipment);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var equipment = await dbContext.Equipment
            .AsNoTracking()
            .Where(item => item.Id == id)
            .Select(item => new EquipmentFormViewModel
            {
                Id = item.Id,
                Code = item.Code,
                Name = item.Name,
                Manufacturer = item.Manufacturer,
                UnitPrice = item.UnitPrice,
                StockQuantity = item.StockQuantity,
                WarehouseId = item.WarehouseId
            })
            .SingleOrDefaultAsync();

        if (equipment is null)
        {
            return NotFound();
        }

        return PartialView("_EditModal", new EquipmentFormViewModel
        {
            Id = equipment.Id,
            Code = equipment.Code,
            Name = equipment.Name,
            Manufacturer = equipment.Manufacturer,
            UnitPrice = equipment.UnitPrice,
            StockQuantity = equipment.StockQuantity,
            WarehouseId = equipment.WarehouseId,
            WarehouseOptions = await GetWarehouseOptionsAsync(equipment.WarehouseId)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, EquipmentFormViewModel model)
    {
        if (id != model.Id)
        {
            ModelState.AddModelError(nameof(model.Id), "Thông tin thiết bị không hợp lệ.");
            return ValidationFailure("Không thể cập nhật thiết bị.");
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

        var equipment = await dbContext.Equipment.FindAsync(id);
        if (equipment is null)
        {
            return NotFound();
        }

        if (!await dbContext.Warehouses.AnyAsync(warehouse => warehouse.Id == model.WarehouseId))
        {
            ModelState.AddModelError(nameof(model.WarehouseId), "Kho chứa không tồn tại.");
            return ValidationFailure();
        }

        if (await dbContext.Equipment.AnyAsync(item => item.Id != id && item.Code == model.Code))
        {
            ModelState.AddModelError(nameof(model.Code), "Mã thiết bị đã tồn tại.");
            return ValidationFailure();
        }

        equipment.Code = model.Code;
        equipment.Name = model.Name;
        equipment.Manufacturer = model.Manufacturer;
        equipment.UnitPrice = model.UnitPrice;
        equipment.StockQuantity = model.StockQuantity;
        equipment.WarehouseId = model.WarehouseId;

        await dbContext.SaveChangesAsync();
        return Ok(new { message = "Đã cập nhật thiết bị." });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var equipment = await dbContext.Equipment
            .AsNoTracking()
            .Where(item => item.Id == id)
            .Select(item => new EquipmentDeleteViewModel
            {
                Id = item.Id,
                Code = item.Code,
                Name = item.Name,
                WarehouseName = item.Warehouse.Name
            })
            .SingleOrDefaultAsync();

        return equipment is null ? NotFound() : PartialView("_DeleteModal", equipment);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var equipment = await dbContext.Equipment.FindAsync(id);
        if (equipment is null)
        {
            return NotFound();
        }

        dbContext.Equipment.Remove(equipment);
        await dbContext.SaveChangesAsync();

        return Ok(new { message = "Đã xóa thiết bị." });
    }

    private async Task<EquipmentListViewModel> BuildListAsync(string? searchTerm, int? warehouseId, int page)
    {
        var normalizedSearch = searchTerm?.Trim() ?? string.Empty;
        var query = dbContext.Equipment.AsNoTracking().AsQueryable();

        if (normalizedSearch.Length > 0)
        {
            query = query.Where(equipment =>
                equipment.Code.Contains(normalizedSearch) ||
                equipment.Name.Contains(normalizedSearch) ||
                equipment.Manufacturer.Contains(normalizedSearch) ||
                equipment.Warehouse.Code.Contains(normalizedSearch) ||
                equipment.Warehouse.Name.Contains(normalizedSearch));
        }

        if (warehouseId.HasValue)
        {
            query = query.Where(equipment => equipment.WarehouseId == warehouseId.Value);
        }

        var totalItems = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalItems / (double)PageSize));
        var currentPage = Math.Clamp(page, 1, totalPages);
        var items = await query
            .OrderBy(equipment => equipment.Code)
            .Skip((currentPage - 1) * PageSize)
            .Take(PageSize)
            .Select(equipment => new EquipmentRowViewModel
            {
                Id = equipment.Id,
                Code = equipment.Code,
                Name = equipment.Name,
                Manufacturer = equipment.Manufacturer,
                UnitPrice = equipment.UnitPrice,
                StockQuantity = equipment.StockQuantity,
                WarehouseCode = equipment.Warehouse.Code,
                WarehouseName = equipment.Warehouse.Name
            })
            .ToListAsync();

        return new EquipmentListViewModel
        {
            SearchTerm = normalizedSearch,
            SelectedWarehouseId = warehouseId,
            CurrentPage = currentPage,
            TotalPages = totalPages,
            TotalItems = totalItems,
            WarehouseOptions = await GetWarehouseOptionsAsync(warehouseId),
            Items = items
        };
    }

    private async Task<IReadOnlyList<SelectListItem>> GetWarehouseOptionsAsync(int? selectedWarehouseId = null)
    {
        var warehouses = await dbContext.Warehouses
            .AsNoTracking()
            .OrderBy(warehouse => warehouse.Code)
            .Select(warehouse => new
            {
                warehouse.Id,
                warehouse.Code,
                warehouse.Name,
                warehouse.IsActive
            })
            .ToListAsync();

        return warehouses
            .Select(warehouse => new SelectListItem
            {
                Value = warehouse.Id.ToString(),
                Text = $"{warehouse.Code} - {warehouse.Name}{(warehouse.IsActive ? string.Empty : " (Ngừng hoạt động)")}",
                Selected = selectedWarehouseId == warehouse.Id
            })
            .ToList();
    }

    private void NormalizeAndValidate(EquipmentFormViewModel model)
    {
        model.Code = model.Code.Trim().ToUpperInvariant();
        model.Name = model.Name.Trim();
        model.Manufacturer = model.Manufacturer.Trim();

        if (model.Code.Length == 0)
        {
            ModelState.AddModelError(nameof(model.Code), "Vui lòng nhập mã thiết bị.");
        }

        if (model.Name.Length == 0)
        {
            ModelState.AddModelError(nameof(model.Name), "Vui lòng nhập tên thiết bị.");
        }

        if (model.Manufacturer.Length == 0)
        {
            ModelState.AddModelError(nameof(model.Manufacturer), "Vui lòng nhập hãng sản xuất.");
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
