
using System;

namespace AmericanStudy.Web.Models.Entities;

// Loai buoi hoc
public static class LoaiBuoiHoc
{
    public const string Regular = "regular";
    public const string Extra = "extra";
}

// Trang thai buoi hoc
public static class TrangThaiBuoiHoc
{
    public const string Pending = "pending";
    public const string Locked = "locked";
    public const string Cancelled = "cancelled";
}

// Bang buoi_hoc
public class BuoiHoc
{
    // Khoa chinh
    public long Id { get; set; }

    // Ca goc cua buoi hoc - bat buoc theo phuong an C
    public long CaHocId { get; set; }

    // Dieu huong den ca goc (lay lop va ky nang qua ca)
    public CaHoc CaGoc { get; set; } = null!;

    // Bai hoc cua buoi (co the NULL)
    public long? BaiHocId { get; set; }
    public BaiHoc? BaiHoc { get; set; }

    // Phong hoc (co the NULL)
    public long? PhongHocId { get; set; }
    public PhongHoc? PhongHoc { get; set; }

    // Giao vien day thay
    public long? GvDayThayId { get; set; }
    public GiangVien? GvDayThay { get; set; }

    // Tro giang day thay
    public long? TaDayThayId { get; set; }
    public GiangVien? TaDayThay { get; set; }

    // Nguoi chot buoi
    public long? NguoiChotId { get; set; }
    public NguoiDung? NguoiChot { get; set; }

    // Ngay va gio hoc
    public DateOnly Ngay { get; set; }

    public TimeOnly GioBatDau { get; set; }

    public TimeOnly GioKetThuc { get; set; }

    // Loai buoi: regular / extra
    public string LoaiBuoi { get; set; } = string.Empty;

    // Trang thai: pending / locked / cancelled
    public string TrangThai { get; set; }
        = TrangThaiBuoiHoc.Pending;

    // Ly do huy buoi
    public string? LyDoHuy { get; set; }

    // Buoi offline duoc chuyen sang hoc online
    public bool HocOnlineThay { get; set; }

    // Ghi chu buoi hoc
    public string? GhiChu { get; set; }

    // Thoi diem chot buoi
    public DateTime? ThoiDiemChot { get; set; }

    // Cot thoi gian ky thuat
    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
