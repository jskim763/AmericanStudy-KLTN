using System;
using System.Linq;
using System.Threading.Tasks;
using AmericanStudy.Web.Data;
using AmericanStudy.Web.Models.Entities;
using AmericanStudy.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace AmericanStudy.Web.Services;

// FR53: read-only timetable. The actual teacher/assistant resolver and
// attendance permissions always come from the already reviewed UC4 service.
public sealed class G2LichDayService
{
    private readonly AmericanStudyDbContext _db;
    private readonly Uc4BuoiHocService _uc4;
    private readonly Uc9PhongHocService _uc9;
    private readonly TrainingTestClock _clock;

    public G2LichDayService(AmericanStudyDbContext db, Uc4BuoiHocService uc4,
        Uc9PhongHocService uc9, TrainingTestClock clock)
    {
        _db = db;
        _uc4 = uc4;
        _uc9 = uc9;
        _clock = clock;
    }

    public static DateOnly ThuHaiCuaTuan(DateOnly ngay)
    {
        var offset = ((int)ngay.DayOfWeek + 6) % 7;
        return ngay.AddDays(-offset);
    }

    public async Task<G2LichDayVm> LayTuanAsync(DateOnly ngayTrongTuan,
        bool laStaff, long? giangVienDangNhapId, long? gvFilterId, long? lopFilterId)
    {
        var dauTuan = ThuHaiCuaTuan(ngayTrongTuan);
        var cuoiTuan = dauTuan.AddDays(6);
        var vm = new G2LichDayVm
        {
            DauTuan = dauTuan,
            HomNay = _clock.BusinessTodayVn,
            LaStaff = laStaff,
            GiangVienLocId = laStaff ? gvFilterId : null,
            LopLocId = laStaff ? lopFilterId : null
        };

        if (laStaff)
        {
            vm.GiangViens = await _db.GiangViens.AsNoTracking()
                .OrderBy(g => g.HoTen).ThenBy(g => g.Id)
                .Select(g => new G2LichDayBoLocVm { Id = g.Id,
                    Ten = g.HoTen + (g.Loai == "assistant" ? " (TA)" : " (GV)") })
                .ToListAsync();
            vm.LopHocs = await _db.LopHocs.AsNoTracking()
                .OrderBy(l => l.MaLop)
                .Select(l => new G2LichDayBoLocVm { Id = l.Id, Ten = l.MaLop })
                .ToListAsync();
        }
        else if (!giangVienDangNhapId.HasValue)
        {
            // No teaching profile linked to the real logged-in account.
            return vm;
        }

        var query = _db.BuoiHocs.AsNoTracking()
            .Include(b => b.CaGoc).ThenInclude(c => c.LopHoc).ThenInclude(l => l.HinhThucLoaiLop)
            .Include(b => b.CaGoc).ThenInclude(c => c.KyNang)
            .Include(b => b.BaiHoc)
            .Include(b => b.PhongHoc)
            .Where(b => b.Ngay >= dauTuan && b.Ngay <= cuoiTuan &&
                b.TrangThai != TrangThaiBuoiHoc.Cancelled);
        if (laStaff && lopFilterId.HasValue)
            query = query.Where(b => b.CaGoc.LopHocId == lopFilterId.Value);

        // Narrow by relevant actual/regular assignments BEFORE Take(501),
        // matching UC4's already reviewed list filtering. UC4 still validates
        // who is actually teaching each session after this candidate search.
        long? personFilterId = laStaff ? gvFilterId : giangVienDangNhapId;
        if (personFilterId.HasValue)
        {
            var personId = personFilterId.Value;
            query = query.Where(b =>
                b.GvDayThayId == personId || b.TaDayThayId == personId ||
                _db.PhanCongGiangDays.Any(p =>
                    p.GiangVienId == personId &&
                    p.LopHocId == b.CaGoc.LopHocId &&
                    p.KyNangId == b.CaGoc.KyNangId &&
                    p.NgayBatDau <= b.Ngay &&
                    (!p.NgayKetThuc.HasValue || p.NgayKetThuc.Value >= b.Ngay) &&
                    ((p.VaiTro == "teacher" && b.GvDayThayId == null) ||
                     (p.VaiTro == "assistant" && b.TaDayThayId == null))));
        }

        // Limit only after narrowing by week, class and/or teacher/assistant.
        // of presenting an incomplete schedule as a complete weekly view.
        var buois = await query.OrderBy(b => b.Ngay).ThenBy(b => b.GioBatDau)
            .ThenBy(b => b.Id).Take(501).ToListAsync();
        if (buois.Count > 500)
        {
            vm.BiGioiHan = true;
            return vm;
        }

        var resolved = new System.Collections.Generic.List<(
            BuoiHoc Buoi, (long? GvId, string TenGv, long? TaId, string TenTa) Actual,
            Uc4QuyenBuoiVm Quyen)>();
        foreach (var b in buois)
        {
            var actual = await _uc4.LayNguoiDayThucTeBaoCaoAsync(b.Id);
            if (laStaff && gvFilterId.HasValue &&
                actual.GvId != gvFilterId && actual.TaId != gvFilterId)
                continue;
            if (!laStaff && actual.GvId != giangVienDangNhapId &&
                actual.TaId != giangVienDangNhapId) continue;
            var quyen = await _uc4.LayQuyenBuoiAsync(b.Id, laStaff,
                laStaff ? null : giangVienDangNhapId);
            if (quyen?.DuocXem != true) continue;
            resolved.Add((b, actual, quyen));
        }

        var ids = resolved.Select(x => x.Buoi.Id).ToArray();
        var siSo = await _uc9.LaySiSoBuoiBaoCaoAsync(ids);
        var gvIds = resolved.Where(x => x.Actual.GvId.HasValue)
            .Select(x => x.Actual.GvId!.Value).Distinct().ToArray();
        var links = await _db.GiangViens.AsNoTracking()
            .Where(g => gvIds.Contains(g.Id))
            .Select(g => new { g.Id, g.LinkOnline })
            .ToDictionaryAsync(g => g.Id, g => g.LinkOnline);

        foreach (var x in resolved)
        {
            var b = x.Buoi;
            bool hocOnline = b.HocOnlineThay ||
                b.CaGoc.LopHoc.HinhThucLoaiLop.HinhThuc == HinhThucHoc.Online;
            string? link = null;
            if (hocOnline && x.Actual.GvId.HasValue &&
                links.TryGetValue(x.Actual.GvId.Value, out var candidate) &&
                Uri.TryCreate(candidate, UriKind.Absolute, out var uri) &&
                (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp))
                link = candidate;
            vm.BuoiHocs.Add(new G2LichDayBuoiVm
            {
                BuoiId = b.Id,
                Ngay = b.Ngay,
                GioBatDau = b.GioBatDau,
                GioKetThuc = b.GioKetThuc,
                MaLop = b.CaGoc.LopHoc.MaLop,
                KyNang = b.CaGoc.KyNang.TenKyNang,
                BaiHoc = b.BaiHoc?.TenBai,
                TrangThai = b.TrangThai,
                TenGv = x.Actual.TenGv,
                TenTa = x.Actual.TenTa,
                CoDayThay = b.GvDayThayId.HasValue || b.TaDayThayId.HasValue,
                HocOnline = hocOnline,
                LinkOnline = link,
                MaPhong = !hocOnline ? b.PhongHoc?.MaPhong : null,
                SiSo = siSo.GetValueOrDefault(b.Id),
                Quyen = x.Quyen
            });
        }
        return vm;
    }
}
