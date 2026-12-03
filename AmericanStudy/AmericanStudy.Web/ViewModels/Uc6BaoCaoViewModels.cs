using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace AmericanStudy.Web.ViewModels;

// UC6: no stored aggregates. All report values are derived read-only from existing services.
public sealed class Uc6BoLocVm
{
    public long? ChuongTrinhId { get; set; }
    public long? TrinhDoId { get; set; }
    public string? TuKhoa { get; set; }
    public DateOnly? TuNgay { get; set; }
    public DateOnly? DenNgay { get; set; }
    public bool ChiCanChuY { get; set; }
    public bool ChiChuaCoLop { get; set; }
    // v1.2 view selectors. Cards act as report tabs; CSV reuses the same selector.
    public string? Nhom { get; set; } = "can_chu_y";
    public string? NhomTienDo { get; set; } = "thuong";
    public string? NhomNguonLuc { get; set; } = "lop";
    public bool ChiCuaToi { get; set; }
    // Form and tab links include this sentinel so an explicit unchecked checkbox
    // does not get mistaken for the first visit (where staff defaults to "mine").
    public bool BoLocDaGui { get; set; }
    // Public filter option; always verified against real role=staff in controller.
    public long? NguoiPhuTrachId { get; set; }
    [BindNever]
    public long? NguoiDangXemId { get; set; }
    public bool AnLopDaDong { get; set; } = true;
    public bool HienKhongHoatDong { get; set; }
    // Explicit Vietnamese display/input. Service parses dd/MM/yyyy, never locale-dependent MM/dd/yyyy.
    public string? TuNgayVn { get; set; }
    public string? DenNgayVn { get; set; }
}

public sealed class Uc6DanhMucLocVm
{
    public long Id { get; set; }
    public string Ten { get; set; } = "";
    public long? ChuongTrinhId { get; set; }
}

public sealed class Uc6BangVm<T>
{
    public Uc6BoLocVm Loc { get; set; } = new();
    public DateOnly HomNayNghiepVu { get; set; }
    public string TieuDe { get; set; } = "";
    public string GhiChu { get; set; } = "";
    public string? Loi { get; set; }
    public List<Uc6DanhMucLocVm> ChuongTrinhs { get; set; } = new();
    public List<Uc6DanhMucLocVm> TrinhDos { get; set; } = new();
    public List<T> Dong { get; set; } = new();
    public bool CatGioiHan { get; set; }
    public int GioiHan { get; set; } = 200;
}

public sealed class Uc6VanHanhDongVm
{
    public long HocVienId { get; set; }
    public long? HopDongId { get; set; }
    public long? LopDoiChieuId { get; set; }
    public long NguoiPhuTrachId { get; set; }
    public string NguoiPhuTrach { get; set; } = "";
    public DateTime? NgayCanhBaoNghi { get; set; }
    // G2: earliest currently open alert for each type (business date).
    public int? TuoiCanhBaoNghi { get; set; }
    public int? TuoiCanhBaoSoDu { get; set; }
    // Only populated by the STAFF controller, never for head reports/CSV.
    public string? SoLienHe { get; set; }
    public string? NhanLienHe { get; set; }
    public DateTime? NgayCanhBaoSoDu { get; set; }
    public string ChiTietBaiCanBu { get; set; } = "";
    public string MaHocVien { get; set; } = "";
    public string HoTen { get; set; } = "";
    public string TrangThaiHocVien { get; set; } = "";
    public string ChuongTrinh { get; set; } = "";
    public string TrinhDo { get; set; } = "";
    public string LopDoiChieu { get; set; } = "";
    public string LopHienTai { get; set; } = "";
    public bool ChuaCoLop { get; set; }
    public string MaHopDong { get; set; } = "";
    public int? SoDu { get; set; }
    public int CanhBaoNghiMo { get; set; }
    public int CanhBaoSoDuMo { get; set; }
    public int SoBaiThieu { get; set; }
    // P4 progress may be unavailable if there is no valid reference membership.
    // In that case display dash, not a misleading 0.
    public bool CoDuLieuTienDoP4 { get; set; }
    public string GhiChuTienDo { get; set; } = "";
    public string ChiTietBaiThieu { get; set; } = "";
}

