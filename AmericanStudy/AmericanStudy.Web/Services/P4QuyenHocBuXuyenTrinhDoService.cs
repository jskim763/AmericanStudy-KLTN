using System;
using System.Linq;
using AmericanStudy.Web.Data;
using AmericanStudy.Web.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace AmericanStudy.Web.Services;

// BR16(a)/R58. Quyen hoc bu bai CU duoc suy ra tu bai hoc, trinh do,
// lich su thanh vien lop va buoi da chot; nhat_ky_thao_tac CHI de truy vet.
// Khong luu lop truoc/lop sau va khong phu thuoc lop moi ban dau sau P5.
public sealed class P4QuyenHocBuXuyenTrinhDoService
{
    private readonly AmericanStudyDbContext _db;
    private readonly TimeProvider _businessClock;

    public P4QuyenHocBuXuyenTrinhDoService(AmericanStudyDbContext db, TimeProvider businessClock)
    {
        _db = db;
        _businessClock = businessClock;
    }

    private DateTime LucNay() => _businessClock.GetUtcNow().ToOffset(TimeSpan.FromHours(7)).DateTime;

    private static bool TrongKhoang(DateOnly vao, DateOnly? ra, DateOnly ngay) =>
        vao <= ngay && (!ra.HasValue || ngay < ra.Value);

