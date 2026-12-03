
using System.ComponentModel.DataAnnotations;

namespace AmericanStudy.Web.ViewModels;

// ==========================================
// UC8 - QUAN LY HO SO GIANG VIEN
// Tao ho so giang vien / tro giang
// FR49 - BR26
// ==========================================

public class TaoGiangVienViewModel
{
    // ======================================
    // 1. THONG TIN CA NHAN
    // ======================================

    [Required(
        ErrorMessage = "Vui lòng nhập họ tên giảng viên.")]
    [StringLength(
        100,
        ErrorMessage = "Họ tên tối đa 100 ký tự.")]
    [Display(Name = "Họ tên giảng viên")]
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

    // ======================================
    // 2. LOAI GIANG VIEN
    // ======================================

    // teacher   = Giao vien
    // assistant = Tro giang

    [Required(
        ErrorMessage = "Vui lòng chọn loại giảng viên.")]
    [RegularExpression(
        "^(teacher|assistant)$",
        ErrorMessage = "Loại giảng viên không hợp lệ.")]
    [Display(Name = "Loại giảng viên")]
    public string Loai { get; set; }
        = string.Empty;

    // Chuyen mon bat buoc chi voi giao vien teacher.
    // Tro giang assistant khong co KyNangId.
    // Rang buoc theo Loai duoc kiem tra o Controller va SQL CHECK.
    [Range(1, long.MaxValue, ErrorMessage = "Kỹ năng không hợp lệ.")]
    [Display(Name = "Chuyên môn giảng dạy")]
    public long? KyNangId { get; set; }

    // ======================================
    // 3. LINK DAY HOC ONLINE
    // ======================================

    // Moi giang vien co mot link Online.
    // Link duoc su dung khi giang vien
    // thuc te day buoi hoc Online.

    [StringLength(
        255,
        ErrorMessage = "Link Online tối đa 255 ký tự.")]
    [Url(
        ErrorMessage = "Link Online không hợp lệ.")]
    [Display(Name = "Link dạy học Online")]
    public string? LinkOnline { get; set; }

    // ======================================
    // LUU Y NGHIEP VU
    // ======================================

    // Khong cho nguoi dung tu nhap:
    //
    // - Id
    // - TaiKhoanId
    // - NgayNgungDay
    // - DeletedAt
    // - CreatedAt
    // - UpdatedAt
    //
    // Khi tao:
    // NgayNgungDay = null (dang day)
    // TaiKhoanId = null (chua cap tai khoan)
    //
    // Lien ket tai khoan:
    // do quan tri vien thuc hien qua UC7.
}
