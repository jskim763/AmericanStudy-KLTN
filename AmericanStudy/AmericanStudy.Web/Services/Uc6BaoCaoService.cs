using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AmericanStudy.Web.Data;
using AmericanStudy.Web.Models.Entities;
using AmericanStudy.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace AmericanStudy.Web.Services;

// UC6 v1: read-only, no stateful report tables, no SaveChanges, no raw SQL writes.
// UC2, P4 and UC5 remain the source of truth for balances, progress and alerts.
public sealed partial class Uc6BaoCaoService
{
    private const int MaxDong = 200;
    private readonly AmericanStudyDbContext _db;
    private readonly TrainingTestClock _clock;
    private readonly Uc2SoBuoiService _soBuoi;
    private readonly P4TienDoHocVienService _tienDo;
    private readonly Uc5CanhBaoService _canhBao;
    private readonly Uc5DanhGiaService _danhGia;
    private readonly Uc4BuoiHocService _buoiHoc;
    private readonly Uc9PhongHocService _phongHoc;

    public Uc6BaoCaoService(AmericanStudyDbContext db, TrainingTestClock clock,
        Uc2SoBuoiService soBuoi, P4TienDoHocVienService tienDo,
        Uc5CanhBaoService canhBao, Uc5DanhGiaService danhGia,
        Uc4BuoiHocService buoiHoc, Uc9PhongHocService phongHoc)
    {
        _db = db;
        _clock = clock;
        _soBuoi = soBuoi;
        _tienDo = tienDo;
        _canhBao = canhBao;
        _danhGia = danhGia;
        _buoiHoc = buoiHoc;
        _phongHoc = phongHoc;
    }

    private DateOnly HomNay => _clock.BusinessTodayVn;
    private static string TimKiem(string? s)
    {
        var value = (s ?? "").Trim();
        return value.Length > 80 ? value[..80] : value;
    }

