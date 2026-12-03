
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace AmericanStudy.Web.ViewModels;

// ==========================================
// UC8 - QUAN LY LICH RANH GIANG VIEN
// Dung cho giao vien va tro giang
// ==========================================

public class CapNhatLichRanhGiangVienViewModel
{
    // ======================================
    // 1. MA HO SO GIANG VIEN
    // ======================================

    [Range(
        1,
        long.MaxValue,
        ErrorMessage = "Mã giảng viên không hợp lệ.")]
    public long GiangVienId { get; set; }

    // ======================================
    // 2. THONG TIN CHI HIEN THI
    // ======================================

    // Controller phai lay tu database,
    // khong tin du lieu do trinh duyet gui.

    [ValidateNever]
    public string HoTen { get; set; }
        = string.Empty;

    [ValidateNever]
    public string Loai { get; set; }
        = string.Empty;

    // ======================================
    // 3. CAC KHUNG GIO RANH TRONG TUAN
    // ======================================

    public List<KhungGioRanhGiangVienViewModel>
        DanhSachKhungGio { get; set; }
            = new();
}

// ==========================================
// MOT KHUNG GIO RANH
// ==========================================

public class KhungGioRanhGiangVienViewModel
{
    // Thu 2 den 8:
    // 2 = Thu Hai
    // 3 = Thu Ba
    // 4 = Thu Tu
    // 5 = Thu Nam
    // 6 = Thu Sau
    // 7 = Thu Bay
    // 8 = Chu nhat

    [Required(
        ErrorMessage = "Vui lòng chọn thứ.")]
    [Range(
        2,
        8,
        ErrorMessage = "Thứ trong tuần không hợp lệ.")]
    [Display(Name = "Thứ")]
    public byte? Thu { get; set; }

    // ======================================
    // GIO BAT DAU
    // ======================================

    [Required(
        ErrorMessage = "Vui lòng nhập giờ bắt đầu.")]
    [DataType(DataType.Time)]
    [Display(Name = "Giờ bắt đầu")]
    public TimeOnly? GioBatDau { get; set; }

    // ======================================
    // GIO KET THUC
    // ======================================

    [Required(
        ErrorMessage = "Vui lòng nhập giờ kết thúc.")]
    [DataType(DataType.Time)]
    [Display(Name = "Giờ kết thúc")]
    public TimeOnly? GioKetThuc { get; set; }
}
