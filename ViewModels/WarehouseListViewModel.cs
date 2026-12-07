namespace _456xyz.ViewModels;

public class WarehouseListViewModel
{
    public string SearchTerm { get; init; } = string.Empty;

    public int CurrentPage { get; init; }

    public int TotalPages { get; init; }

    public int TotalItems { get; init; }

    public IReadOnlyList<WarehouseRowViewModel> Items { get; init; } = [];
}

public class WarehouseRowViewModel
{
    public int Id { get; init; }

    public string Code { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public string Location { get; init; } = string.Empty;

    public bool IsActive { get; init; }

    public int EquipmentCount { get; init; }
}
