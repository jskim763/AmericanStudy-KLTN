using System;
using System.Collections.Generic;
using System.Data;
using System.Text.Json;
using System.Linq;
using System.Threading.Tasks;
using AmericanStudy.Web.Models.Entities;
using AmericanStudy.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace AmericanStudy.Web.Services;

// UC4 dot 2: FR23, FR24, FR43, FR52, FR54.
// FR55 (doi gio) CHUA DUOC CHOT trong TL v2.4 hc3: khong mo form doi gio.
// Toan bo lenh ghi duoc goi TU Controller da xac thuc vai tro va ho so lien ket;
// Service van tu truy van lai cac dieu kien nghiep vu trong transaction.
public sealed partial class Uc4BuoiHocService
{
    private async Task KhoaLichUC4Async()
    {
        // Khoa ung dung tren toan lich: hai giao dich tao / doi nguoi / huy / hoc bu
        // khong the tu vuot kiem tra trung gio, si so trong nhom thao tac UC4 dot 2.
        const string resource = "AmericanStudy_UC4_DieuHanh_Lich";
        await _db.Database.ExecuteSqlInterpolatedAsync($@"
DECLARE @result int;
EXEC @result = sys.sp_getapplock
    @Resource = {resource}, @LockMode = N'Exclusive',
    @LockOwner = N'Transaction', @LockTimeout = 10000;
IF @result < 0 THROW 51090, N'Khong lay duoc khoa lich UC4.', 1;");
    }

    private static int ThuTrongTuan(DateOnly d) => d.DayOfWeek == DayOfWeek.Sunday
        ? 8 : (int)d.DayOfWeek + 1;

    private static DateOnly CaTiepTheo(DateOnly sauNgay, byte thu)
    {
        int ngayThem = (thu - ThuTrongTuan(sauNgay) + 7) % 7;
        if (ngayThem == 0) ngayThem = 7;
        return sauNgay.AddDays(ngayThem);
    }

    private static bool GioGiaoNhau(TimeOnly a1, TimeOnly a2, TimeOnly b1, TimeOnly b2) =>
        a1 < b2 && b1 < a2;

    // Phai kiem tra nguoi day THUC TE (co day thay, ky nang va ngay ngung day),
    // khong chi so id tren phan cong danh nghia. Khong tinh buoi da huy.
    private async Task<string?> KiemTraTrungLichAsync(BuoiHoc buoi, long? boQuaId = null)
    {
        var tenNguoi = await LayNguoiDayThucTeAsync(buoi);
        var trung = await BuoiCoQuanHe().AsNoTracking()
            .Where(x => x.TrangThai != TrangThaiBuoiHoc.Cancelled &&
                        x.Ngay == buoi.Ngay &&
                        (!boQuaId.HasValue || x.Id != boQuaId.Value) &&
                        x.GioBatDau < buoi.GioKetThuc && x.GioKetThuc > buoi.GioBatDau)
            .ToListAsync();
        foreach (var x in trung)
        {
            if (!GioGiaoNhau(x.GioBatDau, x.GioKetThuc, buoi.GioBatDau, buoi.GioKetThuc))
                continue;
            if (x.CaGoc.LopHocId == buoi.CaGoc.LopHocId)
                return $"Lớp đã có buổi #{x.Id} trùng giờ, không được học hai kỹ năng cùng lúc.";
            var nguoiKhac = await LayNguoiDayThucTeAsync(x);
            foreach (var id in new[] { tenNguoi.GvId, tenNguoi.TaId })
            {
                if (id.HasValue && (id == nguoiKhac.GvId || id == nguoiKhac.TaId))
                    return $"Giảng viên/Trợ giảng thực tế trùng với buổi #{x.Id} của lớp {x.CaGoc.LopHoc.MaLop}.";
            }
        }
        return null;
    }

    private async Task<string?> CanhBaoNgoaiLichRanhAsync(BuoiHoc b)
    {
        var thucTe = await LayNguoiDayThucTeAsync(b);
        var canhBao = new List<string>();
        byte thu = (byte)ThuTrongTuan(b.Ngay);
        foreach (var (id, vaiTro) in new[] { (thucTe.GvId, "GV"), (thucTe.TaId, "TA") })
        {
            if (!id.HasValue) continue;
            var ranh = await _db.LichRanhGiangViens.AsNoTracking().AnyAsync(l =>
                l.GiangVienId == id.Value && l.Thu == thu &&
                l.GioBatDau <= b.GioBatDau && l.GioKetThuc >= b.GioKetThuc);
            if (!ranh) canhBao.Add($"{vaiTro} #{id.Value} ngoài lịch rảnh đã đăng ký");
        }
        return canhBao.Count == 0 ? null : string.Join("; ", canhBao);
    }

    private async Task<bool> GiaoVienPhuTrachBuoiAsync(BuoiHoc buoi, long gvId)
    {
        var nguoi = await LayNguoiDayThucTeAsync(buoi);
        return nguoi.GvId == gvId || nguoi.TaId == gvId;
    }

    private async Task<bool> LaHocVienChinh(BuoiHoc b, long hocVienId)
    {
        return await _db.ThanhVienLops.AsNoTracking().AnyAsync(m =>
            m.HocVienId == hocVienId && m.LopHocId == b.CaGoc.LopHocId &&
            m.NgayVao <= b.Ngay && (!m.NgayRa.HasValue || m.NgayRa.Value > b.Ngay));
    }

    // R58: no audit-derived permission. A previous-level lesson is eligible
    // only if it was actually taught while this student belonged to an old-
    // level class, is still unlearned, and the student has a new-level main
    // membership at the makeup date. Survives a subsequent P5 transfer.
    private async Task<long?> LopCuCoQuyenHocBuAsync(
        BuoiHoc b, long hocVienId, long lopChinhMoiId, bool buMotMot = false)
    {
        if (!b.BaiHocId.HasValue) return null;
        return await new P4QuyenHocBuXuyenTrinhDoService(_db, _businessClock).TimLopCuDaDayAsync(
            hocVienId, b.BaiHocId.Value, lopChinhMoiId,
            b.CaGoc.LopHocId, b.CaGoc.KyNangId, b.Ngay,
            b.GioBatDau, buMotMot);
    }

    private async Task<bool> LaLopKhacDungTrinhDoAsync(BuoiHoc b, long hvId)
    {
        var mains = await _db.ThanhVienLops.AsNoTracking()
            .Where(m => m.HocVienId == hvId && m.LopHocId != b.CaGoc.LopHocId &&
                m.NgayVao <= b.Ngay && (!m.NgayRa.HasValue || m.NgayRa.Value > b.Ngay) &&
                m.LopHoc.DeletedAt == null && m.LopHoc.TrangThai == TrangThaiLopHoc.Active)
            .Select(m => new { m.LopHocId, m.LopHoc.TrinhDoId }).ToListAsync();
        if (mains.Count != 1) return false;
        if (mains[0].TrinhDoId == b.CaGoc.LopHoc.TrinhDoId) return true;
        return await LopCuCoQuyenHocBuAsync(b, hvId, mains[0].LopHocId) != null;
    }

    private async Task<bool> CoHopDongDungChoHocBu(BuoiHoc b, long hvId)
    {
        var ds = await _db.HopDongs.AsNoTracking()
            .Include(h => h.HinhThucLoaiLop)
            .Where(h => h.HocVienId == hvId &&
                h.NgayBatDau <= b.Ngay && (!h.NgayKetThuc.HasValue || h.NgayKetThuc.Value >= b.Ngay))
            .ToListAsync();
        return ds.Count == 1 &&
            ds[0].ChuongTrinhId == b.CaGoc.LopHoc.TrinhDo.ChuongTrinhId &&
            ds[0].HinhThucLoaiLop.Loai == LoaiLop.Group &&
            ds[0].HinhThucLoaiLop.HinhThuc == b.CaGoc.LopHoc.HinhThucLoaiLop.HinhThuc;
    }

    private async Task<bool> DaHocBaiNayAsync(long hocVienId, long baiHocId)
    {
        // Includes both main attendance and completed makeup; do not offer
        // the same lesson again merely because the past presence was a makeup.
        return await _db.LuotThamDus.AsNoTracking().AnyAsync(x =>
            x.HocVienId == hocVienId && x.CoMat == true &&
            x.BuoiHoc.TrangThai == TrangThaiBuoiHoc.Locked &&
            (x.BaiHocMucTieuId ?? x.BuoiHoc.BaiHocId) == baiHocId &&
            _db.HopDongs.Any(h => h.HocVienId == hocVienId &&
                h.ChuongTrinhId == x.BuoiHoc.CaGoc.LopHoc.TrinhDo.ChuongTrinhId &&
                h.NgayBatDau <= x.BuoiHoc.Ngay &&
                (!h.NgayKetThuc.HasValue || h.NgayKetThuc.Value >= x.BuoiHoc.Ngay)));
    }

    private async Task<bool> BaiBiBoLoTrenLopChinhAsync(BuoiHoc b, long hvId)
    {
        if (!b.BaiHocId.HasValue) return false;
        var mains = await _db.ThanhVienLops.AsNoTracking()
            .Where(m => m.HocVienId == hvId && m.LopHocId != b.CaGoc.LopHocId &&
                m.NgayVao <= b.Ngay && (!m.NgayRa.HasValue || m.NgayRa.Value > b.Ngay))
            .Select(m => new { m.LopHocId, m.LopHoc.TrinhDoId }).ToListAsync();
        if (mains.Count != 1) return false;
        if (mains[0].TrinhDoId != b.CaGoc.LopHoc.TrinhDoId)
        {
            // Cross-level: the shared business check has already proven a
            // locked source lesson with membership on the teaching day.
            // It also supports a different next-level main class after P5.
            return await LopCuCoQuyenHocBuAsync(b, hvId, mains[0].LopHocId) != null;
        }
        long oldClassId = mains[0].LopHocId;
        // Same-level makeup retains the original source-class guard.
        return await _db.BuoiHocs.AsNoTracking().AnyAsync(x =>
            x.CaGoc.LopHocId == oldClassId &&
            x.BaiHocId == b.BaiHocId.Value && x.LoaiBuoi == LoaiBuoiHoc.Regular &&
            x.TrangThai == TrangThaiBuoiHoc.Locked && x.Ngay < b.Ngay);
    }

    private async Task<bool> CoBuoiVangAdvancedAsync(BuoiHoc b, long hvId)
    {
        // Advanced khong co bai: moi buoi vang da chot cung trinh do/ky nang
        // chi duoc bu mot lan; cac luot makeup dang xep cung giu cho trong quota.
        var vang = await _db.LuotThamDus.AsNoTracking().CountAsync(x =>
            x.HocVienId == hvId && x.Loai == LoaiLuotThamDu.Main &&
            x.CoMat == false && x.BuoiHoc.TrangThai == TrangThaiBuoiHoc.Locked &&
            x.BuoiHoc.CaGoc.KyNangId == b.CaGoc.KyNangId &&
            x.BuoiHoc.CaGoc.LopHoc.TrinhDoId == b.CaGoc.LopHoc.TrinhDoId &&
            x.BuoiHoc.Ngay < b.Ngay);
        var daBu = await _db.LuotThamDus.AsNoTracking().CountAsync(x =>
            x.HocVienId == hvId && x.Loai == LoaiLuotThamDu.Makeup &&
            x.CoMat == true && x.BuoiHoc.TrangThai == TrangThaiBuoiHoc.Locked &&
            x.BuoiHoc.CaGoc.KyNangId == b.CaGoc.KyNangId &&
            x.BuoiHoc.CaGoc.LopHoc.TrinhDoId == b.CaGoc.LopHoc.TrinhDoId);
        var daXep = await _db.LuotThamDus.AsNoTracking().CountAsync(x =>
            x.HocVienId == hvId && x.Loai == LoaiLuotThamDu.Makeup &&
            x.BuoiHoc.TrangThai == TrangThaiBuoiHoc.Pending &&
            x.BuoiHoc.CaGoc.KyNangId == b.CaGoc.KyNangId &&
            x.BuoiHoc.CaGoc.LopHoc.TrinhDoId == b.CaGoc.LopHoc.TrinhDoId);
        return vang > daBu + daXep;
    }

    private async Task<bool> CoHocVienChinhHopDongMotMotAsync(BuoiHoc b)
    {
        var (ds, _) = await LayDanhSachHopLeAsync(b);
        return ds.Count(x => x.Loai == LoaiLuotThamDu.Main) == 1;
    }

    // Bao gom danh sach hoc vien hoc bu dang xep (hop le) vao si so buoi.
    private async Task<int> SiSoBuoiAsync(BuoiHoc b)
    {
        var (ds, _) = await LayDanhSachHopLeAsync(b);
        return ds.Select(d => d.HocVienId).Distinct().Count();
    }

    public async Task<Uc4DieuHanhVm?> DieuHanhAsync(long id, bool laStaff, long? gvId)
    {
        var b = await LayBuoiAsync(id);
        if (b == null) return null;
        if (!laStaff && (!gvId.HasValue || !await GiaoVienPhuTrachBuoiAsync(b, gvId.Value)))
            return null;
        var nguoiThucTe = await LayNguoiDayThucTeAsync(b);
        var quyen = TinhQuyenBuoi(b, nguoiThucTe, laStaff, gvId);
        var ngayMacDinh = b.Ngay > HomNayVN() ? b.Ngay : HomNayVN();
        var vm = new Uc4DieuHanhVm
        {
            BuoiHocId = b.Id, MaLop = b.CaGoc.LopHoc.MaLop,
            KyNang = b.CaGoc.KyNang.TenKyNang, TrangThai = b.TrangThai,
            LoaiBuoi = b.LoaiBuoi, Ngay = b.Ngay,
            GioBatDau = b.GioBatDau, GioKetThuc = b.GioKetThuc,
            NgayBuoiBoSung = ngayMacDinh.AddDays(7),
            DaBatDau = DaBatDau(b), DaKetThuc = DaKetThuc(b), CoBaiHoc = b.BaiHocId.HasValue, LaStaff = laStaff,
            CoQuyenDuThem = quyen.DuocGhiNhan,
            LaLopMotMot = b.CaGoc.LopHoc.HinhThucLoaiLop.Loai == LoaiLop.OneOnOne,
            CoTheThemBuoi = b.CaGoc.LopHoc.TrangThai == TrangThaiLopHoc.Active &&
                b.CaGoc.LopHoc.HinhThucLoaiLop.Loai == LoaiLop.OneOnOne,
            GvDayThayId = b.GvDayThayId, TaDayThayId = b.TaDayThayId
        };
        if (laStaff)
        {
            vm.GiaoVien = await _db.GiangViens.AsNoTracking()
                .Where(g => g.DeletedAt == null && g.Loai == LoaiGiangVien.Teacher &&
                            g.KyNangId == b.CaGoc.KyNangId &&
                            (!g.NgayNgungDay.HasValue || g.NgayNgungDay.Value > b.Ngay))
                .OrderBy(g => g.HoTen)
                .Select(g => new Uc4NguoiDayOption { Id = g.Id, Ten = g.HoTen })
                .ToListAsync();
            vm.TroGiang = await _db.GiangViens.AsNoTracking()
                .Where(g => g.DeletedAt == null && g.Loai == LoaiGiangVien.Assistant &&
                            (!g.NgayNgungDay.HasValue || g.NgayNgungDay.Value > b.Ngay))
                .OrderBy(g => g.HoTen)
                .Select(g => new Uc4NguoiDayOption { Id = g.Id, Ten = g.HoTen })
                .ToListAsync();
        }
        if (vm.LaLopMotMot)
        {
            var trinhDo = b.CaGoc.LopHoc.TrinhDo;
            var truoc = await _db.TrinhDos.AsNoTracking()
                .Where(t => t.ChuongTrinhId == trinhDo.ChuongTrinhId && t.ThuTu < trinhDo.ThuTu)
                .OrderByDescending(t => t.ThuTu).Select(t => (long?)t.Id).FirstOrDefaultAsync();
            vm.BaiHoc = await _db.BaiHocs.AsNoTracking()
                .Where(x => x.DeletedAt == null && x.KyNangId == b.CaGoc.KyNangId &&
                            (x.TrinhDoId == trinhDo.Id || (truoc.HasValue && x.TrinhDoId == truoc.Value)))
                .OrderBy(x => x.TrinhDo.ThuTu).ThenBy(x => x.SoThuTu)
                .Select(x => new Uc4BaiOption
                {
                    Id = x.Id, Ten = x.TrinhDo.TenTrinhDo + " · Bài " + x.SoThuTu + " — " + x.TenBai
                }).ToListAsync();
        }
        vm.HocBu = await _db.LuotThamDus.AsNoTracking()
            .Where(x => x.BuoiHocId == b.Id && x.Loai == LoaiLuotThamDu.Makeup)
            .Include(x => x.HocVien).Include(x => x.BaiHocMucTieu)
            .OrderBy(x => x.HocVien.MaHocVien)
            .Select(x => new Uc4HocBuItem
            {
                LuotId = x.Id, MaHocVien = x.HocVien.MaHocVien,
                TenHocVien = x.HocVien.HoTen, CoMat = x.CoMat,
                BaiMucTieu = x.BaiHocMucTieu != null ? x.BaiHocMucTieu.TenBai : null,
                BaiKhongConKhop = x.BaiHocMucTieuId != b.BaiHocId
            })
            .ToListAsync();
        vm.SoLuotHocBu = vm.HocBu.Count;
        vm.SoLuotHocBuCanThongBao = vm.HocBu.Count(x => x.BaiKhongConKhop);
        return vm;
    }

    public async Task<Uc4KetQua> HuyVaLuiAsync(long id, string? lyDo, long actorId)
    {
        lyDo = lyDo?.Trim();
        if (id <= 0 || string.IsNullOrWhiteSpace(lyDo) || lyDo.Length < 3 || lyDo.Length > 255)
            return Uc4KetQua.Loi("Lý do hủy phải từ 3 đến 255 ký tự.");
        try
        {
            await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            await KhoaLichUC4Async();
            await KhoaBuoiAsync(id);
            var b = await LayBuoiAsync(id, theoDoi: true);
            if (b == null || b.TrangThai != TrangThaiBuoiHoc.Pending ||
                b.CaGoc.LopHoc.TrangThai != TrangThaiLopHoc.Active)
                return Uc4KetQua.Loi("Chỉ hủy được buổi Chưa chốt của lớp đang hoạt động.");
            if (await _db.LuotThamDus.AnyAsync(x => x.BuoiHocId == id && x.CoMat.HasValue))
                return Uc4KetQua.Loi("Buổi đã có điểm danh: không được hủy qua chức năng này.");

            long? buoiLuiId = null;
            bool thieuGvBuoiMoi = false;
            var thayBai = new List<object>();
            var luotBaoLai = 0;
            if (b.LoaiBuoi == LoaiBuoiHoc.Regular)
            {
                var ca = b.CaGoc;
                var toanBo = await _db.BuoiHocs
                    .Where(x => x.CaHocId == b.CaHocId && x.LoaiBuoi == LoaiBuoiHoc.Regular)
                    .OrderBy(x => x.Ngay).ThenBy(x => x.GioBatDau).ThenBy(x => x.Id)
                    .ToListAsync();
                int viTri = toanBo.FindIndex(x => x.Id == id);
                if (viTri < 0) return Uc4KetQua.Loi("Không tìm thấy buổi trong chuỗi lịch của kỹ năng.");
                var phiaSau = toanBo.Skip(viTri + 1).ToList();
                if (phiaSau.Any(x => x.TrangThai == TrangThaiBuoiHoc.Locked))
                    return Uc4KetQua.Loi("Đã có buổi phía sau được chốt; không thể lùi lại bài đã dạy.");
                var chuaChot = phiaSau.Where(x => x.TrangThai == TrangThaiBuoiHoc.Pending).ToList();
                // Dong bo voi DiemDanh/Chot cua Dot 1: khoa tung buoi bi doi bai.
                foreach (var p in chuaChot.OrderBy(x => x.Id))
                    await KhoaBuoiAsync(p.Id);
                foreach (var p in chuaChot)
                {
                    if (DaBatDau(p) || await _db.LuotThamDus.AnyAsync(x => x.BuoiHocId == p.Id && x.CoMat.HasValue))
                        return Uc4KetQua.Loi("Đã có buổi phía sau bắt đầu hoặc điểm danh; không thể đổi bài đã dạy.");
                }
                // D15: lay ca ke tiep SAU BUOI THEO LICH CUOI CUNG CUA CUNG KY NANG.
                // Ke ca buoi da huy van la mot moc lich su trong danh sach ca.
                DateOnly cuoiCung = toanBo.Max(x => x.Ngay);
                var ngayMoi = CaTiepTheo(cuoiCung, ca.Thu);
                var buoiMoi = new BuoiHoc
                {
                    CaHocId = ca.Id, CaGoc = ca, Ngay = ngayMoi,
                    GioBatDau = ca.GioBatDau, GioKetThuc = ca.GioKetThuc,
                    LoaiBuoi = LoaiBuoiHoc.Regular, TrangThai = TrangThaiBuoiHoc.Pending,
                    CreatedAt = LucNayVN(), UpdatedAt = LucNayVN()
                };
                long? baiChuyen = b.BaiHocId;
                foreach (var p in chuaChot)
                {
                    var baiCu = p.BaiHocId;
                    p.BaiHocId = baiChuyen;
                    p.UpdatedAt = LucNayVN();
                    thayBai.Add(new { p.Id, BaiTruoc = baiCu, BaiSau = baiChuyen });
                    baiChuyen = baiCu;
                }
                buoiMoi.BaiHocId = baiChuyen;
                var trung = await KiemTraTrungLichAsync(buoiMoi);
                if (trung != null) return Uc4KetQua.Loi("Không lùi lịch được: " + trung);
                thieuGvBuoiMoi = !(await LayNguoiDayThucTeAsync(buoiMoi)).GvId.HasValue;
                // Buoi moi KHONG copy phong/day thay cua buoi da huy.
                // Phong offline cho Le tan xep lai; GV/TA thuc te lay theo phan cong ngay moi.
                _db.BuoiHocs.Add(buoiMoi);
                await _db.SaveChangesAsync();
                buoiLuiId = buoiMoi.Id;
                var affectedIds = chuaChot.Select(x => x.Id).ToList();
                luotBaoLai = await _db.LuotThamDus.AsNoTracking()
                    .CountAsync(x => affectedIds.Contains(x.BuoiHocId) &&
                                     x.Loai == LoaiLuotThamDu.Makeup &&
                                     x.BaiHocMucTieuId != x.BuoiHoc.BaiHocId);
            }
            b.TrangThai = TrangThaiBuoiHoc.Cancelled;
            b.LyDoHuy = lyDo;
            b.UpdatedAt = LucNayVN();
            // Giu nguyen luot tham du cu, du khong con hop le de diem danh.
            GhiAudit(actorId, "Hủy buổi và lùi lịch theo kỹ năng", id,
                new { LyDo = lyDo, BuoiMoiId = buoiLuiId, b.CaHocId,
                      BaiChuyen = thayBai, SoLuotHocBuCanXepLai = luotBaoLai });
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return Uc4KetQua.Dat(buoiLuiId.HasValue
                ? $"Đã hủy buổi #{id}, thêm buổi theo lịch #{buoiLuiId} trong đúng kỹ năng. Có {luotBaoLai} lượt học bù sai bài cần NVĐT xếp lại." +
                    (thieuGvBuoiMoi ? " CẢNH BÁO: buổi mới thiếu GV thực tế, phải bố trí dạy thay trước buổi." : "")
                : $"Đã hủy buổi bổ sung #{id}; không lùi lịch. Lượt cũ giữ lịch sử.");
        }
        catch (Exception ex) when (ex is DbUpdateException or InvalidOperationException or System.Data.Common.DbException or ArgumentOutOfRangeException)
        {
            return Uc4KetQua.Loi("Hủy/lùi lịch không thành công. Không có thay đổi nào được cam kết; xem lại lịch và thử sau.");
        }
    }

    public async Task<Uc4KetQua> ThayNguoiMotBuoiAsync(long id, long? gvThay, long? taThay, long actorId)
    {
        if (id <= 0) return Uc4KetQua.Loi("Buổi học không hợp lệ.");
        try
        {
            await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            await KhoaLichUC4Async();
            await KhoaBuoiAsync(id);
            var b = await LayBuoiAsync(id, theoDoi: true);
            if (b == null || b.TrangThai != TrangThaiBuoiHoc.Pending || DaBatDau(b))
                return Uc4KetQua.Loi("Chỉ phân công dạy thay cho buổi Chưa chốt, chưa bắt đầu.");
            if (b.CaGoc.LopHoc.TrangThai != TrangThaiLopHoc.Active)
                return Uc4KetQua.Loi("Lớp đã đóng.");
            if (gvThay.HasValue)
            {
                var gv = await _db.GiangViens.AsNoTracking().SingleOrDefaultAsync(x => x.Id == gvThay.Value);
                if (gv == null || !DangDay(gv, b.Ngay) || gv.Loai != LoaiGiangVien.Teacher ||
                    gv.KyNangId != b.CaGoc.KyNangId)
                    return Uc4KetQua.Loi("GV dạy thay phải đang dạy và có đúng chuyên môn của buổi.");
            }
            if (taThay.HasValue)
            {
                var ta = await _db.GiangViens.AsNoTracking().SingleOrDefaultAsync(x => x.Id == taThay.Value);
                if (ta == null || !DangDay(ta, b.Ngay) || ta.Loai != LoaiGiangVien.Assistant)
                    return Uc4KetQua.Loi("Trợ giảng dạy thay phải đang dạy và có loại hồ sơ Trợ giảng.");
            }
            var truoc = new { b.GvDayThayId, b.TaDayThayId };
            b.GvDayThayId = gvThay;
            b.TaDayThayId = taThay;
            var nguoi = await LayNguoiDayThucTeAsync(b);
            if (!nguoi.GvId.HasValue)
                return Uc4KetQua.Loi("Buổi thiếu giáo viên thực tế hợp lệ. Phải chọn GV thay đúng chuyên môn.");
            var trung = await KiemTraTrungLichAsync(b, boQuaId: b.Id);
            if (trung != null) return Uc4KetQua.Loi("Không lưu được dạy thay: " + trung);
            var canhBaoRanh = await CanhBaoNgoaiLichRanhAsync(b);
            b.UpdatedAt = LucNayVN();
            GhiAudit(actorId, "Phân công GV/TA dạy thay buổi", id,
                new { Truoc = truoc, Sau = new { b.GvDayThayId, b.TaDayThayId } });
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return Uc4KetQua.Dat("Đã lưu GV/TA dạy thay, kiểm tra chuyên môn và trùng lịch. " +
                (canhBaoRanh == null ? "" : "Cảnh báo: " + canhBaoRanh + "."));
        }
        catch (Exception ex) when (ex is DbUpdateException or InvalidOperationException or System.Data.Common.DbException)
        {
            return Uc4KetQua.Loi("Không lưu được phân công dạy thay do thay đổi dữ liệu hoặc ràng buộc.");
        }
    }

    public async Task<Uc4KetQua> ThemBuoiBoSungAsync(long buoiMauId, DateOnly ngay,
        TimeOnly gioBatDau, TimeOnly gioKetThuc, long? baiId, string? ghiChu,
        long actorId, bool laStaff, long? gvId)
    {
        if (buoiMauId <= 0 || ngay.Year < 2020 || gioBatDau >= gioKetThuc ||
            ngay.ToDateTime(gioBatDau) <= LucNayVN() || ghiChu?.Length > 500)
            return Uc4KetQua.Loi("Ngày/giờ phải hợp lệ, buổi bổ sung phải chưa bắt đầu, ghi chú tối đa 500 ký tự.");
        try
        {
            await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            await KhoaLichUC4Async();
            var mau = await LayBuoiAsync(buoiMauId, theoDoi: true);
            if (mau == null || mau.CaGoc.LopHoc.TrangThai != TrangThaiLopHoc.Active ||
                mau.CaGoc.LopHoc.HinhThucLoaiLop.Loai != LoaiLop.OneOnOne)
                return Uc4KetQua.Loi("Buổi bổ sung đang hỗ trợ cho lớp 1-1 đang hoạt động, đúng ca của kỹ năng.");
            var b = new BuoiHoc
            {
                CaHocId = mau.CaHocId, CaGoc = mau.CaGoc, Ngay = ngay,
                GioBatDau = gioBatDau, GioKetThuc = gioKetThuc,
                BaiHocId = baiId, GhiChu = string.IsNullOrWhiteSpace(ghiChu) ? null : ghiChu.Trim(),
                TrangThai = TrangThaiBuoiHoc.Pending, LoaiBuoi = LoaiBuoiHoc.Extra,
                CreatedAt = LucNayVN(), UpdatedAt = LucNayVN()
            };
            if (!laStaff && (!gvId.HasValue || !await GiaoVienPhuTrachBuoiAsync(b, gvId.Value)))
                return Uc4KetQua.Loi("GV/TA chỉ được tạo buổi bổ sung của kỹ năng đang được phân công thực tế.");
            var trinhDo = mau.CaGoc.LopHoc.TrinhDo;
            if (baiId.HasValue)
            {
                var bai = await _db.BaiHocs.AsNoTracking().Include(x => x.TrinhDo)
                    .SingleOrDefaultAsync(x => x.Id == baiId.Value);
                if (bai == null || bai.DeletedAt != null || bai.KyNangId != mau.CaGoc.KyNangId ||
                    bai.TrinhDo.ChuongTrinhId != trinhDo.ChuongTrinhId)
                    return Uc4KetQua.Loi("Bài học không cùng chương trình/kỹ năng của ca.");
                if (bai.TrinhDoId != trinhDo.Id)
                {
                    var truoc = await _db.TrinhDos.AsNoTracking()
                        .Where(t => t.ChuongTrinhId == trinhDo.ChuongTrinhId && t.ThuTu < trinhDo.ThuTu)
                        .OrderByDescending(t => t.ThuTu).Select(t => (long?)t.Id).FirstOrDefaultAsync();
                    if (!truoc.HasValue || bai.TrinhDoId != truoc.Value)
                        return Uc4KetQua.Loi("Chỉ được chọn bài của trình độ hiện tại hoặc trình độ ngay trước để học bù 1-1.");
                    // Cross-level 1-1 only for the exact BR16(a) missing lesson.
                    var mainIds = await _db.ThanhVienLops.AsNoTracking()
                        .Where(m => m.LopHocId == mau.CaGoc.LopHocId && m.NgayVao <= ngay &&
                            (!m.NgayRa.HasValue || m.NgayRa.Value > ngay))
                        .Select(m => m.HocVienId).ToListAsync();
                    if (mainIds.Count != 1 ||
                        await LopCuCoQuyenHocBuAsync(b, mainIds[0], mau.CaGoc.LopHocId, buMotMot: true) == null ||
                        await DaHocBaiNayAsync(mainIds[0], bai.Id))
                        return Uc4KetQua.Loi("Bài cũ phải thuộc trình độ ngay trước, đã dạy ở lớp cũ khi học viên còn là thành viên và chưa học hợp lệ.");
                    if (await _db.BuoiHocs.AsNoTracking().AnyAsync(x =>
                        x.CaGoc.LopHocId == mau.CaGoc.LopHocId &&
                        x.LoaiBuoi == LoaiBuoiHoc.Extra && x.BaiHocId == bai.Id &&
                        x.TrangThai == TrangThaiBuoiHoc.Pending))
                        return Uc4KetQua.Loi("Bài cũ này đã có buổi bổ sung 1-1 chưa chốt; không tạo lịch bù trùng bài.");
                }
                if (trinhDo.LaTrinhDoCuoi && bai.TrinhDoId == trinhDo.Id)
                    return Uc4KetQua.Loi("Advanced không có bài học cố định.");
            }
            else if (!trinhDo.LaTrinhDoCuoi)
                return Uc4KetQua.Loi("Buổi bổ sung Beginner/Intermediate phải chọn bài theo kỹ năng.");
            if (!baiId.HasValue && trinhDo.LaTrinhDoCuoi && string.IsNullOrWhiteSpace(ghiChu))
                return Uc4KetQua.Loi("Buổi bổ sung Advanced không có bài cần ghi chú chủ đề.");
            if (!(await LayNguoiDayThucTeAsync(b)).GvId.HasValue)
                return Uc4KetQua.Loi("Ngày mới thiếu GV thực tế hợp lệ; cần phân công GV trước khi tạo buổi.");
            if (!await CoHocVienChinhHopDongMotMotAsync(b))
                return Uc4KetQua.Loi("Lớp 1-1 chưa có đúng một học viên chính với hợp đồng hiệu lực ở ngày buổi.");
            var trung = await KiemTraTrungLichAsync(b);
            if (trung != null) return Uc4KetQua.Loi("Không thể thêm buổi: " + trung);
            var canhBaoRanh = await CanhBaoNgoaiLichRanhAsync(b);
            _db.BuoiHocs.Add(b);
            await _db.SaveChangesAsync();
            GhiAudit(actorId, "Thêm buổi bổ sung 1-1", b.Id,
                new { b.CaHocId, b.Ngay, b.GioBatDau, b.GioKetThuc, b.BaiHocId, b.GhiChu });
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return Uc4KetQua.Dat($"Đã tạo buổi bổ sung #{b.Id} cho đúng kỹ năng; buổi mới Chưa chốt, chưa xếp phòng. " +
                (canhBaoRanh == null ? "" : "Cảnh báo: " + canhBaoRanh + "."));
        }
        catch (Exception ex) when (ex is DbUpdateException or InvalidOperationException or System.Data.Common.DbException or ArgumentOutOfRangeException)
        {
            return Uc4KetQua.Loi("Không tạo được buổi bổ sung; dữ liệu thay đổi hoặc xung đột. Không có buổi nào được cam kết.");
        }
    }

    // NV Dao Tao xep truoc; GV/TA thuc te them hoc vien du them khi buoi da bat dau.
    private async Task<Uc4KetQua> GhiLuotHocBuAsync(long id, string? maHocVien,
        long actorId, bool duThem, long? gvId)
    {
        maHocVien = maHocVien?.Trim();
        if (id <= 0 || string.IsNullOrWhiteSpace(maHocVien) || maHocVien.Length > 30)
            return Uc4KetQua.Loi("Phải nhập mã học viên hợp lệ.");
        try
        {
            await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            await KhoaLichUC4Async();
            await KhoaBuoiAsync(id);
            var b = await LayBuoiAsync(id, theoDoi: true);
            if (b == null || b.TrangThai != TrangThaiBuoiHoc.Pending ||
                b.CaGoc.LopHoc.TrangThai != TrangThaiLopHoc.Active ||
                b.CaGoc.LopHoc.HinhThucLoaiLop.Loai != LoaiLop.Group)
                return Uc4KetQua.Loi("Lượt học bù/dự thêm nhóm chỉ được thêm vào buổi Chưa chốt của lớp nhóm đang hoạt động.");
            if (duThem)
            {
                if (!DaBatDau(b) || DaKetThuc(b) || !gvId.HasValue ||
                    !await TaiKhoanGiangVienHopLeAsync(actorId, gvId.Value) ||
                    !TinhQuyenBuoi(b, await LayNguoiDayThucTeAsync(b), false, gvId).DuocGhiNhan)
                    return Uc4KetQua.Loi("Chỉ người phụ trách ghi nhận buổi (TA nếu có, không thì GV) được thêm học viên dự thêm trong giờ học.");
            }
            else if (DaBatDau(b))
                return Uc4KetQua.Loi("Xếp học bù trước buổi chỉ áp dụng khi buổi chưa bắt đầu.");

            var hv = await _db.HocViens.AsNoTracking().SingleOrDefaultAsync(x => x.MaHocVien == maHocVien);
            if (hv == null || hv.DeletedAt != null || hv.TrangThai != TrangThaiHocVien.Studying)
                return Uc4KetQua.Loi("Học viên không tồn tại hoặc không ở trạng thái Đang học.");
            if (await LaHocVienChinh(b, hv.Id))
                return Uc4KetQua.Loi("Học viên đã là thành viên chính thức của lớp vào ngày buổi, không thêm lượt học bù.");
            if (!await LaLopKhacDungTrinhDoAsync(b, hv.Id) || !await CoHopDongDungChoHocBu(b, hv.Id))
                return Uc4KetQua.Loi("Cần lớp chính hợp lệ cùng trình độ hoặc quyền bù bài cũ suy từ lịch sử học; hợp đồng nhóm phải đúng hình thức tại ngày buổi.");
            if (await _db.LuotThamDus.AnyAsync(x => x.BuoiHocId == id && x.HocVienId == hv.Id))
                return Uc4KetQua.Loi("Học viên đã có lượt ở buổi này; không được thêm lượt trùng.");
            if (!BuoiCoBaiHopLe(b))
                return Uc4KetQua.Loi("Buổi chưa có bài hợp lệ theo kỹ năng/trình độ.");
            if (!duThem)
            {
                if (b.BaiHocId.HasValue)
                {
                    if (await DaHocBaiNayAsync(hv.Id, b.BaiHocId.Value))
                        return Uc4KetQua.Loi("Bài này đã có lượt Có mặt Đã chốt; không còn là bài thiếu để xếp bù trước.");
                    if (!await BaiBiBoLoTrenLopChinhAsync(b, hv.Id))
                        return Uc4KetQua.Loi("Lớp chính chưa dạy và chốt bài này; không thể xếp trước như một bài còn thiếu.");
                    if (await _db.LuotThamDus.AnyAsync(x =>
                        x.HocVienId == hv.Id && x.Loai == LoaiLuotThamDu.Makeup &&
                        x.BaiHocMucTieuId == b.BaiHocId &&
                        x.BuoiHoc.TrangThai == TrangThaiBuoiHoc.Pending))
                        return Uc4KetQua.Loi("Học viên đã có lượt học bù khác đang xếp cho bài này; cần hủy lượt đó trước.");
                }
                if (!b.BaiHocId.HasValue && !await CoBuoiVangAdvancedAsync(b, hv.Id))
                    return Uc4KetQua.Loi("Chưa xác định được buổi Advanced cùng kỹ năng đã vắng để xếp bù.");
            }
            int siSo = await SiSoBuoiAsync(b);
            if (siSo >= b.CaGoc.LopHoc.HinhThucLoaiLop.SucChua)
                return Uc4KetQua.Loi("Buổi đã hết chỗ theo trần sĩ số, không thể xếp học bù/dự thêm.");
            var luot = new LuotThamDu
            {
                BuoiHocId = b.Id, HocVienId = hv.Id, Loai = LoaiLuotThamDu.Makeup,
                BaiHocMucTieuId = b.BaiHocId, CoMat = null,
                CreatedAt = LucNayVN(), UpdatedAt = LucNayVN()
            };
            _db.LuotThamDus.Add(luot);
            if (!duThem && b.PhongHocId.HasValue && !b.HocOnlineThay)
            {
                var phong = await _db.PhongHocs.AsNoTracking()
                    .SingleOrDefaultAsync(p => p.Id == b.PhongHocId.Value);
                if (phong != null && siSo + 1 > phong.SucChua)
                    b.PhongHocId = null; // BR27: tra ve danh sach Le tan xep lai.
            }
            await _db.SaveChangesAsync();
            GhiAudit(actorId, duThem ? "GV/TA thêm học viên dự thêm" : "NVĐT xếp học bù trước", b.Id,
                new { luot.Id, hv.MaHocVien, luot.BaiHocMucTieuId, Buoi = b.Id,
                      SiSoSau = siSo + 1, b.PhongHocId });
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return Uc4KetQua.Dat(duThem
                ? "Đã thêm học viên dự thêm như một lượt học bù chưa điểm danh; nếu thiếu sức chứa phòng phải báo Lễ tân ngoài hệ thống."
                : "Đã xếp học bù, có audit; nếu phòng không đủ chỗ thì đã bỏ phòng để Lễ tân xếp lại.");
        }
        catch (Exception ex) when (ex is DbUpdateException or InvalidOperationException or System.Data.Common.DbException)
        {
            return Uc4KetQua.Loi("Không ghi được lượt học bù; kiểm tra lại hợp đồng, sĩ số và dữ liệu đang thay đổi.");
        }
    }

    public Task<Uc4KetQua> XepHocBuAsync(long buoiId, string? maHocVien, long actorId) =>
        GhiLuotHocBuAsync(buoiId, maHocVien, actorId, duThem: false, gvId: null);

    public Task<Uc4KetQua> DuThemAsync(long buoiId, string? maHocVien, long actorId, long giangVienId) =>
        GhiLuotHocBuAsync(buoiId, maHocVien, actorId, duThem: true, gvId: giangVienId);

    public async Task<Uc4KetQua> HuyLuotHocBuAsync(long buoiId, long luotId, string? lyDo, long actorId)
    {
        lyDo = lyDo?.Trim();
        if (buoiId <= 0 || luotId <= 0 || string.IsNullOrWhiteSpace(lyDo) ||
            lyDo.Length < 3 || lyDo.Length > 255)
            return Uc4KetQua.Loi("Hủy lượt học bù phải có lý do từ 3 đến 255 ký tự.");
        try
        {
            await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            await KhoaLichUC4Async();
            await KhoaBuoiAsync(buoiId);
            var b = await LayBuoiAsync(buoiId, theoDoi: true);
            if (b == null || b.TrangThai != TrangThaiBuoiHoc.Pending || DaBatDau(b))
                return Uc4KetQua.Loi("Chỉ hủy lượt học bù trước khi buổi chưa chốt bắt đầu.");
            var luot = await _db.LuotThamDus.SingleOrDefaultAsync(x => x.Id == luotId && x.BuoiHocId == buoiId);
            if (luot == null || luot.Loai != LoaiLuotThamDu.Makeup || luot.CoMat.HasValue)
                return Uc4KetQua.Loi("Không thể hủy: lượt không phải học bù hoặc đã điểm danh.");
            luot.DeletedAt = LucNayVN();
            luot.UpdatedAt = LucNayVN();
            GhiAudit(actorId, "Hủy mềm lượt học bù trước buổi", buoiId,
                new { LuotId = luot.Id, luot.HocVienId, luot.BaiHocMucTieuId, LyDo = lyDo });
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return Uc4KetQua.Dat("Đã hủy mềm lượt học bù chưa điểm danh, lưu lý do vào nhật ký và trả lại chỗ.");
        }
        catch (Exception ex) when (ex is DbUpdateException or InvalidOperationException or System.Data.Common.DbException)
        {
            return Uc4KetQua.Loi("Không thể hủy lượt học bù; kiểm tra lại vì dữ liệu có thể đã thay đổi.");
        }
    }

    public async Task<Uc4KetQua> SuaBaiMucTieuAsync(long buoiId, long luotId, long actorId)
    {
        if (buoiId <= 0 || luotId <= 0) return Uc4KetQua.Loi("Lượt học bù không hợp lệ.");
        try
        {
            await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            await KhoaLichUC4Async();
            await KhoaBuoiAsync(buoiId);
            var b = await LayBuoiAsync(buoiId, theoDoi: true);
            if (b == null || b.TrangThai != TrangThaiBuoiHoc.Pending || DaBatDau(b) || !b.BaiHocId.HasValue)
                return Uc4KetQua.Loi("Chỉ được đổi bài mục tiêu trước buổi Beginner/Intermediate chưa diễn ra.");
            var luot = await _db.LuotThamDus.SingleOrDefaultAsync(x => x.Id == luotId && x.BuoiHocId == buoiId);
            if (luot == null || luot.Loai != LoaiLuotThamDu.Makeup || luot.CoMat.HasValue)
                return Uc4KetQua.Loi("Lượt không phải học bù chưa điểm danh.");
            if (luot.BaiHocMucTieuId == b.BaiHocId)
                return Uc4KetQua.Loi("Bài mục tiêu đã khớp bài hiện tại của buổi.");
            if (await DaHocBaiNayAsync(luot.HocVienId, b.BaiHocId.Value))
                return Uc4KetQua.Loi("Học viên đã có lượt Có mặt Đã chốt ở bài mới, không thể đổi bài mục tiêu.");
            var hv = await _db.HocViens.AsNoTracking().SingleOrDefaultAsync(x => x.Id == luot.HocVienId);
            if (hv == null || hv.TrangThai != TrangThaiHocVien.Studying ||
                !await LaLopKhacDungTrinhDoAsync(b, luot.HocVienId) ||
                !await CoHopDongDungChoHocBu(b, luot.HocVienId))
                return Uc4KetQua.Loi("Học viên, lớp chính hoặc hợp đồng hiện tại không đủ điều kiện học bù tại ngày buổi.");
            if (!await BaiBiBoLoTrenLopChinhAsync(b, luot.HocVienId))
                return Uc4KetQua.Loi("Bài mục tiêu chưa được dạy hợp lệ trong lịch sử lớp chính của học viên.");
            var truoc = luot.BaiHocMucTieuId;
            luot.BaiHocMucTieuId = b.BaiHocId;
            luot.UpdatedAt = LucNayVN();
            GhiAudit(actorId, "Sửa bài mục tiêu học bù theo đồng ý của học viên", buoiId,
                new { LuotId = luot.Id, luot.HocVienId, Truoc = truoc, Sau = luot.BaiHocMucTieuId });
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return Uc4KetQua.Dat("Đã sửa bài mục tiêu theo bài hiện tại của buổi và ghi nhật ký. Chỉ thực hiện khi học viên đã đồng ý ngoài hệ thống.");
        }
        catch (Exception ex) when (ex is DbUpdateException or InvalidOperationException or System.Data.Common.DbException)
        {
            return Uc4KetQua.Loi("Không thể sửa bài mục tiêu; vui lòng kiểm tra lại dữ liệu.");
        }
    }
}
