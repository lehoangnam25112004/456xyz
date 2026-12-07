using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace _456xyz.ViewModels;

public class EquipmentFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập mã thiết bị.")]
    [StringLength(30, ErrorMessage = "Mã thiết bị không được vượt quá 30 ký tự.")]
    [Display(Name = "Mã thiết bị")]
    public string Code { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập tên thiết bị.")]
    [StringLength(150, ErrorMessage = "Tên thiết bị không được vượt quá 150 ký tự.")]
    [Display(Name = "Tên thiết bị")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập hãng sản xuất.")]
    [StringLength(100, ErrorMessage = "Hãng sản xuất không được vượt quá 100 ký tự.")]
    [Display(Name = "Hãng sản xuất")]
    public string Manufacturer { get; set; } = string.Empty;

    [Range(
        typeof(decimal),
        "0",
        "9999999999999999.99",
        ErrorMessage = "Đơn giá phải từ 0 trở lên.",
        ParseLimitsInInvariantCulture = true,
        ConvertValueInInvariantCulture = true)]
    [Display(Name = "Đơn giá")]
    public decimal UnitPrice { get; set; }

    [Range(0, int.MaxValue, ErrorMessage = "Số lượng tồn phải từ 0 trở lên.")]
    [Display(Name = "Số lượng tồn")]
    public int StockQuantity { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn kho chứa.")]
    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn kho chứa.")]
    [Display(Name = "Kho chứa")]
    public int WarehouseId { get; set; }

    public IReadOnlyList<SelectListItem> WarehouseOptions { get; init; } = [];
}