    // Return a historically attended OLD-level source class which taught the
    // lesson, or null. "lichSu" is ONLY for retrospectively crediting a locked
    // session; the live UC4 booking must match the student's CURRENT level.
    public async Task<long?> TimLopCuDaDayAsync(long hocVienId, long baiHocId,
        long lopChinhId, long lopBuId, long kyNangId, DateOnly ngayBu,
        TimeOnly gioBu, bool buMotMot, bool lichSu = false)
    {
        var bai = await _db.BaiHocs.AsNoTracking()
            .Where(b => b.Id == baiHocId && b.DeletedAt == null && b.KyNangId == kyNangId)
            .Select(b => new { b.TrinhDoId, b.TrinhDo.ChuongTrinhId }).SingleOrDefaultAsync();
        if (bai == null) return null;

        // At the makeup date there must be exactly one main membership,
        // including a subsequent P5 transfer to another next-level class.
        var mains = await _db.ThanhVienLops.AsNoTracking()
            .Where(m => m.HocVienId == hocVienId && m.NgayVao <= ngayBu &&
                (!m.NgayRa.HasValue || m.NgayRa.Value > ngayBu))
            .Select(m => new
            {
                m.LopHocId, m.LopHoc.TrinhDoId, m.LopHoc.TrinhDo.ChuongTrinhId,
                m.LopHoc.HinhThucLoaiLopId, m.LopHoc.HinhThucLoaiLop.HinhThuc,
                m.LopHoc.HinhThucLoaiLop.Loai, m.LopHoc.TrangThai,
                m.LopHoc.DeletedAt
            }).ToListAsync();
        if (mains.Count != 1 || mains[0].LopHocId != lopChinhId ||
            mains[0].ChuongTrinhId != bai.ChuongTrinhId) return null;
        var main = mains[0];
        if (!lichSu && (main.TrangThai != TrangThaiLopHoc.Active ||
            main.DeletedAt.HasValue ||
            !await _db.HocViens.AsNoTracking().AnyAsync(h =>
                h.Id == hocVienId && h.DeletedAt == null &&
                h.TrangThai == TrangThaiHocVien.Studying &&
                h.TrinhDoId == main.TrinhDoId))) return null;

        // Immediately preceding level in SAME programme, not simply any
        // smaller ThuTu and never the current or a two-level-old lesson.
        var current = await _db.TrinhDos.AsNoTracking()
            .Where(t => t.Id == main.TrinhDoId && t.ChuongTrinhId == bai.ChuongTrinhId)
            .Select(t => new { t.ThuTu }).SingleOrDefaultAsync();
        if (current == null) return null;
        var preceding = await _db.TrinhDos.AsNoTracking()
            .Where(t => t.ChuongTrinhId == bai.ChuongTrinhId && t.ThuTu < current.ThuTu)
            .OrderByDescending(t => t.ThuTu).Select(t => (long?)t.Id).FirstOrDefaultAsync();
        if (!preceding.HasValue || bai.TrinhDoId != preceding.Value) return null;

        var host = await _db.LopHocs.AsNoTracking().Where(l => l.Id == lopBuId)
            .Select(l => new { l.TrinhDoId, l.TrinhDo.ChuongTrinhId,
                l.HinhThucLoaiLop.HinhThuc, l.HinhThucLoaiLop.Loai })
            .SingleOrDefaultAsync();
        if (host == null || host.ChuongTrinhId != bai.ChuongTrinhId) return null;
        if (buMotMot)
        {
            // R58: extra session in the student's CURRENT one-on-one class.
            if (host.Loai != LoaiLop.OneOnOne || main.Loai != LoaiLop.OneOnOne ||
                lopBuId != lopChinhId || host.TrinhDoId != main.TrinhDoId)
                return null;
        }
        else
        {
            // Group: another class at the PREVIOUS level, same form as main.
            if (host.Loai != LoaiLop.Group || main.Loai != LoaiLop.Group ||
                lopBuId == lopChinhId || host.TrinhDoId != bai.TrinhDoId ||
                host.HinhThuc != main.HinhThuc) return null;
        }
        if (!await _db.HopDongs.AsNoTracking().AnyAsync(h =>
            h.HocVienId == hocVienId && h.DeletedAt == null &&
            h.ChuongTrinhId == bai.ChuongTrinhId &&
            h.HinhThucLoaiLopId == main.HinhThucLoaiLopId &&
            h.NgayBatDau <= ngayBu &&
            (!h.NgayKetThuc.HasValue || h.NgayKetThuc.Value >= ngayBu))) return null;

        // The OLD lesson must have ACTUALLY been taught and locked in some
        // old-level class WHILE this student belonged to that source class.
        // A class may be closed now; preserve its historical evidence.
        var nguon = await _db.BuoiHocs.AsNoTracking()
            .Where(b => b.BaiHocId == baiHocId && b.LoaiBuoi == LoaiBuoiHoc.Regular &&
                b.TrangThai == TrangThaiBuoiHoc.Locked &&
                b.CaGoc.KyNangId == kyNangId &&
                b.CaGoc.LopHoc.TrinhDoId == bai.TrinhDoId &&
                _db.ThanhVienLops.Any(m => m.HocVienId == hocVienId &&
                    m.LopHocId == b.CaGoc.LopHocId && m.NgayVao <= b.Ngay &&
                    (!m.NgayRa.HasValue || m.NgayRa.Value > b.Ngay)))
            .Select(b => new { LopCuId = b.CaGoc.LopHocId, b.Ngay, b.GioBatDau })
            .ToListAsync();
        var gioBuDate = ngayBu.ToDateTime(gioBu);
        var lucNay = LucNay();
        var lopNguon = nguon.FirstOrDefault(s =>
            s.Ngay.ToDateTime(s.GioBatDau) <= lucNay &&
            s.Ngay.ToDateTime(s.GioBatDau) < gioBuDate);
        if (lopNguon == null) return null;

        // A past valid presence for this lesson, including a previous makeup,
        // makes another makeup ineligible. The retrospective query uses the
        // time of the historic session, not "today", so its own attendance
        // (and later P5 movements / later makeups) cannot revoke old credit.
        if (await DaCoMatHopLeTruocAsync(hocVienId, baiHocId, kyNangId,
            bai.ChuongTrinhId, bai.TrinhDoId, main.TrinhDoId, gioBuDate))
            return null;
        return lopNguon.LopCuId;
    }

