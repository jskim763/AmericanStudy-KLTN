using System;
using System.Collections.Generic;
using AmericanStudy.Web.ViewModels;

namespace AmericanStudy.Web.ViewModels;

// FR53: models for reading the actual per-session teaching timetable.
public sealed class G2LichDayVm
{
    public DateOnly DauTuan { get; set; }
    public DateOnly CuoiTuan => DauTuan.AddDays(6);
    public DateOnly HomNay { get; set; }
    public bool LaStaff { get; set; }
    public bool BiGioiHan { get; set; }
    public long? GiangVienLocId { get; set; }
    public long? LopLocId { get; set; }
    public List<G2LichDayBoLocVm> GiangViens { get; set; } = new();
    public List<G2LichDayBoLocVm> LopHocs { get; set; } = new();
    public List<G2LichDayBuoiVm> BuoiHocs { get; set; } = new();
}

public sealed class G2LichDayBoLocVm
{
    public long Id { get; set; }
    public string Ten { get; set; } = "";
}

public sealed class G2LichDayBuoiVm
{
    public long BuoiId { get; set; }
    public DateOnly Ngay { get; set; }
    public TimeOnly GioBatDau { get; set; }
    public TimeOnly GioKetThuc { get; set; }
    public string MaLop { get; set; } = "";
    public string KyNang { get; set; } = "";
    public string? BaiHoc { get; set; }
    public string TrangThai { get; set; } = "";
    public string TenGv { get; set; } = "";
    public string TenTa { get; set; } = "";
    public bool CoDayThay { get; set; }
    public bool HocOnline { get; set; }
    public string? LinkOnline { get; set; }
    public string? MaPhong { get; set; }
    public int SiSo { get; set; }
    public Uc4QuyenBuoiVm Quyen { get; set; } = new();
    public string NhanTrangThai(DateTime nowVn)
    {
        if (TrangThai == "locked") return "Đã chốt";
        if (Ngay.ToDateTime(GioBatDau) > nowVn) return "Chưa diễn ra";
        if (Ngay.ToDateTime(GioKetThuc) > nowVn) return "Đang diễn ra";
        return "Chờ chốt";
    }
}

public sealed class G2BuoiHocCuaToiVm
{
    public string HoTen { get; set; } = "";
    public string MaHocVien { get; set; } = "";
    public bool ChuaLienKet { get; set; }
    public string CheDo { get; set; } = "30";
    public long? LopHocId { get; set; }
    public DateOnly HomNay { get; set; }
    public int Trang { get; set; } = 1;
    public int TongDong { get; set; }
    public int SoDongMoiTrang { get; set; } = 20;
    public int TongTrang => Math.Max(1, (TongDong + SoDongMoiTrang - 1) / SoDongMoiTrang);
    public List<G2LichDayBoLocVm> LopHocs { get; set; } = new();
    public List<G2BuoiHocCuaToiDongVm> DanhSach { get; set; } = new();
}

public sealed class G2BuoiHocCuaToiDongVm
{
    public long BuoiId { get; set; }
    public DateOnly Ngay { get; set; }
    public TimeOnly GioBatDau { get; set; }
    public TimeOnly GioKetThuc { get; set; }
    public string MaLop { get; set; } = "";
    public string KyNang { get; set; } = "";
    public string? BaiHoc { get; set; }
    public string Loai { get; set; } = "";
    public bool CoMat { get; set; }
    public string? GhiChu { get; set; }
    public string? NhanXet { get; set; }
    public decimal? DiemLamBai { get; set; }
}

// Home dashboard: read-only summaries from existing UC4/UC6/UC9 paths.
public sealed class G2TrangChuVm
{
    public DateOnly HomNay { get; set; }
    public DateTime LucNayVn { get; set; }
    public int BuoiHomNay { get; set; }
    public int BuoiChoChot { get; set; }
    public int BuoiThieuGv { get; set; }
    public int BuoiOfflineChuaPhong { get; set; }
    public int BuoiCanGhiNhan { get; set; }
    public int CanhBaoNghi { get; set; }
    public int SoDuThap { get; set; }
    public int HocBu { get; set; }
    public int ChuaCoLop { get; set; }
    public bool KpiBiGioiHan { get; set; }
    public bool CoThongTinBaoCao { get; set; }
    public List<G2LichDayBuoiVm> LichHomNay { get; set; } = new();
}
