using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using AmericanStudy.Web.Models.Entities;

namespace AmericanStudy.Web.ViewModels;

// P4 dot 1: danh gia TRINH DO CUA LOP, khong thay tien do tung hoc vien.
public sealed class P4KyNangTienDoVm
{
    public long KyNangId { get; set; }
    public string TenKyNang { get; set; } = "";
    public int SoCa { get; set; }
    public int SoBuoiTheoLich { get; set; }
    public int DaChotHopLeTheoThoiGian { get; set; }
    public int DaChotTrongTuongLai { get; set; }
    public int ChuaChot { get; set; }
    public int DaHuy { get; set; }
}

public sealed class P4ThanhVienVm
{
    public long HocVienId { get; set; }
    public string MaHocVien { get; set; } = "";
    public string HoTen { get; set; } = "";
    public DateOnly NgayVao { get; set; }
    public DateOnly? NgayRa { get; set; }
    public string TrangThai { get; set; } = "";
}

public sealed class P4LopChiTietVm
{
    public long LopHocId { get; set; }
    public string MaLop { get; set; } = "";
    public string TenChuongTrinh { get; set; } = "";
    public string TenTrinhDo { get; set; } = "";
    public string TenTrinhDoTiepTheo { get; set; } = "";
    public bool LaTrinhDoCuoi { get; set; }
    public string TrangThaiLop { get; set; } = "";
    public bool DaXoaMem { get; set; }
    public DateOnly NgayBatDau { get; set; }
    public DateOnly NgayDoiChieu { get; set; }
    public DateOnly? NgayDaXacNhan { get; set; }
    public int SoThanhVienHienTai { get; set; }
    public int SoThanhVienChoVao { get; set; }
    public bool DuCaDungKyNang { get; set; }
    public bool CoBuoiDaChotTrongTuongLai { get; set; }
    public bool CoTrinhDoTiepTheo { get; set; }
    public string ChuKyDoiChieu { get; set; } = "";
    public List<P4KyNangTienDoVm> KyNangs { get; set; } = new();
    public List<P4ThanhVienVm> ThanhViens { get; set; } = new();

    // BR08: 15 buoi REGULAR LOCKED da dien ra CHO MOI KY NANG.
    public bool DuDieuKienXacNhanLenTrinhDo =>
        TrangThaiLop == TrangThaiLopHoc.Active && !DaXoaMem &&
        !LaTrinhDoCuoi && CoTrinhDoTiepTheo && !NgayDaXacNhan.HasValue &&
        NgayBatDau <= NgayDoiChieu && DuCaDungKyNang &&
        !CoBuoiDaChotTrongTuongLai && KyNangs.Count > 0 &&
        KyNangs.TrueForAll(k => k.DaChotHopLeTheoThoiGian >= 15);

    // BR20: chi NHAC mo khoa; DOT 1 khong sinh lich hay phan cong.
    public bool DuDieuKienNhacAdvanced =>
        TrangThaiLop == TrangThaiLopHoc.Active && !DaXoaMem &&
        LaTrinhDoCuoi && NgayBatDau <= NgayDoiChieu &&
        DuCaDungKyNang && SoThanhVienHienTai > 0 &&
        !CoBuoiDaChotTrongTuongLai && KyNangs.Count > 0 &&
        KyNangs.TrueForAll(k => k.SoBuoiTheoLich >= 15 && k.ChuaChot == 0);
}

public sealed class P4DanhSachVm
{
    public string TuKhoa { get; set; } = "";
    public List<P4LopChiTietVm> DanhSach { get; set; } = new();
}

public sealed class P4XacNhanLopVm
{
    [Range(1, long.MaxValue)] public long LopHocId { get; set; }
    [Required] public DateOnly NgayXacNhan { get; set; }
    [Required, StringLength(64, MinimumLength = 64)]
    public string ChuKyDoiChieu { get; set; } = "";
    public bool DaDoiChieuDu15MoiKyNang { get; set; }
    public bool DaHieuChuaChuyenHocVien { get; set; }
}

public sealed record P4KetQua(bool ThanhCong, string ThongBao)
{
    public static P4KetQua Dat(string thongBao) => new(true, thongBao);
    public static P4KetQua Loi(string thongBao) => new(false, thongBao);
}
