namespace _456xyz.ViewModels;

public static class ImportEntityNames
{
    public const string Equipment = "Equipment";
    public const string Warehouse = "Warehouse";
}

public class ImportPageViewModel
{
    public string Entity { get; set; } = ImportEntityNames.Equipment;

    public string? ErrorMessage { get; set; }

    public string? SuccessMessage { get; set; }

    public ImportPreviewViewModel? Preview { get; set; }
}

public class ImportPreviewViewModel
{
    public string Entity { get; set; } = string.Empty;

    public string Token { get; set; } = string.Empty;

    public int TotalRows { get; set; }

    public int ValidRows { get; set; }

    public int ErrorRows { get; set; }

    public int ExistingDuplicates { get; set; }

    public IReadOnlyList<ImportPreviewRowViewModel> Rows { get; set; } = [];

    public bool CanConfirm => ErrorRows == 0 && ValidRows > 0 && Token.Length > 0;
}

public class ImportPreviewRowViewModel
{
    public int RowNumber { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Details { get; set; } = string.Empty;

    public bool IsValid { get; set; }

    public bool IsDuplicate { get; set; }

    public string? ErrorMessage { get; set; }
}
