using System;
using System.Collections.Generic;

namespace AmericanStudy.Web.ViewModels;

// UC5 - BR09, BR14, FR29: danh sach canh bao chi danh cho nhan vien dao tao.
public sealed class Uc5CanhBaoIndexVm
{
    public string TuKhoa { get; set; } = "";
    public string Loai { get; set; } = "all";
    public string TrangThai { get; set; } = "open";
    public int TongDangMo { get; set; }
    public int TongDaXuLy { get; set; }
    public int TongTuDongDong { get; set; }
    public List<Uc5CanhBaoItemVm> DanhSach { get; set; } = new();
}

public sealed class Uc5CanhBaoItemVm
{
    public long Id { get; set; }
    public long HocVienId { get; set; }
    public string MaHocVien { get; set; } = "";
    public string HoTen { get; set; } = "";
    public long BuoiHocId { get; set; }
    public string MaLop { get; set; } = "";
    public DateOnly NgayBuoi { get; set; }
    public string Loai { get; set; } = "";
    public string TrangThai { get; set; } = "";
    public DateTime ThoiDiemTao { get; set; }
    public DateTime? ThoiDiemXuLy { get; set; }
    public string? NguoiXuLy { get; set; }
}
