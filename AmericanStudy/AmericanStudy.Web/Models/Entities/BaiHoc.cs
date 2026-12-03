
using System;

namespace AmericanStudy.Web.Models.Entities;

// Bang bai_hoc
public class BaiHoc
{
    // Khoa chinh
    public long Id { get; set; }

    // Trinh do cua bai hoc
    public long TrinhDoId { get; set; }

    public TrinhDo TrinhDo { get; set; } = null!;

    // Ky nang cua bai hoc
    public long KyNangId { get; set; }

    // Dieu huong den ky nang
    public KyNang KyNang { get; set; } = null!;

    // So thu tu bai hoc trong tung ky nang cua trinh do
    public byte SoThuTu { get; set; }

    // Ten bai hoc
    public string TenBai { get; set; } = string.Empty;

    // Noi dung chuan cua bai hoc
    public string? NoiDungChuan { get; set; }

    // Xoa mem du lieu nhap nham
    public DateTime? DeletedAt { get; set; }

    // Cot thoi gian ky thuat
    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
