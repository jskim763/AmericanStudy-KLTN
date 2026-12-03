
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AmericanStudy.Web.ViewModels;

public class TaoTaiKhoanViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập tên đăng nhập.")]
    [StringLength(
        50,
        MinimumLength = 3,
        ErrorMessage = "Tên đăng nhập phải có từ 3 đến 50 ký tự.")]
    [Display(Name = "Tên đăng nhập")]
    public string TenDangNhap { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
    [MinLength(
        8,
        ErrorMessage = "Mật khẩu phải có ít nhất 8 ký tự.")]
    [DataType(DataType.Password)]
    [Display(Name = "Mật khẩu")]
    public string MatKhau { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng xác nhận mật khẩu.")]
    [DataType(DataType.Password)]
    [Compare(
        nameof(MatKhau),
        ErrorMessage = "Mật khẩu xác nhận không khớp.")]
    [Display(Name = "Xác nhận mật khẩu")]
    public string XacNhanMatKhau { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng chọn vai trò.")]
    [Display(Name = "Vai trò")]
    public string VaiTro { get; set; } = string.Empty;

    // Profile required for student/teacher account. These IDs are NOT trusted.
    [Display(Name = "Hồ sơ học viên")]
    public long? HocVienId { get; set; }

    [Display(Name = "Hồ sơ giảng viên / trợ giảng")]
    public long? GiangVienId { get; set; }

    [ValidateNever]
    public List<SelectListItem> DanhSachHocVien { get; set; } = new();

    [ValidateNever]
    public List<SelectListItem> DanhSachGiangVien { get; set; } = new();
}