    private async Task<bool> DaCoMatHopLeTruocAsync(long hocVienId, long baiHocId,
        long kyNangId, long chuongTrinhId, long trinhDoCuId,
        long trinhDoMoiId, DateTime truoc)
    {
        var luots = await _db.LuotThamDus.AsNoTracking()
            .Where(l => l.HocVienId == hocVienId && l.DeletedAt == null &&
                l.CoMat == true && l.BuoiHoc.TrangThai == TrangThaiBuoiHoc.Locked &&
                l.BuoiHoc.CaGoc.KyNangId == kyNangId &&
                ((l.Loai == LoaiLuotThamDu.Main &&
                    l.BuoiHoc.BaiHocId == baiHocId && !l.BaiHocMucTieuId.HasValue) ||
                 (l.Loai == LoaiLuotThamDu.Makeup &&
                    l.BaiHocMucTieuId == baiHocId && l.BuoiHoc.BaiHocId == baiHocId)))
            .Select(l => new
            {
                l.Loai, l.BuoiHoc.Ngay, l.BuoiHoc.GioBatDau,
                LopBuId = l.BuoiHoc.CaGoc.LopHocId,
                TrinhDoBuId = l.BuoiHoc.CaGoc.LopHoc.TrinhDoId,
                ChuongTrinhBuId = l.BuoiHoc.CaGoc.LopHoc.TrinhDo.ChuongTrinhId,
                HinhThucLoaiLopId = l.BuoiHoc.CaGoc.LopHoc.HinhThucLoaiLopId,
                HinhThuc = l.BuoiHoc.CaGoc.LopHoc.HinhThucLoaiLop.HinhThuc,
                LoaiLopBu = l.BuoiHoc.CaGoc.LopHoc.HinhThucLoaiLop.Loai,
                LoaiBuoi = l.BuoiHoc.LoaiBuoi
            }).ToListAsync();
        var prior = luots.Where(l => l.Ngay.ToDateTime(l.GioBatDau) < truoc &&
            l.Ngay.ToDateTime(l.GioBatDau) <= LucNay()).ToList();
        if (prior.Count == 0) return false;
        var members = await _db.ThanhVienLops.AsNoTracking()
            .Where(m => m.HocVienId == hocVienId)
            .Select(m => new { m.LopHocId, m.NgayVao, m.NgayRa,
                TrinhDoId = m.LopHoc.TrinhDoId,
                ChuongTrinhId = m.LopHoc.TrinhDo.ChuongTrinhId,
                HinhThuc = m.LopHoc.HinhThucLoaiLop.HinhThuc,
                LoaiLop = m.LopHoc.HinhThucLoaiLop.Loai }).ToListAsync();
        var contracts = await _db.HopDongs.AsNoTracking()
            .Where(h => h.HocVienId == hocVienId && h.DeletedAt == null &&
                h.ChuongTrinhId == chuongTrinhId)
            .Select(h => new { h.HinhThucLoaiLopId, h.NgayBatDau, h.NgayKetThuc })
            .ToListAsync();
        foreach (var l in prior)
        {
            var mainOfSession = members.Where(m => TrongKhoang(m.NgayVao, m.NgayRa, l.Ngay)).ToList();
            if (mainOfSession.Count != 1 || !contracts.Any(h =>
                h.HinhThucLoaiLopId == l.HinhThucLoaiLopId && h.NgayBatDau <= l.Ngay &&
                (!h.NgayKetThuc.HasValue || h.NgayKetThuc.Value >= l.Ngay))) continue;
            var main = mainOfSession[0];
            if (main.ChuongTrinhId != chuongTrinhId ||
                l.ChuongTrinhBuId != chuongTrinhId) continue;
            if (l.Loai == LoaiLuotThamDu.Main && main.LopHocId == l.LopBuId)
            {
                // Main lesson at the old level or a valid historical 1-1
                // extra in a class immediately above the old lesson level.
                if (l.TrinhDoBuId == trinhDoCuId ||
                    (l.TrinhDoBuId == trinhDoMoiId &&
                     l.LoaiLopBu == LoaiLop.OneOnOne &&
                     l.LoaiBuoi == LoaiBuoiHoc.Extra)) return true;
            }
            if (l.Loai != LoaiLuotThamDu.Makeup) continue;
            if (l.LoaiLopBu == LoaiLop.Group &&
                main.LopHocId != l.LopBuId && main.LoaiLop == LoaiLop.Group &&
                main.HinhThuc == l.HinhThuc && l.TrinhDoBuId == trinhDoCuId &&
                (main.TrinhDoId == trinhDoCuId || main.TrinhDoId == trinhDoMoiId))
                return true;
            if (l.LoaiLopBu == LoaiLop.OneOnOne &&
                l.LoaiBuoi == LoaiBuoiHoc.Extra && main.LopHocId == l.LopBuId &&
                main.TrinhDoId == trinhDoMoiId && l.TrinhDoBuId == trinhDoMoiId)
                return true;
        }
        return false;
    }
}
