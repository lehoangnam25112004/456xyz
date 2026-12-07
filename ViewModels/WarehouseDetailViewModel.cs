namespace _456xyz.ViewModels;

public class WarehouseDetailViewModel
{
    public int Id { get; init; }

    public string Code { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public string Location { get; init; } = string.Empty;

    public bool IsActive { get; init; }

    public int EquipmentCount { get; init; }
}

public class WarehouseDeleteViewModel
{
    public int Id { get; init; }

    public string Code { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public int EquipmentCount { get; init; }
}
