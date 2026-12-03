
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace AmericanStudy.Web.ViewModels;

// ==========================================
// UC1 - CAP NHAT LICH RANH HOC VIEN
// Thuoc chuc nang Cap nhat ho so hoc vien
// Theo FR04 va BR18 - Nghiep vu v2.2
// ==========================================

public class CapNhatLichRanhHocVienViewModel
{
    // ======================================
    // 1. THONG TIN HOC VIEN
    // ======================================

    [Range(
        1,
        long.MaxValue,
        ErrorMessage = "Mã hồ sơ không hợp lệ.")]
    public long HocVienId { get; set; }

    // Chi hien thi, lay tu database
    public string MaHocVien { get; set; }
        = string.Empty;

    // Chi hien thi, lay tu database
    public string HoTen { get; set; }
        = string.Empty;

    // ======================================
    // 2. DANH SACH KHUNG GIO RANH
    // ======================================

    [Display(Name = "Lịch rảnh trong tuần")]
    public List<KhungLichRanhHocVienViewModel>
        DanhSachKhungGio { get; set; } = new();

    // ======================================
    // 3. XAC NHAN THONG TIN
    // ======================================

    // NV dao tao xac nhan da kiem tra
    // lich ranh voi hoc vien.
    // Thao tac xac nhan se duoc ghi
    // nhat ky khi luu thanh cong.
    [Display(Name =
        "Tôi đã xác nhận lịch rảnh với học viên")]
    public bool DaXacNhan { get; set; }
}

// ==========================================
// MOT KHUNG GIO RANH TRONG TUAN
// ==========================================

public class KhungLichRanhHocVienViewModel
{
    // ======================================
    // THU TRONG TUAN
    // ======================================

    // 2 = Thu Hai
    // 3 = Thu Ba
    // ...
    // 7 = Thu Bay
    // 8 = Chu Nhat

    [Required(
        ErrorMessage = "Vui lòng chọn thứ.")]
    [Range(
        2,
        8,
        ErrorMessage =
            "Thứ phải từ thứ Hai đến Chủ nhật.")]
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