public sealed class Uc6TienDoDongVm
{
    // Display P4-unavailable historical students instead of silently dropping rows.
    public bool KhongCoDuLieuP4 { get; set; }
    public long HocVienId { get; set; }
    public long LopHocId { get; set; }
    public long TrinhDoId { get; set; }
    public string MaHocVien { get; set; } = "";
    public string HoTen { get; set; } = "";
    public string ChuongTrinh { get; set; } = "";
    public string TrinhDo { get; set; } = "";
    public string MaLop { get; set; } = "";
    public string KyNang { get; set; } = "";
    public int LuotCoMatHopLe { get; set; }
    public decimal TyLeLuotHopLe { get; set; }
    public bool Du15MoiKyNang { get; set; }
    public bool LaAdvanced { get; set; }
    public int LuotChinh { get; set; }
    public int LuotHocBu { get; set; }
    public int BaiDaHoc { get; set; }
    public int BaiTrongDanhMuc { get; set; }
    public int BaiConThieu { get; set; }
    public int CoMatTrongKy { get; set; }
    public int DiemDanhTrongKy { get; set; }
    public string DiemDauVao { get; set; } = "";
    public string DiemCuoiKhoa { get; set; } = "";
}

public sealed class Uc6NguonLucDongVm
{
    public long LopId { get; set; }
    public string MaLop { get; set; } = "";
    public string ChuongTrinh { get; set; } = "";
    public string TrinhDo { get; set; } = "";
    public string HinhThucLoaiLop { get; set; } = "";
    public string TrangThai { get; set; } = "";
    public int SiSoHienTai { get; set; }
    public int SucChua { get; set; }
    public int BuoiTheoLichTrongKy { get; set; }
    public int BuoiDaChot { get; set; }
    public int BuoiDaHuy { get; set; }
    public int BuoiDayThay { get; set; }
    public int CoMatChinhTrongKy { get; set; }
    public int DiemDanhChinhTrongKy { get; set; }
    public int LuotDungPhong { get; set; }
    public string PhongSuDung { get; set; } = "";
    public string GiaoVienTrongKy { get; set; } = "";
    public string TaiDayTheoTuan { get; set; } = "";
}

public sealed class Uc6BoLocViewVm
{
    public Uc6BoLocVm Loc { get; set; } = new();
    public List<Uc6DanhMucLocVm> ChuongTrinhs { get; set; } = new();
    public List<Uc6DanhMucLocVm> TrinhDos { get; set; } = new();
    public string HanhDong { get; set; } = "";
    public string HanhDongCsv { get; set; } = "";
    public bool CoNgay { get; set; }
    public bool VanHanh { get; set; }
    public bool NguonLuc { get; set; }
    public bool LaStaff { get; set; }
    public List<Uc6DanhMucLocVm> NhanVienPhuTrachs { get; set; } = new();
    public string Nhom { get; set; } = "";
}

// Shared display vocabulary, no new database status or business rules.
public static class Uc6Nhan
{
    public static string PhanTram(decimal? value) => value.HasValue
        ? value.Value.ToString("0.#", CultureInfo.InvariantCulture) + "%" : "—";
    public static string HocVien(string? x) => x switch
    {
        "studying" => "Đang học", "paused" => "Tạm dừng", "quit" => "Nghỉ hẳn", _ => x ?? "—"
    };
    public static string Lop(string? x) => x switch
    {
        "active" => "Đang học", "closed" => "Đã đóng", _ => x ?? "—"
    };
    public static string HinhThuc(string? x) => x switch
    {
        "online/group" => "Online · Nhóm", "offline/group" => "Offline · Nhóm",
        "online/one_on_one" => "Online · 1-1", "offline/one_on_one" => "Offline · 1-1", _ => x ?? "—"
    };
}

