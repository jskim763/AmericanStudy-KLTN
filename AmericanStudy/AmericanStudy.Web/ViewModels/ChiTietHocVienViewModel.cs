
using System;

namespace AmericanStudy.Web.ViewModels;

// UC1 - Xem chi tiet ho so hoc vien
public class ChiTietHocVienViewModel
{
    // Thong tin dinh danh
    public long Id { get; set; }

    public string MaHocVien { get; set; }
        = string.Empty;

    // Thong tin ca nhan
    public string HoTen { get; set; }
        = string.Empty;

    public string SoDienThoai { get; set; }
        = string.Empty;

    public string Email { get; set; }
        = string.Empty;

    public DateOnly? NgaySinh { get; set; }

    public string? GioiTinh { get; set; }

    // Thong tin phu huynh
    public string? HoTenPhuHuynh { get; set; }

    public string? SdtPhuHuynh { get; set; }

    // Thong tin dao tao
    public string TrangThai { get; set; }
        = string.Empty;

    public string TenTrinhDo { get; set; }
        = string.Empty;

    public string TenChuongTrinh { get; set; } = string.Empty;
    public Uc1HopDongHieuLucVm? HopDongHieuLuc { get; set; }
    public int SoHopDongHieuLuc { get; set; }

    public long NguoiPhuTrachId { get; set; }

    public string NguoiPhuTrach { get; set; }
        = string.Empty;

    // Tai khoan dang nhap (neu da duoc cap)
    public long? TaiKhoanId { get; set; }

    // Thoi diem tao va cap nhat
    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}

public sealed class Uc1HopDongHieuLucVm
{
    public string MaHopDong { get; set; } = "";
    public string TenChuongTrinh { get; set; } = "";
    public string HinhThuc { get; set; } = "";
    public string LoaiLop { get; set; } = "";
}
