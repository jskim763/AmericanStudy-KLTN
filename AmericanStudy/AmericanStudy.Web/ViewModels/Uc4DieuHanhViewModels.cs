using System;
using System.Collections.Generic;

namespace AmericanStudy.Web.ViewModels;

// UC4 dot 2: trang dieu hanh; du lieu phan quyen / lich phai truy van lai khi POST.
public sealed class Uc4NguoiDayOption
{
    public long Id { get; set; }
    public string Ten { get; set; } = "";
}

public sealed class Uc4BaiOption
{
    public long Id { get; set; }
    public string Ten { get; set; } = "";
}

public sealed class Uc4HocBuItem
{
    public long LuotId { get; set; }
    public string MaHocVien { get; set; } = "";
    public string TenHocVien { get; set; } = "";
    public string? BaiMucTieu { get; set; }
    public bool? CoMat { get; set; }
    public bool BaiKhongConKhop { get; set; }
}

public sealed class Uc4DieuHanhVm
{
    public long BuoiHocId { get; set; }
    public string MaLop { get; set; } = "";
    public string KyNang { get; set; } = "";
    public string TrangThai { get; set; } = "";
    public string LoaiBuoi { get; set; } = "";
    public DateOnly Ngay { get; set; }
    public TimeOnly GioBatDau { get; set; }
    public TimeOnly GioKetThuc { get; set; }
    public DateOnly NgayBuoiBoSung { get; set; }
    public bool LaStaff { get; set; }
    public bool CoQuyenDuThem { get; set; }
    public bool DaBatDau { get; set; }
    public bool DaKetThuc { get; set; }
    public bool CoBaiHoc { get; set; }
    public bool LaLopMotMot { get; set; }
    public bool CoTheThemBuoi { get; set; }
    public long? GvDayThayId { get; set; }
    public long? TaDayThayId { get; set; }
    public int SoLuotHocBu { get; set; }
    public int SoLuotHocBuCanThongBao { get; set; }
    public List<Uc4NguoiDayOption> GiaoVien = new();
    public List<Uc4NguoiDayOption> TroGiang = new();
    public List<Uc4BaiOption> BaiHoc = new();
    public List<Uc4HocBuItem> HocBu = new();
}