public sealed class Uc6VanHanhV12Vm
{
    public Uc6BangVm<Uc6VanHanhDongVm> Bang { get; set; } = new();
    public List<Uc6DanhMucLocVm> NhanVienPhuTrachs { get; set; } = new();
    public string Nhom { get; set; } = "can_chu_y";
    public int ChuaCoTienDo { get; set; }
    public int TongAm => Bang.Dong.Count(r => r.SoDu < 0);
    public int TongSoDuThap => Bang.Dong.Count(r => r.SoDu < 3);
    public int TongNghi => Bang.Dong.Count(r => r.CanhBaoNghiMo > 0);
    public int TongCanBu => Bang.Dong.Count(r => r.CoDuLieuTienDoP4 && r.SoBaiThieu > 0);
    public int TongChuaCoLop => Bang.Dong.Count(r => r.ChuaCoLop);
    public int TongCanChuY => Bang.Dong.Count(r => ThuocNhom(r, "can_chu_y"));
    public static bool ThuocNhom(Uc6VanHanhDongVm r, string? nhom) => nhom switch
    {
        "so_du" => r.SoDu < 3,
        "nghi_hoc" => r.CanhBaoNghiMo > 0,
        "hoc_bu" => r.CoDuLieuTienDoP4 && r.SoBaiThieu > 0,
        "chua_lop" => r.ChuaCoLop,
        _ => r.SoDu < 3 || r.CanhBaoNghiMo > 0 ||
            (r.CoDuLieuTienDoP4 && r.SoBaiThieu > 0) || r.ChuaCoLop
    };
    public List<Uc6VanHanhDongVm> Dong => Bang.Dong.Where(r => ThuocNhom(r, Nhom))
        .OrderBy(r => r.SoDu < 0 ? 0 : r.CanhBaoNghiMo > 0 ? 1 : r.SoDu < 3 ? 2 :
                    r.SoBaiThieu > 0 ? 3 : 4)
        .ThenBy(r => r.SoDu ?? int.MaxValue).ThenBy(r => r.MaHocVien).ToList();
}

public sealed class Uc6TienDoHocVienV12Vm
{
    public long HocVienId { get; set; }
    public long LopHocId { get; set; }
    public long TrinhDoId { get; set; }
    public string MaHocVien { get; set; } = "";
    public string HoTen { get; set; } = "";
    public string MaLop { get; set; } = "";
    public string ChuongTrinh { get; set; } = "";
    public string TrinhDo { get; set; } = "";
    public bool LaAdvanced { get; set; }
    public bool KhongCoDuLieuP4 { get; set; }
    public bool Du15MoiKyNang { get; set; }
    public List<Uc6TienDoDongVm> KyNangs { get; set; } = new();
    public int CoMatTrongKy => KyNangs.Sum(x => x.CoMatTrongKy);
    public int DiemDanhTrongKy => KyNangs.Sum(x => x.DiemDanhTrongKy);
    public decimal? ChuyenCan => DiemDanhTrongKy == 0 ? null :
        Math.Round(100m * CoMatTrongKy / DiemDanhTrongKy, 1);
    public int LuotCoMatHopLe => KyNangs.Sum(x => x.LuotCoMatHopLe);
    public string DiemDauVao => KyNangs.FirstOrDefault()?.DiemDauVao ?? "—";
    public string DiemCuoiKhoa => KyNangs.FirstOrDefault()?.DiemCuoiKhoa ?? "—";
}

public sealed class Uc6TienDoTongHopV12Vm
{
    public string ChuongTrinh { get; set; } = "";
    public string TrinhDo { get; set; } = "";
    public string MaLop { get; set; } = "";
    public long LopHocId { get; set; }
    public bool LaAdvanced { get; set; }
    public int SoHocVien { get; set; }
    public int? SoDuDieuKien { get; set; }
    public decimal? TyLeHoanThanh => SoDuDieuKien.HasValue && SoHocVien > 0
        ? Math.Round(100m * SoDuDieuKien.Value / SoHocVien, 1) : null;
    public decimal? ChuyenCanTrungBinh { get; set; }
}

