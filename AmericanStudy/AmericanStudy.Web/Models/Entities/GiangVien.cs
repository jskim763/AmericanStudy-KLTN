
using System;

namespace AmericanStudy.Web.Models.Entities;

// Loai nhan su giang day
public static class LoaiGiangVien
{
    public const string Teacher = "teacher";
    public const string Assistant = "assistant";
}

// Bang giang_vien
public class GiangVien
{
    // Khoa chinh
    public long Id { get; set; }

    // Ho so giang vien
    public string HoTen { get; set; } = string.Empty;

    public string SoDienThoai { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    // Loai nhan su: teacher / assistant
    public string Loai { get; set; } = string.Empty;

    // Ky nang chuyen mon:
    // GV (teacher) bat buoc co mot ky nang.
    // TA (assistant) khong co ky nang chuyen mon co dinh.
    public long? KyNangId { get; set; }

    // Navigation den danh muc ky nang
    public KyNang? KyNang { get; set; }

    // Link hoc Online
    public string? LinkOnline { get; set; }

    // Ngay ngung day
    public DateOnly? NgayNgungDay { get; set; }

    // Khoa ngoai den nguoi_dung
    public long? TaiKhoanId { get; set; }

    // Thuoc tinh dieu huong den tai khoan
    public NguoiDung? TaiKhoan { get; set; }

    // Xoa mem theo BR11
    public DateTime? DeletedAt { get; set; }

    // Cot thoi gian
    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
