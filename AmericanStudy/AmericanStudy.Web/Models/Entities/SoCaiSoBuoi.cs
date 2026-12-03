
using System;

namespace AmericanStudy.Web.Models.Entities;

// Loai dong so cai
public static class LoaiDongSoCai
{
    public const string Register = "register";
    public const string Extend = "extend";
    public const string Adjust = "adjust";
}

// Bang so_cai_so_buoi
public class SoCaiSoBuoi
{
    // Khoa chinh
    public long Id { get; set; }

    // Hop dong duoc ghi nhan so buoi
    public long HopDongId { get; set; }

    public HopDong HopDong { get; set; } = null!;

    // Nguoi thuc hien ghi so cai
    public long NguoiGhiId { get; set; }

    public NguoiDung NguoiGhi { get; set; } = null!;

    // register / extend / adjust
    public string LoaiDong { get; set; } = string.Empty;

    // So buoi co the am neu la dong dieu chinh
    public short SoBuoi { get; set; }

    // Ngay ghi nhan
    public DateOnly NgayGhi { get; set; }

    // Ly do dieu chinh hoac ghi chu
    public string? GhiChu { get; set; }

    // Cot ky thuat
    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
