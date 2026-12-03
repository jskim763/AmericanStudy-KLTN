
using System;

namespace AmericanStudy.Web.Models.Entities;

// Trang thai hoc vien
public static class TrangThaiHocVien
{
    public const string Studying = "studying";
    public const string Paused = "paused";
    public const string Quit = "quit";
}

// Gioi tinh hoc vien
public static class GioiTinhHocVien
{
    public const string Male = "male";
    public const string Female = "female";
}

// Bang hoc_vien
public class HocVien
{
    // Khoa chinh
    public long Id { get; set; }

    // Ma hoc vien - duy nhat
    public string MaHocVien { get; set; } = string.Empty;

    // Thong tin ca nhan
    public string HoTen { get; set; } = string.Empty;

    public DateOnly? NgaySinh { get; set; }

    public string? GioiTinh { get; set; }

    public string SoDienThoai { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    // Thong tin phu huynh
    public string? HoTenPhuHuynh { get; set; }

    public string? SdtPhuHuynh { get; set; }

    // Trang thai hoc tap
    public string TrangThai { get; set; }
        = TrangThaiHocVien.Studying;

    public DateOnly? NgayNghiHan { get; set; }

    // Nhan vien dao tao phu trach
    public long NguoiPhuTrachId { get; set; }

    public NguoiDung NguoiPhuTrach { get; set; } = null!;

    // Tai khoan dang nhap, co the chua co
    public long? TaiKhoanId { get; set; }

    public NguoiDung? TaiKhoan { get; set; }

    // Trinh do hien tai, co the chua xac dinh
    public long? TrinhDoId { get; set; }

    public TrinhDo? TrinhDo { get; set; }

    // Xoa mem du lieu nhap nham
    public DateTime? DeletedAt { get; set; }

    // Cot ky thuat
    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
