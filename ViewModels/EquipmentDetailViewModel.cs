namespace _456xyz.ViewModels;

public class EquipmentDetailViewModel
{
    public int Id { get; init; }

    public string Code { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public string Manufacturer { get; init; } = string.Empty;

    public decimal UnitPrice { get; init; }

    public int StockQuantity { get; init; }

    public string WarehouseCode { get; init; } = string.Empty;

    public string WarehouseName { get; init; } = string.Empty;

    public string WarehouseLocation { get; init; } = string.Empty;
}

public class EquipmentDeleteViewModel
{
    public int Id { get; init; }

    public string Code { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public string WarehouseName { get; init; } = string.Empty;
}