    private async Task<Uc6BangVm<T>> KhoiTaoAsync<T>(Uc6BoLocVm? loc, string title, string description,
        bool coNgay)
    {
        loc ??= new Uc6BoLocVm();
        loc.TuKhoa = TimKiem(loc.TuKhoa);
        string? loiNgay = null;
        if (coNgay)
        {
            // Strict VN date input independent of browser/Windows locale.
            if (!string.IsNullOrWhiteSpace(loc.TuNgayVn))
            {
                if (DateOnly.TryParseExact(loc.TuNgayVn.Trim(), "dd/MM/yyyy",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
                    loc.TuNgay = date;
                else loiNgay = "Từ ngày phải theo định dạng dd/MM/yyyy.";
            }
            if (!string.IsNullOrWhiteSpace(loc.DenNgayVn))
            {
                if (DateOnly.TryParseExact(loc.DenNgayVn.Trim(), "dd/MM/yyyy",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
                    loc.DenNgay = date;
                else loiNgay = "Đến ngày phải theo định dạng dd/MM/yyyy.";
            }
            loc.TuNgay ??= HomNay.AddDays(-30);
            loc.DenNgay ??= HomNay;
            loc.TuNgayVn = loc.TuNgay.Value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
            loc.DenNgayVn = loc.DenNgay.Value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
        }
        else
        {
            // FR34 is the current business-time snapshot, never "balance as of X".
            loc.TuNgay = null;
            loc.DenNgay = null;
        }
        var result = new Uc6BangVm<T>
        {
            Loc = loc, HomNayNghiepVu = HomNay, TieuDe = title,
            GhiChu = description, GioiHan = MaxDong
        };
        if (loiNgay != null) result.Loi = loiNgay;
        if (coNgay && (loc.TuNgay > loc.DenNgay ||
            loc.DenNgay!.Value.DayNumber - loc.TuNgay!.Value.DayNumber > 366))
            result.Loi = "Khoảng ngày không hợp lệ (từ ngày phải trước hoặc bằng đến ngày, tối đa 366 ngày).";
        result.ChuongTrinhs = await _db.ChuongTrinhs.AsNoTracking()
            .OrderBy(c => c.TenChuongTrinh)
            .Select(c => new Uc6DanhMucLocVm { Id = c.Id, Ten = c.TenChuongTrinh })
            .ToListAsync();
        result.TrinhDos = await _db.TrinhDos.AsNoTracking()
            .OrderBy(t => t.ChuongTrinhId).ThenBy(t => t.ThuTu)
            .Select(t => new Uc6DanhMucLocVm
            {
                Id = t.Id, Ten = t.ChuongTrinh.TenChuongTrinh + " – " + t.TenTrinhDo,
                ChuongTrinhId = t.ChuongTrinhId
            }).ToListAsync();
        if (loc.ChuongTrinhId.HasValue && !result.ChuongTrinhs.Any(c => c.Id == loc.ChuongTrinhId))
            result.Loi = "Chương trình không hợp lệ.";
        if (loc.TrinhDoId.HasValue && !result.TrinhDos.Any(t => t.Id == loc.TrinhDoId &&
            (!loc.ChuongTrinhId.HasValue || t.ChuongTrinhId == loc.ChuongTrinhId)))
            result.Loi = "Trình độ không thuộc chương trình được chọn.";
        return result;
    }

    private static bool KhopTuKhoa(string key, params string?[] values) =>
        key.Length == 0 || values.Any(v => v?.Contains(key, StringComparison.OrdinalIgnoreCase) == true);

    // FR34: snapshot at HomNay; historic P4 class is explicit, never silently
    // interpreted as a current class or a time-travel balance.
    public async Task<Uc6BangVm<Uc6VanHanhDongVm>> VanHanhAsync(Uc6BoLocVm? loc)
    {
        var vm = await KhoiTaoAsync<Uc6VanHanhDongVm>(loc,
            "UC6 – Báo cáo vận hành (FR34)",
            "Ảnh chụp tại hôm nay theo đồng hồ nghiệp vụ. Số dư lấy từ UC2; cảnh báo mở từ UC5; bài cần bù chỉ tính các bài lớp đối chiếu đã dạy/chốt mà học viên chưa có mặt (P4 BR07). Bài lớp chưa dạy không tính. Không lọc theo ngày lịch sử.", false);
        if (vm.Loi != null) return vm;
        var f = vm.Loc;
        var hvAll = await _db.HocViens.AsNoTracking()
            .Include(x => x.TrinhDo).ThenInclude(x => x!.ChuongTrinh)
            .Include(x => x.NguoiPhuTrach)
            .OrderBy(x => x.MaHocVien).ToListAsync();
        var ids = hvAll.Select(x => x.Id).ToArray();
        var stages = await _db.ThanhVienLops.AsNoTracking()
            .Where(t => ids.Contains(t.HocVienId))
            .Include(t => t.LopHoc).ThenInclude(l => l.TrinhDo).ThenInclude(t => t.ChuongTrinh)
            .ToListAsync();
        var hopDongs = await _db.HopDongs.AsNoTracking()
            .Include(h => h.ChuongTrinh)
            .Where(x => ids.Contains(x.HocVienId) && x.NgayBatDau <= HomNay &&
                (!x.NgayKetThuc.HasValue || x.NgayKetThuc.Value >= HomNay))
            .ToListAsync();
        // UC5's current open alert list: identical interpretation of statuses.
        // UC5 lists up to 200 rows after filtering; warn if this snapshot exceeds that limit.
        var canhBaoOpen = await _canhBao.DanhSachAsync(null, "all", TrangThaiCanhBao.Open);
        if (canhBaoOpen.TongDangMo > canhBaoOpen.DanhSach.Count)
            vm.GhiChu += " CẢNH BÁO: UC5 đang giới hạn 200 cảnh báo gần nhất; cột cảnh báo không đầy đủ nếu có trên 200 cảnh báo mở.";
        var canhTheoHv = canhBaoOpen.DanhSach.ToLookup(x => x.HocVienId);
        var stageByHv = stages.ToLookup(x => x.HocVienId);
        var hdByHv = hopDongs.ToLookup(x => x.HocVienId);
        foreach (var hv in hvAll)
        {
            if (f.ChiCuaToi && (!f.NguoiDangXemId.HasValue ||
                hv.NguoiPhuTrachId != f.NguoiDangXemId.Value)) continue;
            var thanhVien = stageByHv[hv.Id].ToList();
            var latest = thanhVien
                .Where(t => (!f.TrinhDoId.HasValue || t.LopHoc.TrinhDoId == f.TrinhDoId) &&
                    (!f.ChuongTrinhId.HasValue ||
                     t.LopHoc.TrinhDo.ChuongTrinhId == f.ChuongTrinhId))
                .OrderByDescending(t => t.NgayVao).ThenByDescending(t => t.Id).FirstOrDefault();
            var dangHoc = thanhVien
                .Where(t => t.NgayVao <= HomNay && (!t.NgayRa.HasValue || t.NgayRa.Value > HomNay))
                .OrderByDescending(t => t.NgayVao).ThenByDescending(t => t.Id).FirstOrDefault();
            if (!KhopTuKhoa(f.TuKhoa ?? "", hv.MaHocVien, hv.HoTen,
                latest?.LopHoc.MaLop, dangHoc?.LopHoc.MaLop)) continue;
            var hopDong = hdByHv[hv.Id].Where(h => !f.ChuongTrinhId.HasValue ||
                    h.ChuongTrinhId == f.ChuongTrinhId)
                .OrderByDescending(h => h.NgayBatDau).ThenByDescending(h => h.Id).FirstOrDefault();
            // A selected historical level is allowed even after BR16(a) promotion.
            bool khopTrinhDo = !f.TrinhDoId.HasValue || latest != null || hv.TrinhDoId == f.TrinhDoId;
            bool khopChuongTrinh = !f.ChuongTrinhId.HasValue || latest != null ||
                hopDong != null || hv.TrinhDo?.ChuongTrinhId == f.ChuongTrinhId;
            if (!khopTrinhDo || !khopChuongTrinh) continue;

            var row = new Uc6VanHanhDongVm
            {
                HocVienId = hv.Id, HopDongId = hopDong?.Id,
                LopDoiChieuId = latest?.LopHocId,
                NguoiPhuTrachId = hv.NguoiPhuTrachId,
                NguoiPhuTrach = hv.NguoiPhuTrach?.UserName ?? "—",
                NgayCanhBaoNghi = canhTheoHv[hv.Id]
                    .Where(x => x.Loai == LoaiCanhBao.Absence)
                    .OrderBy(x => x.ThoiDiemTao).Select(x => (DateTime?)x.ThoiDiemTao).FirstOrDefault(),
                NgayCanhBaoSoDu = canhTheoHv[hv.Id]
                    .Where(x => x.Loai == LoaiCanhBao.LowBalance)
                    .OrderBy(x => x.ThoiDiemTao).Select(x => (DateTime?)x.ThoiDiemTao).FirstOrDefault(),
                MaHocVien = hv.MaHocVien, HoTen = hv.HoTen,
                TrangThaiHocVien = hv.TrangThai,
                ChuongTrinh = latest?.LopHoc.TrinhDo.ChuongTrinh.TenChuongTrinh ??
                    hopDong?.ChuongTrinh.TenChuongTrinh ??
                    hv.TrinhDo?.ChuongTrinh.TenChuongTrinh ?? "Chưa xác định",
                TrinhDo = latest?.LopHoc.TrinhDo.TenTrinhDo ??
                    (hv.TrinhDo?.ChuongTrinhId == (hopDong?.ChuongTrinhId ?? hv.TrinhDo?.ChuongTrinhId)
                        ? hv.TrinhDo?.TenTrinhDo : null) ?? "Chưa xác định",
                LopDoiChieu = latest?.LopHoc.MaLop ?? "—",
                LopHienTai = dangHoc?.LopHoc.MaLop ?? "—",
                // Must match UC1/HocVienController.ChiChuaCoLop exactly:
                // only STUDYING students with no active class membership today.
                ChuaCoLop = hv.TrangThai == TrangThaiHocVien.Studying && dangHoc == null,
                MaHopDong = hopDong?.MaHopDong ?? "—",
                CanhBaoNghiMo = canhTheoHv[hv.Id].Count(x => x.Loai == LoaiCanhBao.Absence),
                CanhBaoSoDuMo = canhTheoHv[hv.Id].Count(x => x.Loai == LoaiCanhBao.LowBalance)
            };
            if (hopDong != null)
            {
                var (soCai, daHoc) = await _soBuoi.DemSoBuoiAsync(hopDong);
                row.SoDu = soCai - daHoc;
            }
            if (latest != null)
            {
                var p = await _tienDo.LayTienDoAsync(latest.LopHocId, hv.Id);
                if (p != null)
                {
                    row.CoDuLieuTienDoP4 = true;
                    if (!p.LaAdvanced)
                    {
                        // Source of truth P4 BR07: only lessons ALREADY TAUGHT by
                        // the reference class are actionable as makeup today.
                        // Lessons scheduled in the future are not "missing" (FR34).
                        row.SoBaiThieu = p.KyNangs.Sum(x =>
                            x.BaiChuaCoMat.Count(b => b.LopCuDaDayBaiNay));
                        row.ChiTietBaiThieu = string.Join("; ", p.KyNangs
                            .Select(k => new { k.TenKyNang,
                                Count = k.BaiChuaCoMat.Count(b => b.LopCuDaDayBaiNay) })
                            .Where(x => x.Count > 0)
                            .Select(x => $"{x.TenKyNang}: {x.Count} bài"));
                        row.ChiTietBaiCanBu = string.Join("; ", p.KyNangs
                            .Select(k => new { k.TenKyNang,
                                Bai = k.BaiChuaCoMat.Where(b => b.LopCuDaDayBaiNay)
                                    .Select(b => b.SoThuTu + ". " + b.TenBai).ToList() })
                            .Where(x => x.Bai.Count > 0)
                            .Select(x => x.TenKyNang + ": " + string.Join(", ", x.Bai)));
                    }
                }
                else
                {
                    // If P4 cannot resolve the requested historic reference,
                    // 0 would falsely mean all lessons are complete.
                    row.GhiChuTienDo = "Không có dữ liệu P4 – xem P4";
                }
            }
            // Group tabs are applied only after reading the whole filtered population.
            // Old ChiCanChuY/ChiChuaCoLop flags are replaced by named group cards.
            if (vm.Dong.Count >= MaxDong) { vm.CatGioiHan = true; break; }
            vm.Dong.Add(row);
        }
        return vm;
    }

    // FR35: BR07 cumulative progress is NOT retroactively recomputed by the
    // attendance date filter. Period attendance is a separate UC4 read-only metric.
    public async Task<Uc6BangVm<Uc6TienDoDongVm>> TienDoAsync(Uc6BoLocVm? loc)
    {
        var vm = await KhoiTaoAsync<Uc6TienDoDongVm>(loc,
            "UC6 – Báo cáo tiến độ và kết quả (FR35)",
            "Tiến độ/bài chưa có mặt là số tích lũy từ P4 BR07 (kể cả bài lớp chưa dạy); khác với bài cần bù FR34. Từ–đến chỉ lọc chuyên cần trong kỳ. Điểm đánh giá theo phiếu UC5 cùng trình độ.", true);
        if (vm.Loi != null) return vm;
        var f = vm.Loc;
        var tvs = await _db.ThanhVienLops.AsNoTracking()
            .Include(t => t.HocVien)
            .Include(t => t.LopHoc).ThenInclude(l => l.TrinhDo).ThenInclude(t => t.ChuongTrinh)
            .Where(t => (!f.TrinhDoId.HasValue || t.LopHoc.TrinhDoId == f.TrinhDoId) &&
                (!f.ChuongTrinhId.HasValue || t.LopHoc.TrinhDo.ChuongTrinhId == f.ChuongTrinhId))
            .ToListAsync();
        var selected = tvs.Where(t => (!f.ChiCuaToi ||
                (f.NguoiDangXemId.HasValue && t.HocVien.NguoiPhuTrachId == f.NguoiDangXemId.Value)) &&
                KhopTuKhoa(f.TuKhoa ?? "", t.HocVien.MaHocVien,
                t.HocVien.HoTen, t.LopHoc.MaLop))
            .GroupBy(t => t.HocVienId)
            .Select(g => g.OrderByDescending(t => t.NgayVao).ThenByDescending(t => t.Id).First())
            .OrderBy(t => t.HocVien.MaHocVien).ToList();
        foreach (var tv in selected)
        {
            var progress = await _tienDo.LayTienDoAsync(tv.LopHocId, tv.HocVienId);
            if (progress == null)
            {
                // P4 is authoritative. Never fabricate 0 progress when P4
                // cannot return a result (e.g. invalid/missing reference).
                if (vm.Dong.Count >= MaxDong) { vm.CatGioiHan = true; return vm; }
                vm.Dong.Add(new Uc6TienDoDongVm
                {
                    KhongCoDuLieuP4 = true,
                    HocVienId = tv.HocVienId, LopHocId = tv.LopHocId,
                    TrinhDoId = tv.LopHoc.TrinhDoId,
                    LaAdvanced = tv.LopHoc.TrinhDo.LaTrinhDoCuoi,
                    MaHocVien = tv.HocVien.MaHocVien, HoTen = tv.HocVien.HoTen,
                    ChuongTrinh = tv.LopHoc.TrinhDo.ChuongTrinh.TenChuongTrinh,
                    TrinhDo = tv.LopHoc.TrinhDo.TenTrinhDo,
                    MaLop = tv.LopHoc.MaLop,
                    KyNang = "—"
                });
                continue;
            }
            var bangDiem = await _danhGia.LayBangDiemAsync(tv.HocVienId);
            var phieu = bangDiem == null ? new List<Uc5PhieuDiemVm>() :
                bangDiem.PhieuDiems.Where(x =>
                    x.ChuongTrinh == tv.LopHoc.TrinhDo.ChuongTrinh.TenChuongTrinh &&
                    x.TrinhDo == tv.LopHoc.TrinhDo.TenTrinhDo).ToList();
            var diemDau = phieu.FirstOrDefault(x => x.Loai == LoaiDanhGia.Entry);
            var diemCuoi = phieu.FirstOrDefault(x => x.Loai == LoaiDanhGia.Final);
            string FormatDiem(decimal d, decimal max) => $"{d:0.##}/{max:0.##}";
            foreach (var kyNang in progress.KyNangs)
            {
                // Attendance in period, limited to explicitly recorded main-class
                // locked attendances; not a substitute for BR07's full validity check.
                var luots = await _db.LuotThamDus.AsNoTracking()
                    .Where(x => x.HocVienId == tv.HocVienId && x.DeletedAt == null &&
                        x.Loai == LoaiLuotThamDu.Main && x.CoMat != null &&
                        x.BuoiHoc.TrangThai == TrangThaiBuoiHoc.Locked &&
                        x.BuoiHoc.Ngay >= f.TuNgay!.Value && x.BuoiHoc.Ngay <= f.DenNgay!.Value &&
                        x.BuoiHoc.CaGoc.KyNangId == kyNang.KyNangId &&
                        x.BuoiHoc.CaGoc.LopHoc.TrinhDoId == tv.LopHoc.TrinhDoId)
                    .Select(x => new { x.CoMat }).ToListAsync();
                if (vm.Dong.Count >= MaxDong) { vm.CatGioiHan = true; return vm; }
                vm.Dong.Add(new Uc6TienDoDongVm
                {
                    HocVienId = tv.HocVienId, LopHocId = tv.LopHocId,
                    TrinhDoId = tv.LopHoc.TrinhDoId,
                    MaHocVien = progress.MaHocVien, HoTen = progress.HoTen,
                    ChuongTrinh = progress.TenChuongTrinh, TrinhDo = progress.TenTrinhDoLop,
                    MaLop = progress.MaLop, KyNang = kyNang.TenKyNang,
                    LuotCoMatHopLe = kyNang.SoLuotCoMatHopLe,
                    TyLeLuotHopLe = Math.Min(100m,
                        Math.Round(kyNang.SoLuotCoMatHopLe * 100m / 15m, 1)),
                    Du15MoiKyNang = progress.Du15MoiKyNang,
                    LaAdvanced = progress.LaAdvanced,
                    LuotChinh = kyNang.SoLuotChinh, LuotHocBu = kyNang.SoLuotHocBu,
                    BaiDaHoc = kyNang.SoBaiDaCoMat, BaiTrongDanhMuc = kyNang.SoBaiTrongDanhMuc,
                    BaiConThieu = kyNang.BaiChuaCoMat.Count,
                    DiemDanhTrongKy = luots.Count,
                    CoMatTrongKy = luots.Count(x => x.CoMat == true),
                    DiemDauVao = diemDau == null ? "—" : FormatDiem(diemDau.Diem, diemDau.DiemToiDa),
                    DiemCuoiKhoa = diemCuoi == null ? "—" : FormatDiem(diemCuoi.Diem, diemCuoi.DiemToiDa)
                });
            }
        }
        return vm;
    }

    private static DateOnly DauTuan(DateOnly date) =>
        date.AddDays(-(((int)date.DayOfWeek + 6) % 7));

    // FR36: aggregate one time per buoi_hoc; attendance one time per main
    // student record. Teacher resolver delegates to UC4 (teacher/substitute priority).
    public async Task<Uc6BangVm<Uc6NguonLucDongVm>> NguonLucAsync(Uc6BoLocVm? loc)
    {
        var vm = await KhoiTaoAsync<Uc6NguonLucDongVm>(loc,
            "UC6 – Báo cáo lớp và nguồn lực (FR36)",
            "Sĩ số theo giai đoạn [ngày vào, ngày ra) tại hôm nay. Tải dạy theo tuần là số buổi chưa hủy theo GV thực tế; sử dụng phòng đếm từng buổi Offline có phòng, không tính FR60 Online.", true);
        if (vm.Loi != null) return vm;
        var f = vm.Loc;
        var lops = await _db.LopHocs.AsNoTracking()
            .Include(l => l.TrinhDo).ThenInclude(t => t.ChuongTrinh)
            .Include(l => l.HinhThucLoaiLop)
            .Where(l => (!f.TrinhDoId.HasValue || l.TrinhDoId == f.TrinhDoId) &&
                (!f.ChuongTrinhId.HasValue || l.TrinhDo.ChuongTrinhId == f.ChuongTrinhId))
            .OrderBy(l => l.MaLop).ToListAsync();
        lops = lops.Where(l => KhopTuKhoa(f.TuKhoa ?? "", l.MaLop,
            l.TrinhDo.TenTrinhDo)).ToList();
        var ids = lops.Select(l => l.Id).ToArray();
        var tvs = await _db.ThanhVienLops.AsNoTracking()
            .Where(t => ids.Contains(t.LopHocId) && t.NgayVao <= HomNay &&
                (!t.NgayRa.HasValue || t.NgayRa.Value > HomNay))
            .Select(t => new { t.LopHocId, t.HocVienId }).ToListAsync();
        var buois = await _db.BuoiHocs.AsNoTracking()
            .Where(b => ids.Contains(b.CaGoc.LopHocId) &&
                b.Ngay >= f.TuNgay!.Value && b.Ngay <= f.DenNgay!.Value)
            .Select(b => new
            {
                b.Id, b.Ngay, b.TrangThai, b.LoaiBuoi, b.GvDayThayId,
                b.PhongHocId, MaPhong = b.PhongHoc != null ? b.PhongHoc.MaPhong : null,
                b.HocOnlineThay, LopId = b.CaGoc.LopHocId
            }).ToListAsync();
        // Explicitly marked main-class attendance in period, after locked sessions only.
        var bIds = buois.Where(b => b.TrangThai == TrangThaiBuoiHoc.Locked)
            .Select(b => b.Id).ToArray();
        var luots = await _db.LuotThamDus.AsNoTracking()
            .Where(x => bIds.Contains(x.BuoiHocId) && x.DeletedAt == null &&
                x.Loai == LoaiLuotThamDu.Main && x.CoMat != null)
            .Select(x => new { x.BuoiHocId, x.HocVienId, x.CoMat }).ToListAsync();
        var byLop = buois.ToLookup(b => b.LopId);
        var memByLop = tvs.ToLookup(t => t.LopHocId);
        var allTeaching = new Dictionary<long, List<(DateOnly Week, string Name, long? Id, bool Substitute)>>();
        // Resolve actual teacher using UC4's normal session-level rules.
        foreach (var b in buois.Where(b => b.TrangThai != TrangThaiBuoiHoc.Cancelled))
        {
            var teacher = await _buoiHoc.LayGvThucTeBaoCaoAsync(b.Id);
            if (!allTeaching.TryGetValue(b.LopId, out var teacherRows))
                allTeaching[b.LopId] = teacherRows = new();
            if (teacher.Id.HasValue)
                teacherRows.Add((DauTuan(b.Ngay), teacher.Name, teacher.Id, b.GvDayThayId.HasValue));
        }
        foreach (var lop in lops)
        {
            if (vm.Dong.Count >= MaxDong) { vm.CatGioiHan = true; break; }
            var b = byLop[lop.Id].ToList();
            var luotTheoBuoi = luots.Where(l => b.Any(x => x.Id == l.BuoiHocId)).ToList();
            var teach = allTeaching.GetValueOrDefault(lop.Id) ?? new();
            var teacherLoad = teach.GroupBy(x => new { x.Week, x.Id, x.Name })
                .OrderBy(g => g.Key.Week).ThenBy(g => g.Key.Name)
                .Select(g => $"{g.Key.Name} (tuần {g.Key.Week:dd/MM}): {g.Count()} buổi");
            var roomUses = b.Where(x => x.PhongHocId.HasValue && !x.HocOnlineThay &&
                    lop.HinhThucLoaiLop.HinhThuc == HinhThucHoc.Offline &&
                    x.TrangThai != TrangThaiBuoiHoc.Cancelled).ToList();
            vm.Dong.Add(new Uc6NguonLucDongVm
            {
                LopId = lop.Id,
                MaLop = lop.MaLop,
                ChuongTrinh = lop.TrinhDo.ChuongTrinh.TenChuongTrinh,
                TrinhDo = lop.TrinhDo.TenTrinhDo,
                HinhThucLoaiLop = lop.HinhThucLoaiLop.HinhThuc + "/" + lop.HinhThucLoaiLop.Loai,
                TrangThai = lop.TrangThai,
                SiSoHienTai = memByLop[lop.Id].Select(t => t.HocVienId).Distinct().Count(),
                SucChua = lop.HinhThucLoaiLop.SucChua,
                BuoiTheoLichTrongKy = b.Count(x => x.LoaiBuoi == LoaiBuoiHoc.Regular),
                BuoiDaChot = b.Count(x => x.TrangThai == TrangThaiBuoiHoc.Locked),
                BuoiDaHuy = b.Count(x => x.TrangThai == TrangThaiBuoiHoc.Cancelled),
                BuoiDayThay = teach.Count(x => x.Substitute),
                CoMatChinhTrongKy = luotTheoBuoi.Count(x => x.CoMat == true),
                DiemDanhChinhTrongKy = luotTheoBuoi.Count,
                LuotDungPhong = roomUses.Count,
                PhongSuDung = string.Join("; ", roomUses.GroupBy(x => x.MaPhong ?? "?")
                    .OrderBy(g => g.Key).Select(g => $"{g.Key}: {g.Count()} buổi")),
                GiaoVienTrongKy = string.Join("; ", teach.Select(x => x.Name).Distinct().OrderBy(x => x)),
                TaiDayTheoTuan = string.Join("; ", teacherLoad)
            });
        }
        return vm;
    }
}
