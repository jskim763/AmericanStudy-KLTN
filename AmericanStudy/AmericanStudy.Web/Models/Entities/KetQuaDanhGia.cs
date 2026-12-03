
using System;
using System.Collections.Generic;
namespace AmericanStudy.Web.Models.Entities;

// Loai ket qua danh gia
public static class LoaiDanhGia
{
    public const string Entry = "entry";
    public const string Final = "final";
}

// Bang ket_qua_danh_gia
public class KetQuaDanhGia
{
    // Khoa chinh
    public long Id { get; set; }

    // Hoc vien duoc danh gia
    public long HocVienId { get; set; }

    public HocVien HocVien { get; set; } = null!;

    // Trinh do duoc danh gia
    public long TrinhDoId { get; set; }

    public TrinhDo TrinhDo { get; set; } = null!;

    // Nguoi ghi ket qua
    public long NguoiGhiId { get; set; }

    public NguoiDung NguoiGhi { get; set; } = null!;

    // entry: danh gia dau vao
    // final: danh gia cuoi khoa
    public string Loai { get; set; } = string.Empty;

    // Ngay danh gia
    public DateOnly NgayDanhGia { get; set; }

    // Diem dat duoc va diem toi da
    public decimal Diem { get; set; }

    public decimal DiemToiDa { get; set; }

    // Nhan xet
    public string? NhanXet { get; set; }

    // Danh sach diem thanh phan cua lan danh gia
    // Co the rong neu chi nhap diem tong
    public ICollection<ChiTietKetQuaDanhGia> ChiTietKetQuaDanhGias { get; set; }
        = new List<ChiTietKetQuaDanhGia>();

    // Cot thoi gian ky thuat
    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
