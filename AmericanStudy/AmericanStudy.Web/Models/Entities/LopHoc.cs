
using System;

namespace AmericanStudy.Web.Models.Entities;

// Trang thai lop hoc
public static class TrangThaiLopHoc
{
    public const string Active = "active";
    public const string Closed = "closed";
}

// Bang lop_hoc
public class LopHoc
{
    // Khoa chinh
    public long Id { get; set; }

    // Ma lop - duy nhat
    public string MaLop { get; set; } = string.Empty;

    // Trinh do cua lop
    public long TrinhDoId { get; set; }

    public TrinhDo TrinhDo { get; set; } = null!;

    // Hinh thuc va loai lop
    public long HinhThucLoaiLopId { get; set; }

    public HinhThucLoaiLop HinhThucLoaiLop { get; set; } = null!;

    // Ngay bat dau lop
    public DateOnly NgayBatDau { get; set; }

    // Trang thai: active / closed
    public string TrangThai { get; set; }
        = TrangThaiLopHoc.Active;

    // Ngay xac nhan len trinh do
    public DateOnly? NgayXacNhanLenTrinhDo { get; set; }

    // Xoa mem du lieu nhap nham
    public DateTime? DeletedAt { get; set; }

    // Cot thoi gian ky thuat
    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
