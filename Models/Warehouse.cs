using System.ComponentModel.DataAnnotations;

namespace _456xyz.Models;

public class Warehouse
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập mã kho.")]
    [StringLength(20, ErrorMessage = "Mã kho không được vượt quá 20 ký tự.")]
    [Display(Name = "Mã kho")]
    public string Code { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập tên kho.")]
    [StringLength(100, ErrorMessage = "Tên kho không được vượt quá 100 ký tự.")]
    [Display(Name = "Tên kho")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập địa điểm.")]
    [StringLength(200, ErrorMessage = "Địa điểm không được vượt quá 200 ký tự.")]
    [Display(Name = "Địa điểm")]
    public string Location { get; set; } = string.Empty;

    [Display(Name = "Đang hoạt động")]
    public bool IsActive { get; set; } = true;

    public ICollection<Equipment> Equipment { get; set; } = new List<Equipment>();
}
