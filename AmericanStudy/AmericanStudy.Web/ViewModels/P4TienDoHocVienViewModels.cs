using System;
using System.Collections.Generic;
using System.Linq;

namespace AmericanStudy.Web.ViewModels;

// P4 dot 2: BR07/BR16 READ-ONLY. Do not use this view model to write a promotion.
public sealed class P4BaiChuaHocVm
{
    public long BaiHocId { get; set; }
    public byte SoThuTu { get; set; }
    public string TenBai { get; set; } = "";
    public bool LopCuDaDayBaiNay { get; set; }
}

public sealed class P4TienDoKyNangHocVienVm
{
    public long KyNangId { get; set; }
    public string TenKyNang { get; set; } = "";
    public int SoLuotCoMatHopLe { get; set; }
    public int SoLuotChinh { get; set; }
    public int SoLuotHocBu { get; set; }
    public int SoLuotChotTuongLai { get; set; }
    public int SoLuotKhongDuDieuKien { get; set; }
    public int SoBaiTrongDanhMuc { get; set; }
    public int SoBaiDaCoMat { get; set; }
    public List<P4BaiChuaHocVm> BaiChuaCoMat { get; set; } = new();

    // Student's attendance is separate from the class's 15 regular locked sessions.
    public bool Du15Luot => SoLuotCoMatHopLe >= 15;
    public int SoBaiLopCuDaDayChuaHoc => BaiChuaCoMat.Count(x => x.LopCuDaDayBaiNay);
}

public sealed class P4TienDoHocVienVm
{
    public long LopHocId { get; set; }
    public string MaLop { get; set; } = "";
    public string TenChuongTrinh { get; set; } = "";
    public string TenTrinhDoLop { get; set; } = "";
    public bool LaAdvanced { get; set; }
    public bool LopDaXacNhanBr08 { get; set; }
    public DateOnly? NgayXacNhanLop { get; set; }
    public long HocVienId { get; set; }
    public string MaHocVien { get; set; } = "";
    public string HoTen { get; set; } = "";
    public string TrangThaiHocVien { get; set; } = "";
    public string TenTrinhDoHienTai { get; set; } = "";
    public bool TrinhDoHocVienKhopLop { get; set; }
    public bool CoHopDongHieuLuc { get; set; }
    public DateOnly NgayVao { get; set; }
    public DateOnly? NgayRa { get; set; }
    public DateOnly NgayDoiChieu { get; set; }
    public bool DangChoNgayVao { get; set; }
    public bool DaRoiLopCu { get; set; }
    public bool DangBatGioGia { get; set; }
    public List<P4TienDoKyNangHocVienVm> KyNangs { get; set; } = new();
    public int SoLuotKhongThuocKyNangLop { get; set; }

    public bool Du15MoiKyNang => !LaAdvanced && KyNangs.Count > 0 &&
        KyNangs.TrueForAll(k => k.Du15Luot);
    public bool DanhMucBaiDayDu => !LaAdvanced && KyNangs.Count > 0 &&
        KyNangs.TrueForAll(k => k.SoBaiTrongDanhMuc == 15);
    public bool CoBaiCuDaDayChuaHoc => KyNangs.Any(k => k.SoBaiLopCuDaDayChuaHoc > 0);
    public bool CoBaiTrongDanhMucChuaHoc => KyNangs.Any(k => k.BaiChuaCoMat.Count > 0);
    public bool CoDuLieuCanRasoat => SoLuotKhongThuocKyNangLop > 0 ||
        KyNangs.Any(k => k.SoLuotKhongDuDieuKien > 0 || k.SoLuotChotTuongLai > 0);
}
