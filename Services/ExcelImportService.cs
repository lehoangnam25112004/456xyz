using System.Globalization;
using System.IO.Compression;
using _456xyz.Data;
using _456xyz.Models;
using _456xyz.ViewModels;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace _456xyz.Services;

public enum ExcelImportMode
{
    Append,
    Overwrite
}

public sealed record ExcelImportResult(
    string Entity,
    int Added,
    int Updated,
    int Skipped)
{
    public string Message
    {
        get
        {
            var entityLabel = Entity == ImportEntityNames.Equipment ? "thiết bị" : "kho";
            return $"Đã thêm {Added} {entityLabel}, cập nhật {Updated}, bỏ qua {Skipped} dòng trùng mã.";
        }
    }
}

public sealed class ExcelImportException(string message, Exception? innerException = null)
    : Exception(message, innerException);

public sealed class ExcelImportService(
    ApplicationDbContext dbContext,
    IMemoryCache memoryCache,
    ILogger<ExcelImportService> logger)
{
    private const long MaximumFileSize = 5 * 1024 * 1024;
    private const int MaximumDataRows = 2000;
    private static readonly TimeSpan PreviewLifetime = TimeSpan.FromMinutes(20);
    private const string CacheKeyPrefix = "excel-import-preview:";

    private static readonly string[] EquipmentHeaders =
    [
        "Code",
        "Name",
        "Manufacturer",
        "UnitPrice",
        "StockQuantity",
        "WarehouseCode"
    ];

    private static readonly string[] WarehouseHeaders =
    [
        "Code",
        "Name",
        "Location",
        "IsActive"
    ];

    public async Task<ImportPreviewViewModel> PreviewAsync(
        IFormFile? file,
        string entity,
        string ownerId)
    {
        memoryCache.Remove(CacheKeyPrefix + ownerId);
        var normalizedEntity = NormalizeEntity(entity);
        ValidateFile(file);

        using var stream = file!.OpenReadStream();
        using var workbook = LoadWorkbook(stream);
        var worksheet = workbook.Worksheets.FirstOrDefault()
            ?? throw new ExcelImportException("Tệp Excel không có trang tính.");
        var requiredHeaders = normalizedEntity == ImportEntityNames.Equipment
            ? EquipmentHeaders
            : WarehouseHeaders;
        var headers = ReadHeaders(worksheet);
        var missingHeaders = requiredHeaders
            .Where(header => !headers.ContainsKey(header))
            .ToArray();
        if (missingHeaders.Length > 0)
        {
            throw new ExcelImportException(
                $"Thiếu cột bắt buộc: {string.Join(", ", missingHeaders)}.");
        }

        var lastRow = worksheet.LastRowUsed()?.RowNumber() ?? 1;
        if (lastRow <= 1)
        {
            throw new ExcelImportException("Tệp Excel chưa có dòng dữ liệu.");
        }

        if (lastRow - 1 > MaximumDataRows)
        {
            throw new ExcelImportException($"Mỗi lần chỉ nhập tối đa {MaximumDataRows} dòng.");
        }

        return normalizedEntity == ImportEntityNames.Equipment
            ? await PreviewEquipmentAsync(worksheet, headers, lastRow, ownerId)
            : await PreviewWarehouseAsync(worksheet, headers, lastRow, ownerId);
    }

    public async Task<ExcelImportResult> ConfirmAsync(
        string token,
        string ownerId,
        string entity,
        ExcelImportMode mode)
    {
        var normalizedEntity = NormalizeEntity(entity);
        var cacheKey = CacheKeyPrefix + ownerId;
        if (!memoryCache.TryGetValue<PendingImport>(cacheKey, out var pending) ||
            pending is null ||
            pending.Token != token ||
            pending.OwnerId != ownerId ||
            pending.Entity != normalizedEntity)
        {
            throw new ExcelImportException("Bản xem trước đã hết hạn hoặc không hợp lệ. Hãy tải lại tệp.");
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync();
        ExcelImportResult result;
        try
        {
            result = normalizedEntity == ImportEntityNames.Equipment
                ? await ApplyEquipmentAsync(pending.EquipmentRows, mode)
                : await ApplyWarehousesAsync(pending.WarehouseRows, mode);
            await dbContext.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (DbUpdateException exception)
        {
            await transaction.RollbackAsync();
            logger.LogWarning(exception, "Excel import conflicted with current database data.");
            throw new ExcelImportException(
                "Dữ liệu đã thay đổi trong lúc xác nhận. Không có dòng nào được ghi; hãy tải lại tệp.",
                exception);
        }

        memoryCache.Remove(cacheKey);
        return result;
    }

    public byte[] CreateTemplate(string entity)
    {
        var normalizedEntity = NormalizeEntity(entity);
        var headers = normalizedEntity == ImportEntityNames.Equipment
            ? EquipmentHeaders
            : WarehouseHeaders;
        var fileName = normalizedEntity == ImportEntityNames.Equipment
            ? "equipment-template.xlsx"
            : "warehouse-template.xlsx";

        using var workbook = new XLWorkbook();
        var dataSheet = workbook.Worksheets.Add("Data");
        WriteHeader(dataSheet, headers);
        dataSheet.SheetView.FreezeRows(1);
        dataSheet.Range(1, 1, 1, headers.Length).SetAutoFilter();
        dataSheet.Columns().AdjustToContents();

        var guideSheet = workbook.Worksheets.Add("Instructions");
        guideSheet.Cell(1, 1).Value = $"Mẫu nhập { (normalizedEntity == ImportEntityNames.Equipment ? "thiết bị" : "kho") }";
        guideSheet.Cell(2, 1).Value = "Nhập dữ liệu trên trang Data, bắt đầu từ dòng 2. Không đổi tên hoặc xóa các cột tiêu đề.";
        guideSheet.Cell(3, 1).Value = "Mã phải duy nhất trong tệp. Dòng thiết bị cần dùng mã kho đã tồn tại.";
        guideSheet.Cell(5, 1).Value = "Ví dụ:";
        for (var index = 0; index < headers.Length; index++)
        {
            guideSheet.Cell(6, index + 1).Value = headers[index];
        }

        var sampleValues = normalizedEntity == ImportEntityNames.Equipment
            ? new object[] { "EQ-EXAMPLE-001", "Bàn phím mẫu", "Example", 250000m, 10, "WH-HN-01" }
            : new object[] { "WH-EXAMPLE-01", "Kho mẫu", "Hà Nội", true };
        for (var index = 0; index < sampleValues.Length; index++)
        {
            guideSheet.Cell(7, index + 1).Value =
                XLCellValue.FromObject(sampleValues[index], CultureInfo.InvariantCulture);
        }

        guideSheet.Columns().AdjustToContents();
        guideSheet.Column(1).Width = Math.Max(guideSheet.Column(1).Width, 55);
        using var output = new MemoryStream();
        workbook.SaveAs(output);
        return output.ToArray();
    }

    public static bool IsSupportedEntity(string? entity)
    {
        return string.Equals(entity, ImportEntityNames.Equipment, StringComparison.OrdinalIgnoreCase) ||
               string.Equals(entity, ImportEntityNames.Warehouse, StringComparison.OrdinalIgnoreCase);
    }

    private async Task<ImportPreviewViewModel> PreviewEquipmentAsync(
        IXLWorksheet worksheet,
        IReadOnlyDictionary<string, int> headers,
        int lastRow,
        string ownerId)
    {
        var rows = new List<ParsedRow<EquipmentImportRecord>>();
        for (var rowNumber = 2; rowNumber <= lastRow; rowNumber++)
        {
            if (IsEmptyRow(worksheet, rowNumber, headers, EquipmentHeaders))
            {
                continue;
            }

            rows.Add(ParseEquipmentRow(worksheet, rowNumber, headers));
        }

        EnsureRowsPresent(rows.Count);
        MarkDuplicateCodes(rows);
        var warehouseCodes = rows
            .Where(row => row.Errors.Count == 0)
            .Select(row => row.Data.WarehouseCode)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var knownWarehouseCodes = (await dbContext.Warehouses
                .AsNoTracking()
                .Where(warehouse => warehouseCodes.Contains(warehouse.Code))
                .Select(warehouse => warehouse.Code)
                .ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var row in rows.Where(row => row.Errors.Count == 0))
        {
            if (!knownWarehouseCodes.Contains(row.Data.WarehouseCode))
            {
                row.Errors.Add($"Không tìm thấy kho '{row.Data.WarehouseCode}'.");
            }
        }

        var codes = rows
            .Where(row => row.Errors.Count == 0)
            .Select(row => row.Code)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var existingCodes = (await dbContext.Equipment
                .AsNoTracking()
                .Where(equipment => codes.Contains(equipment.Code))
                .Select(equipment => equipment.Code)
                .ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var row in rows.Where(row => row.Errors.Count == 0))
        {
            row.IsDuplicate = existingCodes.Contains(row.Code);
        }

        return StorePreview(
            ImportEntityNames.Equipment,
            ownerId,
            rows,
            rows.Where(row => row.Errors.Count == 0).Select(row => row.Data).ToArray(),
            []);
    }

    private async Task<ImportPreviewViewModel> PreviewWarehouseAsync(
        IXLWorksheet worksheet,
        IReadOnlyDictionary<string, int> headers,
        int lastRow,
        string ownerId)
    {
        var rows = new List<ParsedRow<WarehouseImportRecord>>();
        for (var rowNumber = 2; rowNumber <= lastRow; rowNumber++)
        {
            if (IsEmptyRow(worksheet, rowNumber, headers, WarehouseHeaders))
            {
                continue;
            }

            rows.Add(ParseWarehouseRow(worksheet, rowNumber, headers));
        }

        EnsureRowsPresent(rows.Count);
        MarkDuplicateCodes(rows);
        var codes = rows
            .Where(row => row.Errors.Count == 0)
            .Select(row => row.Code)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var existingCodes = (await dbContext.Warehouses
                .AsNoTracking()
                .Where(warehouse => codes.Contains(warehouse.Code))
                .Select(warehouse => warehouse.Code)
                .ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var row in rows.Where(row => row.Errors.Count == 0))
        {
            row.IsDuplicate = existingCodes.Contains(row.Code);
        }

        return StorePreview(
            ImportEntityNames.Warehouse,
            ownerId,
            rows,
            [],
            rows.Where(row => row.Errors.Count == 0).Select(row => row.Data).ToArray());
    }

    private async Task<ExcelImportResult> ApplyEquipmentAsync(
        IReadOnlyList<EquipmentImportRecord> rows,
        ExcelImportMode mode)
    {
        var warehouseCodes = rows.Select(row => row.WarehouseCode)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var warehouses = (await dbContext.Warehouses
                .Where(warehouse => warehouseCodes.Contains(warehouse.Code))
                .ToListAsync())
            .ToDictionary(warehouse => warehouse.Code, StringComparer.OrdinalIgnoreCase);
        var missingWarehouse = rows.FirstOrDefault(row => !warehouses.ContainsKey(row.WarehouseCode));
        if (missingWarehouse is not null)
        {
            throw new ExcelImportException(
                $"Kho '{missingWarehouse.WarehouseCode}' không còn tồn tại. Không có dòng nào được ghi.");
        }

        var codes = rows.Select(row => row.Code).ToArray();
        var existing = (await dbContext.Equipment
                .Where(equipment => codes.Contains(equipment.Code))
                .ToListAsync())
            .ToDictionary(equipment => equipment.Code, StringComparer.OrdinalIgnoreCase);
        var added = 0;
        var updated = 0;
        var skipped = 0;

        foreach (var row in rows)
        {
            if (existing.TryGetValue(row.Code, out var equipment))
            {
                if (mode == ExcelImportMode.Append)
                {
                    skipped++;
                    continue;
                }

                Apply(row, equipment, warehouses[row.WarehouseCode].Id);
                updated++;
                continue;
            }

            equipment = new Equipment();
            Apply(row, equipment, warehouses[row.WarehouseCode].Id);
            dbContext.Equipment.Add(equipment);
            added++;
        }

        return new ExcelImportResult(ImportEntityNames.Equipment, added, updated, skipped);
    }

    private async Task<ExcelImportResult> ApplyWarehousesAsync(
        IReadOnlyList<WarehouseImportRecord> rows,
        ExcelImportMode mode)
    {
        var codes = rows.Select(row => row.Code).ToArray();
        var existing = (await dbContext.Warehouses
                .Where(warehouse => codes.Contains(warehouse.Code))
                .ToListAsync())
            .ToDictionary(warehouse => warehouse.Code, StringComparer.OrdinalIgnoreCase);
        var added = 0;
        var updated = 0;
        var skipped = 0;

        foreach (var row in rows)
        {
            if (existing.TryGetValue(row.Code, out var warehouse))
            {
                if (mode == ExcelImportMode.Append)
                {
                    skipped++;
                    continue;
                }

                Apply(row, warehouse);
                updated++;
                continue;
            }

            warehouse = new Warehouse();
            Apply(row, warehouse);
            dbContext.Warehouses.Add(warehouse);
            added++;
        }

        return new ExcelImportResult(ImportEntityNames.Warehouse, added, updated, skipped);
    }

    private ImportPreviewViewModel StorePreview<T>(
        string entity,
        string ownerId,
        IReadOnlyList<ParsedRow<T>> rows,
        IReadOnlyList<EquipmentImportRecord> equipmentRows,
        IReadOnlyList<WarehouseImportRecord> warehouseRows)
    {
        var errorCount = rows.Count(row => row.Errors.Count > 0);
        var validCount = rows.Count - errorCount;
        var token = string.Empty;
        if (errorCount == 0 && validCount > 0)
        {
            token = Guid.NewGuid().ToString("N");
            memoryCache.Set(
                CacheKeyPrefix + ownerId,
                new PendingImport(token, ownerId, entity, equipmentRows, warehouseRows),
                PreviewLifetime);
        }

        return new ImportPreviewViewModel
        {
            Entity = entity,
            Token = token,
            TotalRows = rows.Count,
            ValidRows = validCount,
            ErrorRows = errorCount,
            ExistingDuplicates = rows.Count(row => row.IsDuplicate),
            Rows = rows.Select(row => new ImportPreviewRowViewModel
            {
                RowNumber = row.RowNumber,
                Code = row.Code,
                Name = row.Name,
                Details = row.Details,
                IsValid = row.Errors.Count == 0,
                IsDuplicate = row.IsDuplicate,
                ErrorMessage = row.Errors.Count == 0 ? null : string.Join(" ", row.Errors)
            }).ToArray()
        };
    }

    private static ParsedRow<EquipmentImportRecord> ParseEquipmentRow(
        IXLWorksheet worksheet,
        int rowNumber,
        IReadOnlyDictionary<string, int> headers)
    {
        var errors = new List<string>();
        var code = ReadText(worksheet, rowNumber, headers["Code"], "Mã thiết bị", errors)
            .ToUpperInvariant();
        var name = ReadText(worksheet, rowNumber, headers["Name"], "Tên thiết bị", errors);
        var manufacturer = ReadText(worksheet, rowNumber, headers["Manufacturer"], "Hãng sản xuất", errors);
        var warehouseCode = ReadText(worksheet, rowNumber, headers["WarehouseCode"], "Mã kho", errors)
            .ToUpperInvariant();
        var unitPrice = ReadDecimal(worksheet.Cell(rowNumber, headers["UnitPrice"]), "Đơn giá", errors);
        var stockQuantity = ReadInteger(worksheet.Cell(rowNumber, headers["StockQuantity"]), "Số lượng tồn", errors);

        ValidateRequiredAndLength(code, "Mã thiết bị", 30, errors);
        ValidateRequiredAndLength(name, "Tên thiết bị", 150, errors);
        ValidateRequiredAndLength(manufacturer, "Hãng sản xuất", 100, errors);
        ValidateRequiredAndLength(warehouseCode, "Mã kho", 20, errors);
        if (unitPrice < 0 || unitPrice > 9999999999999999.99m)
        {
            errors.Add("Đơn giá phải nằm trong khoảng 0 đến 9999999999999999.99.");
        }
        else if (decimal.Round(unitPrice, 2) != unitPrice)
        {
            errors.Add("Đơn giá chỉ được có tối đa 2 chữ số thập phân.");
        }

        if (stockQuantity < 0)
        {
            errors.Add("Số lượng tồn phải từ 0 trở lên.");
        }

        return new ParsedRow<EquipmentImportRecord>(
            rowNumber,
            code,
            name,
            $"{manufacturer} | {unitPrice.ToString("0.00", CultureInfo.InvariantCulture)} | {stockQuantity} | {warehouseCode}",
            new EquipmentImportRecord(code, name, manufacturer, unitPrice, stockQuantity, warehouseCode),
            errors);
    }

    private static ParsedRow<WarehouseImportRecord> ParseWarehouseRow(
        IXLWorksheet worksheet,
        int rowNumber,
        IReadOnlyDictionary<string, int> headers)
    {
        var errors = new List<string>();
        var code = ReadText(worksheet, rowNumber, headers["Code"], "Mã kho", errors)
            .ToUpperInvariant();
        var name = ReadText(worksheet, rowNumber, headers["Name"], "Tên kho", errors);
        var location = ReadText(worksheet, rowNumber, headers["Location"], "Địa điểm", errors);
        var isActive = ReadBoolean(worksheet.Cell(rowNumber, headers["IsActive"]), "Trạng thái hoạt động", errors);

        ValidateRequiredAndLength(code, "Mã kho", 20, errors);
        ValidateRequiredAndLength(name, "Tên kho", 100, errors);
        ValidateRequiredAndLength(location, "Địa điểm", 200, errors);

        return new ParsedRow<WarehouseImportRecord>(
            rowNumber,
            code,
            name,
            $"{location} | {(isActive ? "Đang hoạt động" : "Ngừng hoạt động")}",
            new WarehouseImportRecord(code, name, location, isActive),
            errors);
    }

    private static string ReadText(
        IXLWorksheet worksheet,
        int rowNumber,
        int columnNumber,
        string label,
        ICollection<string> errors)
    {
        var cell = worksheet.Cell(rowNumber, columnNumber);
        if (cell.HasFormula)
        {
            errors.Add($"{label} không được là công thức.");
            return string.Empty;
        }

        return cell.GetString().Trim();
    }

    private static decimal ReadDecimal(IXLCell cell, string label, ICollection<string> errors)
    {
        if (cell.HasFormula)
        {
            errors.Add($"{label} không được là công thức.");
            return 0;
        }

        if (cell.TryGetValue<decimal>(out var value) ||
            decimal.TryParse(cell.GetString(), NumberStyles.Number, CultureInfo.InvariantCulture, out value))
        {
            return value;
        }

        errors.Add($"{label} không phải số hợp lệ.");
        return 0;
    }

    private static int ReadInteger(IXLCell cell, string label, ICollection<string> errors)
    {
        var value = ReadDecimal(cell, label, errors);
        if (decimal.Truncate(value) != value || value > int.MaxValue || value < int.MinValue)
        {
            errors.Add($"{label} phải là số nguyên.");
            return 0;
        }

        return decimal.ToInt32(value);
    }

    private static bool ReadBoolean(IXLCell cell, string label, ICollection<string> errors)
    {
        if (cell.HasFormula)
        {
            errors.Add($"{label} không được là công thức.");
            return false;
        }

        if (cell.TryGetValue<bool>(out var value))
        {
            return value;
        }

        var text = cell.GetString().Trim();
        if (string.Equals(text, "1", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(text, "yes", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(text, "có", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (string.Equals(text, "0", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(text, "no", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(text, "không", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        errors.Add($"{label} phải là TRUE/FALSE, 1/0, có/không.");
        return false;
    }

    private static void ValidateRequiredAndLength(
        string value,
        string label,
        int maximumLength,
        ICollection<string> errors)
    {
        if (value.Length == 0)
        {
            errors.Add($"{label} không được để trống.");
        }
        else if (value.Length > maximumLength)
        {
            errors.Add($"{label} không được vượt quá {maximumLength} ký tự.");
        }
    }

    private static void MarkDuplicateCodes<T>(IReadOnlyList<ParsedRow<T>> rows)
    {
        var duplicatedCodes = rows
            .Where(row => row.Code.Length > 0)
            .GroupBy(row => row.Code, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var row in rows.Where(row => duplicatedCodes.Contains(row.Code)))
        {
            row.Errors.Add("Mã này xuất hiện nhiều lần trong tệp.");
        }
    }

    private static Dictionary<string, int> ReadHeaders(IXLWorksheet worksheet)
    {
        var headers = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var cell in worksheet.Row(1).CellsUsed())
        {
            var header = cell.GetString().Trim();
            if (header.Length == 0)
            {
                continue;
            }

            if (!headers.TryAdd(header, cell.Address.ColumnNumber))
            {
                throw new ExcelImportException($"Cột '{header}' bị lặp trong dòng tiêu đề.");
            }
        }

        return headers;
    }

    private static bool IsEmptyRow(
        IXLWorksheet worksheet,
        int rowNumber,
        IReadOnlyDictionary<string, int> headers,
        IEnumerable<string> requiredHeaders)
    {
        return requiredHeaders.All(header => worksheet.Cell(rowNumber, headers[header]).IsEmpty());
    }

    private static void EnsureRowsPresent(int rowCount)
    {
        if (rowCount == 0)
        {
            throw new ExcelImportException("Tệp Excel chưa có dòng dữ liệu.");
        }
    }

    private static void ValidateFile(IFormFile? file)
    {
        if (file is null || file.Length == 0)
        {
            throw new ExcelImportException("Vui lòng chọn tệp Excel cần nhập.");
        }

        if (!string.Equals(Path.GetExtension(file.FileName), ".xlsx", StringComparison.OrdinalIgnoreCase))
        {
            throw new ExcelImportException("Chỉ chấp nhận tệp Excel .xlsx.");
        }

        if (file.Length > MaximumFileSize)
        {
            throw new ExcelImportException("Tệp Excel không được vượt quá 5 MB.");
        }

        using var stream = file.OpenReadStream();
        try
        {
            using var archive = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true);
            if (archive.Entries.Count == 0)
            {
                throw new ExcelImportException("Tệp Excel không có nội dung hợp lệ.");
            }
        }
        catch (InvalidDataException exception)
        {
            throw new ExcelImportException("Tệp tải lên không phải tệp .xlsx hợp lệ.", exception);
        }
    }

    private XLWorkbook LoadWorkbook(Stream stream)
    {
        try
        {
            return new XLWorkbook(stream);
        }
        catch (Exception exception) when (IsWorkbookReadException(exception))
        {
            logger.LogWarning(exception, "Could not read uploaded Excel workbook.");
            throw new ExcelImportException("Không thể đọc tệp Excel. Hãy kiểm tra định dạng và thử lại.", exception);
        }
    }

    private static bool IsWorkbookReadException(Exception exception)
    {
        var exceptionNamespace = exception.GetType().Namespace ?? string.Empty;
        return exception is IOException or ArgumentException or FormatException or System.Xml.XmlException ||
               exceptionNamespace.StartsWith("ClosedXML.Excel", StringComparison.Ordinal) ||
               exceptionNamespace.StartsWith("DocumentFormat.OpenXml", StringComparison.Ordinal);
    }

    private static string NormalizeEntity(string entity)
    {
        if (string.Equals(entity, ImportEntityNames.Equipment, StringComparison.OrdinalIgnoreCase))
        {
            return ImportEntityNames.Equipment;
        }

        if (string.Equals(entity, ImportEntityNames.Warehouse, StringComparison.OrdinalIgnoreCase))
        {
            return ImportEntityNames.Warehouse;
        }

        throw new ExcelImportException("Loại dữ liệu cần nhập không hợp lệ.");
    }

    private static void WriteHeader(IXLWorksheet worksheet, IReadOnlyList<string> headers)
    {
        for (var index = 0; index < headers.Count; index++)
        {
            worksheet.Cell(1, index + 1).Value = headers[index];
        }

        var headerRange = worksheet.Range(1, 1, 1, headers.Count);
        headerRange.Style.Font.Bold = true;
        headerRange.Style.Fill.BackgroundColor = XLColor.LightBlue;
    }

    private static void Apply(EquipmentImportRecord source, Equipment target, int warehouseId)
    {
        target.Code = source.Code;
        target.Name = source.Name;
        target.Manufacturer = source.Manufacturer;
        target.UnitPrice = source.UnitPrice;
        target.StockQuantity = source.StockQuantity;
        target.WarehouseId = warehouseId;
    }

    private static void Apply(WarehouseImportRecord source, Warehouse target)
    {
        target.Code = source.Code;
        target.Name = source.Name;
        target.Location = source.Location;
        target.IsActive = source.IsActive;
    }

    private sealed record EquipmentImportRecord(
        string Code,
        string Name,
        string Manufacturer,
        decimal UnitPrice,
        int StockQuantity,
        string WarehouseCode);

    private sealed record WarehouseImportRecord(
        string Code,
        string Name,
        string Location,
        bool IsActive);

    private sealed record PendingImport(
        string Token,
        string OwnerId,
        string Entity,
        IReadOnlyList<EquipmentImportRecord> EquipmentRows,
        IReadOnlyList<WarehouseImportRecord> WarehouseRows);

    private sealed class ParsedRow<T>(
        int rowNumber,
        string code,
        string name,
        string details,
        T data,
        List<string> errors)
    {
        public int RowNumber { get; } = rowNumber;

        public string Code { get; } = code;

        public string Name { get; } = name;

        public string Details { get; } = details;

        public T Data { get; } = data;

        public List<string> Errors { get; } = errors;

        public bool IsDuplicate { get; set; }
    }
}
