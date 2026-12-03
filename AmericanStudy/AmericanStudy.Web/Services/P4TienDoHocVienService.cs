using System;
using System.Collections.Generic;
using System.Linq;
using AmericanStudy.Web.Data;
using AmericanStudy.Web.Models.Entities;
using AmericanStudy.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace AmericanStudy.Web.Services;

// P4 dot 2 / BR07: safe read-only view of per-skill attendance and missing lessons.
// Dot 2B: historical per-lesson credit, independent of audit JSON.
public sealed class P4TienDoHocVienService
{
    private readonly AmericanStudyDbContext _db;
    private readonly TrainingTestClock _testClock;
    private readonly P4QuyenHocBuXuyenTrinhDoService _quyenBu;

    public P4TienDoHocVienService(AmericanStudyDbContext db, TrainingTestClock testClock)
    {
        _db = db;
        _testClock = testClock;
        _quyenBu = new P4QuyenHocBuXuyenTrinhDoService(db, testClock.BusinessProvider);
    }

    private DateTime LucNay() => _testClock.BusinessNowVn;

    public async Task<P4TienDoHocVienVm?> LayTienDoAsync(long lopHocId, long hocVienId)
    {
        if (lopHocId <= 0 || hocVienId <= 0) return null;
        var lucNay = LucNay();
        var homNay = DateOnly.FromDateTime(lucNay);
        var lop = await _db.LopHocs.AsNoTracking()
            .Include(x => x.TrinhDo).ThenInclude(x => x.ChuongTrinh)
            .SingleOrDefaultAsync(x => x.Id == lopHocId);
        if (lop == null) return null;

        // Prevent links from showing a student who does not belong to this class.
        // Future membership is intentionally visible with a separate label.
        var tv = await _db.ThanhVienLops.AsNoTracking()
            .Include(x => x.HocVien).ThenInclude(x => x.TrinhDo)
            .Where(x => x.LopHocId == lopHocId && x.HocVienId == hocVienId)
            .OrderByDescending(x => x.NgayVao).FirstOrDefaultAsync();
        if (tv == null || tv.HocVien.DeletedAt.HasValue) return null;

        var hv = tv.HocVien;
        var vm = new P4TienDoHocVienVm
        {
            LopHocId = lop.Id,
            MaLop = lop.MaLop,
            TenChuongTrinh = lop.TrinhDo.ChuongTrinh.TenChuongTrinh,
            TenTrinhDoLop = lop.TrinhDo.TenTrinhDo,
            LaAdvanced = lop.TrinhDo.LaTrinhDoCuoi,
            LopDaXacNhanBr08 = lop.NgayXacNhanLenTrinhDo.HasValue,
            NgayXacNhanLop = lop.NgayXacNhanLenTrinhDo,
            HocVienId = hv.Id,
            MaHocVien = hv.MaHocVien,
            HoTen = hv.HoTen,
            TrangThaiHocVien = hv.TrangThai,
            TenTrinhDoHienTai = hv.TrinhDo?.TenTrinhDo ?? "Chưa xác định",
            TrinhDoHocVienKhopLop = hv.TrinhDoId == lop.TrinhDoId,
            CoHopDongHieuLuc = await _db.HopDongs.AsNoTracking().AnyAsync(h =>
                h.HocVienId == hv.Id && h.ChuongTrinhId == lop.TrinhDo.ChuongTrinhId &&
                h.NgayBatDau <= homNay && (!h.NgayKetThuc.HasValue ||
                    h.NgayKetThuc.Value >= homNay)),
            NgayVao = tv.NgayVao,
            NgayRa = tv.NgayRa,
            NgayDoiChieu = homNay,
            DangChoNgayVao = tv.NgayVao > homNay,
            DaRoiLopCu = tv.NgayRa.HasValue && tv.NgayRa.Value <= homNay,
            DangBatGioGia = _testClock.IsLegacyTestMode
        };

        var kyNangs = await _db.KyNangs.AsNoTracking()
            .Where(k => k.ChuongTrinhId == lop.TrinhDo.ChuongTrinhId)
            .OrderBy(k => k.ThuTu).ThenBy(k => k.Id)
            .Select(k => new { k.Id, k.TenKyNang }).ToListAsync();
        var rows = new Dictionary<long, P4TienDoKyNangHocVienVm>();
        foreach (var kn in kyNangs)
        {
            var row = new P4TienDoKyNangHocVienVm
            {
                KyNangId = kn.Id,
                TenKyNang = kn.TenKyNang
            };
            rows.Add(kn.Id, row);
            vm.KyNangs.Add(row);
        }

        // B/I lessons are grouped by BOTH level and skill; never use another
        // level's lesson as evidence of attendance for this level.
        var baiHocs = lop.TrinhDo.LaTrinhDoCuoi
            ? new List<BaiHoc>()
            : await _db.BaiHocs.AsNoTracking()
                .Where(b => b.TrinhDoId == lop.TrinhDoId)
                .OrderBy(b => b.SoThuTu).ThenBy(b => b.Id).ToListAsync();
        var baiTheoId = baiHocs.ToDictionary(b => b.Id);
        var baiDaCoMat = new HashSet<long>();
        // Historic intervals are [ngay_vao, ngay_ra), matching P1/P5/UC4.
        var lichSuThanhVien = await _db.ThanhVienLops.AsNoTracking()
            .Where(m => m.HocVienId == hocVienId)
            .Select(m => new { m.LopHocId, m.NgayVao, m.NgayRa, m.LopHoc.TrinhDoId })
            .ToListAsync();
        var hopDongLichSu = await _db.HopDongs.AsNoTracking()
            .Where(h => h.HocVienId == hocVienId &&
                h.ChuongTrinhId == lop.TrinhDo.ChuongTrinhId)
            .Select(h => new { h.HinhThucLoaiLopId, h.NgayBatDau, h.NgayKetThuc })
            .ToListAsync();

        // One query across all historical same-level classes, PLUS cross-level
        // 1-1 extra sessions for exact old-level lessons under BR16(a) R58.
        var luots = await _db.LuotThamDus.AsNoTracking()
            .Where(x => x.HocVienId == hocVienId && x.CoMat == true &&
                x.BuoiHoc.TrangThai == TrangThaiBuoiHoc.Locked &&
                (x.BuoiHoc.CaGoc.LopHoc.TrinhDoId == lop.TrinhDoId ||
                 (x.BuoiHoc.LoaiBuoi == LoaiBuoiHoc.Extra &&
                  x.BuoiHoc.CaGoc.LopHoc.HinhThucLoaiLop.Loai == LoaiLop.OneOnOne &&
                  x.BuoiHoc.BaiHoc != null && x.BuoiHoc.BaiHoc.TrinhDoId == lop.TrinhDoId)))
            .Select(x => new
            {
                x.BuoiHocId, x.Loai, x.BaiHocMucTieuId,
                x.BuoiHoc.BaiHocId,
                x.BuoiHoc.Ngay, x.BuoiHoc.GioBatDau, x.BuoiHoc.LoaiBuoi,
                LopBuoiId = x.BuoiHoc.CaGoc.LopHocId,
                TrinhDoLopBuoiId = x.BuoiHoc.CaGoc.LopHoc.TrinhDoId,
                HinhThucLoaiLopId = x.BuoiHoc.CaGoc.LopHoc.HinhThucLoaiLopId,
                LoaiLop = x.BuoiHoc.CaGoc.LopHoc.HinhThucLoaiLop.Loai,
                KyNangId = x.BuoiHoc.CaGoc.KyNangId
            }).ToListAsync();

        // BR16(a) historical makeup eligibility is DERIVED from lesson level,
        // past main-class intervals and locked source teaching. Audit JSON is
        // never an authorization source; credit survives a later P5 transfer.
        
        foreach (var l in luots)
        {
            if (!rows.TryGetValue(l.KyNangId, out var row))
            {
                vm.SoLuotKhongThuocKyNangLop++;
                continue;
            }
            if (l.Ngay.ToDateTime(l.GioBatDau) > lucNay)
            {
                row.SoLuotChotTuongLai++;
                continue;
            }
            // Verify the historical membership / contract at the session DATE,
            // not the student's current class/contract. This protects real
            // progress without erasing valid history after a P3/P5 change.
            bool lopChinhLucDo = lichSuThanhVien.Any(m =>
                m.LopHocId == l.LopBuoiId && m.NgayVao <= l.Ngay &&
                (!m.NgayRa.HasValue || m.NgayRa.Value > l.Ngay));
            var lopChinhKhacLucDo = lichSuThanhVien.Where(m =>
                m.LopHocId != l.LopBuoiId && m.NgayVao <= l.Ngay &&
                (!m.NgayRa.HasValue || m.NgayRa.Value > l.Ngay)).ToList();
            bool hopDongLucDo = hopDongLichSu.Any(h =>
                h.HinhThucLoaiLopId == l.HinhThucLoaiLopId &&
                h.NgayBatDau <= l.Ngay &&
                (!h.NgayKetThuc.HasValue || h.NgayKetThuc.Value >= l.Ngay));
            // R58: 1-1 Extra lesson at old level inside whichever next-level
            // class was the student's main class on the makeup date.
            bool laBuBuSungXuyenTrinhDo = !vm.LaAdvanced &&
                l.TrinhDoLopBuoiId != lop.TrinhDoId &&
                l.LoaiLop == LoaiLop.OneOnOne && l.LoaiBuoi == LoaiBuoiHoc.Extra &&
                l.BaiHocId.HasValue && lopChinhLucDo &&
                await _quyenBu.TimLopCuDaDayAsync(hocVienId, l.BaiHocId.Value,
                    l.LopBuoiId, l.LopBuoiId, l.KyNangId, l.Ngay,
                    l.GioBatDau, buMotMot: true, lichSu: true) != null;
            bool buNhomCungTrinhDo = lopChinhKhacLucDo.Count == 1 &&
                lopChinhKhacLucDo[0].TrinhDoId == lop.TrinhDoId;
            bool buNhomXuyenTrinhDo = !vm.LaAdvanced &&
                l.Loai == LoaiLuotThamDu.Makeup && l.LoaiLop == LoaiLop.Group &&
                l.TrinhDoLopBuoiId == lop.TrinhDoId && l.BaiHocId.HasValue &&
                lopChinhKhacLucDo.Count == 1 && !buNhomCungTrinhDo &&
                await _quyenBu.TimLopCuDaDayAsync(hocVienId, l.BaiHocId.Value,
                    lopChinhKhacLucDo[0].LopHocId, l.LopBuoiId, l.KyNangId,
                    l.Ngay, l.GioBatDau, buMotMot: false, lichSu: true) != null;
            bool hopLeMain = l.Loai == LoaiLuotThamDu.Main && lopChinhLucDo &&
                (l.TrinhDoLopBuoiId == lop.TrinhDoId || laBuBuSungXuyenTrinhDo);
            bool hopLeMakeupNhom = l.Loai == LoaiLuotThamDu.Makeup &&
                l.LoaiLop == LoaiLop.Group && !lopChinhLucDo &&
                (buNhomCungTrinhDo || buNhomXuyenTrinhDo);
            bool hopLeMakeupMotMot = l.Loai == LoaiLuotThamDu.Makeup &&
                l.LoaiLop == LoaiLop.OneOnOne &&
                l.LoaiBuoi == LoaiBuoiHoc.Extra && lopChinhLucDo &&
                (l.TrinhDoLopBuoiId == lop.TrinhDoId || laBuBuSungXuyenTrinhDo);
            if (!hopDongLucDo || !(hopLeMain || hopLeMakeupNhom || hopLeMakeupMotMot))
            {
                row.SoLuotKhongDuDieuKien++;
                continue;
            }
            // Ignore mismatched makeup targets and invalid lesson catalog.
            // These are highlighted for review instead of silently counted.
            long? baiId = l.Loai == LoaiLuotThamDu.Makeup
                ? l.BaiHocMucTieuId : l.BaiHocId;
            if (!vm.LaAdvanced &&
                (!baiId.HasValue || !baiTheoId.TryGetValue(baiId.Value, out var bai) ||
                    bai.KyNangId != l.KyNangId ||
                    (l.Loai == LoaiLuotThamDu.Main && l.BaiHocMucTieuId.HasValue) ||
                    (l.Loai == LoaiLuotThamDu.Makeup && l.BaiHocId != baiId)))
            {
                row.SoLuotKhongDuDieuKien++;
                continue;
            }
            if (vm.LaAdvanced &&
                (l.BaiHocMucTieuId.HasValue || l.BaiHocId.HasValue))
            {
                row.SoLuotKhongDuDieuKien++;
                continue;
            }
            row.SoLuotCoMatHopLe++;
            if (l.Loai == LoaiLuotThamDu.Main && !laBuBuSungXuyenTrinhDo)
                row.SoLuotChinh++;
            else row.SoLuotHocBu++;
            if (baiId.HasValue && !vm.LaAdvanced) baiDaCoMat.Add(baiId.Value);
        }

        // Only lessons the ORIGINAL class actually taught can be presented as
        // immediately actionable makeup candidates. Later lessons are labelled
        // 'not yet attended', not assumed to be missed / schedulable today.
        var daDayTrongLopCu = await _db.BuoiHocs.AsNoTracking()
            .Where(b => b.CaGoc.LopHocId == lopHocId &&
                b.TrangThai == TrangThaiBuoiHoc.Locked && b.BaiHocId.HasValue)
            .Select(b => new { b.BaiHocId, b.Ngay, b.GioBatDau })
            .ToListAsync();
        var baiLopCuDaDay = daDayTrongLopCu
            .Where(b => b.Ngay.ToDateTime(b.GioBatDau) <= lucNay && b.BaiHocId.HasValue)
            .Select(b => b.BaiHocId!.Value).ToHashSet();

        if (!vm.LaAdvanced)
        {
            foreach (var bai in baiHocs)
            {
                if (!rows.TryGetValue(bai.KyNangId, out var row)) continue;
                row.SoBaiTrongDanhMuc++;
                if (baiDaCoMat.Contains(bai.Id))
                {
                    row.SoBaiDaCoMat++;
                    continue;
                }
                row.BaiChuaCoMat.Add(new P4BaiChuaHocVm
                {
                    BaiHocId = bai.Id,
                    SoThuTu = bai.SoThuTu,
                    TenBai = bai.TenBai,
                    LopCuDaDayBaiNay = baiLopCuDaDay.Contains(bai.Id)
                });
            }
        }
        return vm;
    }
}
