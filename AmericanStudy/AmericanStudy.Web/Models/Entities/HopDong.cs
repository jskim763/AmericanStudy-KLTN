
using System;

namespace AmericanStudy.Web.Models.Entities;

// Bang hop_dong
public class HopDong
{
    // Khoa chinh
    public long Id { get; set; }

    // Ma hop dong - duy nhat
    public string MaHopDong { get; set; } = string.Empty;

    // Hoc vien ky hop dong
    public long HocVienId { get; set; }

    public HocVien HocVien { get; set; } = null!;

    // Chuong trinh dao tao cua hop dong
    public long ChuongTrinhId { get; set; }

    public ChuongTrinh ChuongTrinh { get; set; } = null!;

    // Hinh thuc va loai lop
    public long HinhThucLoaiLopId { get; set; }

    public HinhThucLoaiLop HinhThucLoaiLop { get; set; } = null!;

    // Khoang thoi gian hieu luc
    public DateOnly NgayBatDau { get; set; }

    public DateOnly? NgayKetThuc { get; set; }

    // Xoa mem du lieu nhap nham (BR11)
    public DateTime? DeletedAt { get; set; }

    // Cot thoi gian ky thuat
    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
