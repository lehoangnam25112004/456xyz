using System.Security.Claims;
using _456xyz.Services;
using _456xyz.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace _456xyz.Controllers;

[Authorize]
public class ImportController(ExcelImportService importService) : Controller
{
    private const string ExcelContentType =
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    [HttpGet]
    public IActionResult Index(string entity = ImportEntityNames.Equipment)
    {
        var viewModel = new ImportPageViewModel
        {
            Entity = ExcelImportService.IsSupportedEntity(entity)
                ? CanonicalEntity(entity)
                : ImportEntityNames.Equipment
        };
        if (!ExcelImportService.IsSupportedEntity(entity))
        {
            viewModel.ErrorMessage = "Loại dữ liệu cần nhập không hợp lệ.";
        }

        viewModel.SuccessMessage = TempData["ImportSuccess"] as string;
        return View(viewModel);
    }

    [HttpGet]
    public IActionResult Template(string entity)
    {
        if (!ExcelImportService.IsSupportedEntity(entity))
        {
            return BadRequest(new { message = "Loại dữ liệu cần nhập không hợp lệ." });
        }

        var normalizedEntity = CanonicalEntity(entity);
        var fileName = normalizedEntity == ImportEntityNames.Equipment
            ? "equipment-template.xlsx"
            : "warehouse-template.xlsx";
        return File(importService.CreateTemplate(normalizedEntity), ExcelContentType, fileName);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> Preview(string entity, IFormFile? file)
    {
        var normalizedEntity = ExcelImportService.IsSupportedEntity(entity)
            ? CanonicalEntity(entity)
            : ImportEntityNames.Equipment;
        var viewModel = new ImportPageViewModel { Entity = normalizedEntity };
        if (!ExcelImportService.IsSupportedEntity(entity))
        {
            viewModel.ErrorMessage = "Loại dữ liệu cần nhập không hợp lệ.";
            return View("Index", viewModel);
        }

        var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(ownerId))
        {
            return Challenge();
        }

        try
        {
            viewModel.Preview = await importService.PreviewAsync(file, normalizedEntity, ownerId);
        }
        catch (ExcelImportException exception)
        {
            viewModel.ErrorMessage = exception.Message;
        }

        return View("Index", viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirm(string token, string entity, string mode)
    {
        var normalizedEntity = ExcelImportService.IsSupportedEntity(entity)
            ? CanonicalEntity(entity)
            : ImportEntityNames.Equipment;
        var viewModel = new ImportPageViewModel { Entity = normalizedEntity };
        if (!ExcelImportService.IsSupportedEntity(entity))
        {
            viewModel.ErrorMessage = "Loại dữ liệu cần nhập không hợp lệ.";
            return View("Index", viewModel);
        }

        if (!Enum.TryParse<ExcelImportMode>(mode, true, out var importMode) ||
            !Enum.IsDefined(importMode))
        {
            viewModel.ErrorMessage = "Chế độ nhập dữ liệu không hợp lệ.";
            return View("Index", viewModel);
        }

        var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(ownerId))
        {
            return Challenge();
        }

        try
        {
            var result = await importService.ConfirmAsync(token, ownerId, normalizedEntity, importMode);
            TempData["ImportSuccess"] = result.Message;
            return RedirectToAction(nameof(Index), new { entity = normalizedEntity });
        }
        catch (ExcelImportException exception)
        {
            viewModel.ErrorMessage = exception.Message;
            return View("Index", viewModel);
        }
    }

    private static string CanonicalEntity(string entity)
    {
        return string.Equals(entity, ImportEntityNames.Warehouse, StringComparison.OrdinalIgnoreCase)
            ? ImportEntityNames.Warehouse
            : ImportEntityNames.Equipment;
    }
}
