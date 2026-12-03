
using System;

namespace AmericanStudy.Web.Models.Entities;

public class TrinhDo
{
    // Khoa chinh: BIGINT IDENTITY
    public long Id { get; set; }

    // Chuong trinh dao tao cua trinh do
    public long ChuongTrinhId { get; set; }

    public ChuongTrinh ChuongTrinh { get; set; } = null!;
    // Ten trinh do: Beginner, Intermediate, Advanced
    public string TenTrinhDo { get; set; } = string.Empty;

    // Thu tu trinh do
    public byte ThuTu { get; set; }

    // So buoi chuan cua trinh do
    public byte SoBuoiChuan { get; set; }

    // Co danh dau trinh do cuoi
    public bool LaTrinhDoCuoi { get; set; }

    // Cot ky thuat
    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
