
using System;

namespace AmericanStudy.Web.Models.Entities;

// Ma hinh thuc hoc
public static class HinhThucHoc
{
    public const string Online = "online";
    public const string Offline = "offline";
}

// Ma loai lop
public static class LoaiLop
{
    public const string Group = "group";
    public const string OneOnOne = "one_on_one";
}

// Bang hinh_thuc_loai_lop
public class HinhThucLoaiLop
{
    // Khoa chinh
    public long Id { get; set; }

    // online / offline
    public string HinhThuc { get; set; } = string.Empty;

    // group / one_on_one
    public string Loai { get; set; } = string.Empty;

    // Tran si so cua hinh thuc - loai lop
    public byte SucChua { get; set; }

    // Cot ky thuat
    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
