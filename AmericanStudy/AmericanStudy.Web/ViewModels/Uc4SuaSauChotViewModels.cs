using System;
using System.Collections.Generic;

namespace AmericanStudy.Web.ViewModels;

// FR42: the submitted form intentionally has NO CoMat field.
public sealed class Uc4SuaSauChotDongVm
{
    public long LuotId { get; set; }
    public string MaHocVien { get; set; } = "";
    public string HoTen { get; set; } = "";
    public bool? CoMat { get; set; }
    public string? NhanXet { get; set; }
    public decimal? DiemLamBai { get; set; }
}

public sealed class Uc4SuaSauChotVm
{
    public long BuoiHocId { get; set; }
    public string MaLop { get; set; } = "";
    public DateOnly Ngay { get; set; }
    public string? GhiChuBuoi { get; set; }
    public string? LyDo { get; set; }
    public string AnhChup { get; set; } = "";
    public List<Uc4SuaSauChotDongVm> DanhSach { get; set; } = new();
}
