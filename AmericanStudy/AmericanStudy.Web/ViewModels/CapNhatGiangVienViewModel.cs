
using System;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace AmericanStudy.Web.ViewModels;

// UC8 - Cap nhat ho so giang vien / tro giang
public class CapNhatGiangVienViewModel
{
    // ======================================
    // 1. MA HO SO
    // ======================================

    [Range(
        1,
        long.MaxValue,
        ErrorMessage = "Mã hồ sơ không hợp lệ.")]
    public long GiangVienId { get; set; }

    // ======================================
    // 2. THONG TIN DUOC PHEP CAP NHAT
    // ======================================

    [Required(
        ErrorMessage = "Vui lòng nhập họ tên.")]
    [StringLength(
        100,
        ErrorMessage = "Họ tên tối đa 100 ký tự.")]
    [Display(Name = "Họ tên")]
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

    [StringLength(
        255,
        ErrorMessage = "Link Online tối đa 255 ký tự.")]
    [Url(
        ErrorMessage = "Link Online không hợp lệ.")]
    [Display(Name = "Link dạy học Online")]
    public string? LinkOnline { get; set; }

    // GV chi duoc doi chuyen mon neu chua co lich su phan cong
    // vai tro teacher va chua tung day thay vai tro teacher.
    [Range(1, long.MaxValue, ErrorMessage = "Kỹ năng không hợp lệ.")]
    [Display(Name = "Chuyên môn giảng dạy")]
    public long? KyNangId { get; set; }

    // ======================================
    // 3. THONG TIN CHI HIEN THI
    // ======================================

    // Controller phai lay lai cac gia tri nay
    // tu SQL Server, khong tin du lieu POST.

    [ValidateNever]
    public string LoaiHienTai { get; set; }
        = string.Empty;

    [ValidateNever]
    public DateOnly? NgayNgungDay { get; set; }

    [ValidateNever]
    public long? TaiKhoanId { get; set; }

    // Tinh lai tu CSDL moi lan render. Khong tin gia tri POST.
    [ValidateNever]
    public bool KhoaChuyenMon { get; set; }

    [ValidateNever]
    public string? TenKyNangHienTai { get; set; }

    // ======================================
    // 4. GHI CHU NGHIEP VU
    // ======================================

    // Khong cho sua tai man hinh nay:
    //
    // - GiangVienId
    // - LoaiHienTai
    // - NgayNgungDay
    // - TaiKhoanId
    //
    // Vi du:
    // teacher khong tu chuyen thanh assistant.
    //
    // Ngung day phai xu ly theo quy trinh
    // rieng va kiem tra phan cong hien co.
    //
    // Viec lien ket tai khoan dang nhap
    // duoc xu ly boi quan tri vien.
}
