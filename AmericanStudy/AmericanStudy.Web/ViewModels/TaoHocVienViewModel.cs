
using System;
using System.ComponentModel.DataAnnotations;

namespace AmericanStudy.Web.ViewModels;

// UC1 - Tao ho so hoc vien
// Theo Use Case v6 va nghiep vu v2.2
public class TaoHocVienViewModel
{
    // =====================================
    // THONG TIN BAT BUOC
    // =====================================

    [Required(ErrorMessage = "Vui lòng nhập mã học viên.")]
    [StringLength(20,
        ErrorMessage = "Mã học viên tối đa 20 ký tự.")]
    [Display(Name = "Mã học viên")]
    public string MaHocVien { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập họ tên.")]
    [StringLength(100,
        ErrorMessage = "Họ tên tối đa 100 ký tự.")]
    [Display(Name = "Họ tên học viên")]
    public string HoTen { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
    [StringLength(15,
        ErrorMessage = "Số điện thoại tối đa 15 ký tự.")]
    [RegularExpression(
        @"^\+?[0-9]{9,14}$",
        ErrorMessage = "Số điện thoại không hợp lệ.")]
    [Display(Name = "Số điện thoại")]
    public string SoDienThoai { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập email.")]
    [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    [StringLength(100,
        ErrorMessage = "Email tối đa 100 ký tự.")]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    // Moi hoc vien phai co dung mot
    // nhan vien dao tao phu trach.
    [Required(ErrorMessage =
        "Vui lòng chọn nhân viên phụ trách.")]
    [Range(1, long.MaxValue,
        ErrorMessage = "Nhân viên phụ trách không hợp lệ.")]
    [Display(Name = "Nhân viên đào tạo phụ trách")]
    public long? NguoiPhuTrachId { get; set; }

    // =====================================
    // THONG TIN TUY CHON
    // =====================================

    [DataType(DataType.Date)]
    [Display(Name = "Ngày sinh")]
    public DateOnly? NgaySinh { get; set; }

    // male, female hoac de trong
    [Display(Name = "Giới tính")]
    public string? GioiTinh { get; set; }

    [StringLength(100,
        ErrorMessage = "Họ tên phụ huynh tối đa 100 ký tự.")]
    [Display(Name = "Họ tên phụ huynh")]
    public string? HoTenPhuHuynh { get; set; }

    [StringLength(15,
        ErrorMessage = "SĐT phụ huynh tối đa 15 ký tự.")]
    [RegularExpression(
        @"^\+?[0-9]{9,14}$",
        ErrorMessage = "Số điện thoại phụ huynh không hợp lệ.")]
    [Display(Name = "Số điện thoại phụ huynh")]
    public string? SdtPhuHuynh { get; set; }

}
