
using System;

namespace AmericanStudy.Web.Models.Entities;

// Loai canh bao
public static class LoaiCanhBao
{
    public const string Absence = "absence";
    public const string LowBalance = "low_balance";
}

// Trang thai canh bao
public static class TrangThaiCanhBao
{
    public const string Open = "open";
    public const string Handled = "handled";
    public const string AutoClosed = "auto_closed";
}

// Bang canh_bao
public class CanhBao
{
    // Khoa chinh
    public long Id { get; set; }

    // Hoc vien nhan canh bao
    public long HocVienId { get; set; }

    public HocVien HocVien { get; set; } = null!;

    // Buoi hoc phat sinh canh bao
    public long BuoiHocId { get; set; }

    public BuoiHoc BuoiHoc { get; set; } = null!;

    // Nguoi xu ly canh bao, co the NULL
    public long? NguoiXuLyId { get; set; }

    public NguoiDung? NguoiXuLy { get; set; }

    // absence / low_balance
    public string Loai { get; set; } = string.Empty;

    // open / handled / auto_closed
    public string TrangThai { get; set; }
        = TrangThaiCanhBao.Open;

    // Thoi diem tao canh bao
    public DateTime ThoiDiemTao { get; set; }

    // Thoi diem xu ly hoac tu dong dong
    public DateTime? ThoiDiemXuLy { get; set; }

    // Cot thoi gian ky thuat
    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
