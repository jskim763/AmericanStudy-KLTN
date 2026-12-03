
using System;

namespace AmericanStudy.Web.Models.Entities;

// Ma trang thai phong hoc
public static class TrangThaiPhongHoc
{
    public const string Active = "active";
    public const string Inactive = "inactive";
}

// Bang phong_hoc
public class PhongHoc
{
    // Khoa chinh
    public long Id { get; set; }

    // Ma phong - duy nhat
    public string MaPhong { get; set; } = string.Empty;

    // Ten phong
    public string TenPhong { get; set; } = string.Empty;

    // Suc chua thuc te cua phong
    public short SucChua { get; set; }

    // Trang thai: active / inactive
    public string TrangThai { get; set; }
        = TrangThaiPhongHoc.Active;

    // Xoa mem du lieu nhap nham (BR11)
    public DateTime? DeletedAt { get; set; }

    // Cot ky thuat
    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
