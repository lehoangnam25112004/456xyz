using Microsoft.AspNetCore.Mvc.Rendering;

namespace _456xyz.ViewModels;

public class EquipmentListViewModel
{
    public string SearchTerm { get; init; } = string.Empty;

    public int? SelectedWarehouseId { get; init; }

    public int CurrentPage { get; init; }

    public int TotalPages { get; init; }

    public int TotalItems { get; init; }

    public IReadOnlyList<SelectListItem> WarehouseOptions { get; init; } = [];

    public IReadOnlyList<EquipmentRowViewModel> Items { get; init; } = [];
}

public class EquipmentRowViewModel
{
    public int Id { get; init; }

    public string Code { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public string Manufacturer { get; init; } = string.Empty;

    public decimal UnitPrice { get; init; }

    public int StockQuantity { get; init; }

    public string WarehouseCode { get; init; } = string.Empty;

    public string WarehouseName { get; init; } = string.Empty;
}