public sealed class Uc6TienDoV12Vm
{
    public Uc6BangVm<Uc6TienDoDongVm> Bang { get; set; } = new();
    public List<Uc6DanhMucLocVm> NhanVienPhuTrachs { get; set; } = new();
    public string Nhom { get; set; } = "thuong";
    public List<Uc6TienDoHocVienV12Vm> HocViens { get; set; } = new();
    public List<Uc6TienDoTongHopV12Vm> TongHops { get; set; } = new();
    public IEnumerable<Uc6TienDoHocVienV12Vm> DangXem => HocViens.Where(x =>
        Nhom == "advanced" ? x.LaAdvanced : !x.LaAdvanced);
}

public sealed class Uc6LopV12Vm
{
    public long LopId { get; set; }
    public string MaLop { get; set; } = "";
    public string ChuongTrinh { get; set; } = "";
    public string TrinhDo { get; set; } = "";
    public string HinhThucLoaiLop { get; set; } = "";
    public string TrangThai { get; set; } = "";
    public int SiSo { get; set; }
    public int SucChua { get; set; }
    public decimal? LapDay => SucChua == 0 ? null :
        Math.Round(100m * SiSo / SucChua, 1);
    public int BuoiDaChot { get; set; }
    public int BuoiDaHuy { get; set; }
    public int BuoiChuaHuy { get; set; }
    public int CoMatTrongKy { get; set; }
    public int DiemDanhTrongKy { get; set; }
    public decimal? ChuyenCan => DiemDanhTrongKy == 0 ? null :
        Math.Round(100m * CoMatTrongKy / DiemDanhTrongKy, 1);
}

public sealed class Uc6GvV12Vm
{
    public long GiangVienId { get; set; }
    public string Ten { get; set; } = "";
    public string Loai { get; set; } = "";
    public string KyNang { get; set; } = "";
    public int SoLop { get; set; }
    public int SoHocVien { get; set; }
    public int SoBuoiDayThay { get; set; }
    public int SoBuoiHuy { get; set; }
    public Dictionary<DateOnly,int> SoBuoiTheoTuan { get; set; } = new();
    public int TongBuoi => SoBuoiTheoTuan.Values.Sum();
    public decimal TrungBinhTuan(int soTuan) => soTuan > 0 ?
        Math.Round((decimal)TongBuoi / soTuan, 1) : 0m;
    public List<(long BuoiId, DateOnly Ngay, string MaLop, bool DaHuy)> Buois { get; set; } = new();
}

public sealed class Uc6PhongV12Vm
{
    public long PhongId { get; set; }
    public string MaPhong { get; set; } = "";
    public string TenPhong { get; set; } = "";
    public int SucChua { get; set; }
    public string TrangThai { get; set; } = "";
    public int LuotDung { get; set; }
    public int SoNgaySuDung { get; set; }
    public decimal? SiSoTrungBinh { get; set; }
    public decimal? TyLeSuDungCho => SiSoTrungBinh.HasValue && SucChua > 0
        ? Math.Round(100m * SiSoTrungBinh.Value / SucChua, 1) : null;
    public DateOnly? NgayGanNhat { get; set; }
}

public sealed class Uc6NguonLucV12Vm
{
    public Uc6BangVm<Uc6NguonLucDongVm> Bang { get; set; } = new();
    public string Nhom { get; set; } = "lop";
    public List<Uc6LopV12Vm> Lops { get; set; } = new();
    public List<Uc6GvV12Vm> GiangViens { get; set; } = new();
    public List<Uc6PhongV12Vm> Phongs { get; set; } = new();
    public List<DateOnly> Tuans { get; set; } = new();
    public int BuoiCoGvThucTe { get; set; }
    public int BuoiCoPhong { get; set; }
}

