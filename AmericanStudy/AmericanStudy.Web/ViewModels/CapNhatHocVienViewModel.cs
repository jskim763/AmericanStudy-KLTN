
using System;
using System.ComponentModel.DataAnnotations;

namespace AmericanStudy.Web.ViewModels;

// ==========================================
// UC1 - CAP NHAT THONG TIN HO SO HOC VIEN
// Use Case v6 - Nghiep vu v2.2
// ==========================================

public class CapNhatHocVienViewModel
{
    // ======================================
    // 1. THONG TIN DINH DANH
    // ======================================

    [Range(
        1,
        long.MaxValue,
        ErrorMessage = "Mã hồ sơ không hợp lệ.")]
    public long Id { get; set; }

    // Chi hien thi, khong cho sua ma hoc vien
    [Display(Name = "Mã học viên")]
    public string MaHocVien { get; set; }
        = string.Empty;

    // ======================================
    // 2. THONG TIN DUOC PHEP CAP NHAT
    // ======================================

    [Required(
        ErrorMessage = "Vui lòng nhập họ tên học viên.")]
    [StringLength(
        100,
        ErrorMessage = "Họ tên tối đa 100 ký tự.")]
    [Display(Name = "Họ tên học viên")]
    public string HoTen { get; set; }
        = string.Empty;

    [Required(
        ErrorMessage = "Vui lòng nhập số điện thoại.")]
    [StringLength(
        15,
        ErrorMessage = "Số điện thoại tối đa 15 ký tự.")]
    [RegularExpression(
        @"^\+?[0-9]{9,14}$",
        ErrorMessage = "Số điện thoại không hợp lệ.")]
    [Display(Name = "Số điện thoại")]
    public string SoDienThoai { get; set; }
        = string.Empty;

    [Required(
        ErrorMessage = "Vui lòng nhập email.")]
    [EmailAddress(
        ErrorMessage = "Email không hợp lệ.")]
    [StringLength(
        100,
        ErrorMessage = "Email tối đa 100 ký tự.")]
    [Display(Name = "Email")]
    public string Email { get; set; }
        = string.Empty;

    [DataType(DataType.Date)]
    [Display(Name = "Ngày sinh")]
    public DateOnly? NgaySinh { get; set; }

    // male, female hoac null
    [Display(Name = "Giới tính")]
    public string? GioiTinh { get; set; }

    [StringLength(
        100,
        ErrorMessage = "Họ tên phụ huynh tối đa 100 ký tự.")]
    [Display(Name = "Họ tên phụ huynh")]
    public string? HoTenPhuHuynh { get; set; }

    [StringLength(
        15,
        ErrorMessage = "SĐT phụ huynh tối đa 15 ký tự.")]
    [RegularExpression(
        @"^\+?[0-9]{9,14}$",
        ErrorMessage = "SĐT phụ huynh không hợp lệ.")]
    [Display(Name = "Số điện thoại phụ huynh")]
    public string? SdtPhuHuynh { get; set; }

    // ======================================
    // 3. THONG TIN CHI HIEN THI
    // KHONG CAP NHAT QUA FORM NAY
    // ======================================

    [Display(Name = "Trạng thái học viên")]
    public string TrangThai { get; set; }
        = string.Empty;

    [Display(Name = "Trình độ hiện tại")]
    public string TenTrinhDo { get; set; }
        = string.Empty;

    // Chi hien thi; khong map vao entity khi POST.
    public string TenChuongTrinh { get; set; } = string.Empty;

    [Display(Name = "Nhân viên phụ trách")]
    public string NguoiPhuTrach { get; set; }
        = string.Empty;
}
