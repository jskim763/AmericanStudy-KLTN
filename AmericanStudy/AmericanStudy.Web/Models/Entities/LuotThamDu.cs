
using System;

namespace AmericanStudy.Web.Models.Entities;

// Loai luot tham du
public static class LoaiLuotThamDu
{
    public const string Main = "main";
    public const string Makeup = "makeup";
}

// Bang luot_tham_du
public class LuotThamDu
{
    // Khoa chinh
    public long Id { get; set; }

    // Hoc vien tham du
    public long HocVienId { get; set; }

    public HocVien HocVien { get; set; } = null!;

    // Buoi hoc duoc tham du
    public long BuoiHocId { get; set; }

    public BuoiHoc BuoiHoc { get; set; } = null!;

    // Bai hoc muc tieu khi hoc bu
    public long? BaiHocMucTieuId { get; set; }

    public BaiHoc? BaiHocMucTieu { get; set; }

    // main: luot chinh
    // makeup: luot hoc bu
    public string Loai { get; set; } = string.Empty;

    // NULL: chua diem danh
    // true: co mat
    // false: vang mat
    public bool? CoMat { get; set; }

    // Nhan xet cua nguoi day
    public string? NhanXet { get; set; }

    // Diem lam bai, co the chua co
    public decimal? DiemLamBai { get; set; }

    // Xoa mem luot hoc bu chua diem danh
    public DateTime? DeletedAt { get; set; }

    // Cot thoi gian ky thuat
    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
