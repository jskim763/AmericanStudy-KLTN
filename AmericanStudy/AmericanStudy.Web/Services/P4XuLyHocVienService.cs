using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AmericanStudy.Web.Data;
using AmericanStudy.Web.Models.Entities;
using AmericanStudy.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace AmericanStudy.Web.Services;

// P4 dot 2B / BR08-BR16: complete one student at a time, with staff confirmation.
// The destination is an EXISTING class created with schedule/teacher by P6.
// No migration, no implicit class creation, no implicit closing of the old class.
public sealed class P4XuLyHocVienService
{
    private readonly AmericanStudyDbContext _db;
    private readonly TrainingTestClock _testClock;
    private readonly P4TienDoHocVienService _progress;
    private readonly P4LenTrinhDoService _br08;
    private readonly ILogger<P4XuLyHocVienService> _logger;
    private DateTime LucNay() => _testClock.BusinessNowVn;
    private DateOnly HomNay() => DateOnly.FromDateTime(LucNay());

    public P4XuLyHocVienService(AmericanStudyDbContext db, TrainingTestClock testClock,
        ILogger<P4XuLyHocVienService> logger,
        ILogger<P4LenTrinhDoService> br08Logger)
    {
        _db = db;
        _testClock = testClock;
        _progress = new P4TienDoHocVienService(db, testClock);
        _br08 = new P4LenTrinhDoService(db, testClock, br08Logger);
        _logger = logger;
    }

    private async Task KhoaAsync(string resource)
    {
        await _db.Database.ExecuteSqlInterpolatedAsync($@"
DECLARE @ret int;
EXEC @ret = sys.sp_getapplock @Resource = {resource},
    @LockMode = N'Exclusive', @LockOwner = N'Transaction', @LockTimeout = 10000;
IF @ret < 0 THROW 51602, N'Khong khoa duoc giao dich BR16.', 1;");
    }

    private async Task<bool> NhanVienHopLeAsync(long id) =>
        await (from u in _db.Users.AsNoTracking()
               join ur in _db.UserRoles.AsNoTracking() on u.Id equals ur.UserId
               join r in _db.Roles.AsNoTracking() on ur.RoleId equals r.Id
               where u.Id == id && u.TrangThai == TrangThaiTaiKhoan.Active && r.Name == "staff"
               select u.Id).AnyAsync();

    private static bool ThuocKhoang(DateOnly from, DateOnly? through, DateOnly date) =>
        from <= date && (!through.HasValue || through.Value > date);

    private async Task<P4LopDichBr16Vm> DanhGiaLopDichAsync(
        LopHoc lop, HopDong hd, DateOnly day, IReadOnlyCollection<LichRanhHocVien> lichRanh,
        IReadOnlyCollection<long> kyNangIds, long lopCuId)
    {
        var ngayVao = lop.NgayBatDau > day ? lop.NgayBatDau : day;
        var row = new P4LopDichBr16Vm
        {
            LopHocId = lop.Id, MaLop = lop.MaLop, TenTrinhDo = lop.TrinhDo.TenTrinhDo,
            HinhThucLoai = lop.HinhThucLoaiLop.HinhThuc + " / " + lop.HinhThucLoaiLop.Loai,
            SucChua = lop.HinhThucLoaiLop.SucChua,
            NgayVao = ngayVao
        };
        if (lop.Id == lopCuId || lop.TrangThai != TrangThaiLopHoc.Active ||
            lop.DeletedAt.HasValue || lop.NgayXacNhanLenTrinhDo.HasValue)
            row.LyDoKhongDat.Add("Lớp không nhận học viên hoặc trùng lớp cũ.");
        if (lop.TrinhDo.ChuongTrinhId != hd.ChuongTrinhId ||
            lop.HinhThucLoaiLopId != hd.HinhThucLoaiLopId)
            row.LyDoKhongDat.Add("Khác chương trình hoặc hình thức/loại lớp so với hợp đồng.");
        if (ngayVao < hd.NgayBatDau ||
            (hd.NgayKetThuc.HasValue && ngayVao > hd.NgayKetThuc.Value))
            row.LyDoKhongDat.Add("Không có hợp đồng hiệu lực tại ngày vào lớp.");

        var cas = await _db.CaHocs.AsNoTracking().Where(c => c.LopHocId == lop.Id).ToListAsync();
        if (cas.Count != kyNangIds.Count ||
            cas.Select(c => c.KyNangId).Distinct().Count() != kyNangIds.Count ||
            kyNangIds.Any(k => cas.Count(c => c.KyNangId == k) != 1))
            row.LyDoKhongDat.Add("P6 chưa tạo đúng một ca cho mỗi kỹ năng.");
        if (cas.Any(c => !lichRanh.Any(r => r.Thu == c.Thu &&
            r.GioBatDau <= c.GioBatDau && r.GioKetThuc >= c.GioKetThuc)))
            row.LyDoKhongDat.Add("Lịch rảnh của học viên không khớp đủ các ca; cần cập nhật P1.");

        var buois = await _db.BuoiHocs.AsNoTracking()
            .Where(b => b.CaGoc.LopHocId == lop.Id && b.LoaiBuoi == LoaiBuoiHoc.Regular)
            .Select(b => new { b.Id, b.Ngay, b.GioBatDau, b.TrangThai,
                b.GvDayThayId, KyNangId = b.CaGoc.KyNangId }).ToListAsync();
        var pending = buois.Where(b => b.TrangThai == TrangThaiBuoiHoc.Pending &&
            b.Ngay >= ngayVao).ToList();
        row.BuoiChuaChot = pending.Count;
        // Joining today must not retroactively make a student eligible for a
        // session that has already started this morning/afternoon.
        if (pending.Any(b => b.Ngay == day &&
            b.Ngay.ToDateTime(b.GioBatDau) <= LucNay()))
            row.LyDoKhongDat.Add("Đã có buổi lớp đích bắt đầu hôm nay; chọn ngày vào sau theo P1/P5.");
        if (hd.NgayKetThuc.HasValue && pending.Any(b => b.Ngay > hd.NgayKetThuc.Value))
            row.LyDoKhongDat.Add("Hợp đồng hết hạn trước khi học xong các buổi còn lại; xử lý P3 trước.");
        if (kyNangIds.Any(k => !pending.Any(b => b.KyNangId == k)))
            row.LyDoKhongDat.Add("Lớp đích không còn buổi theo lịch cho đủ kỹ năng từ ngày vào.");
        if (buois.Any(b => b.TrangThai == TrangThaiBuoiHoc.Locked &&
            b.Ngay.ToDateTime(b.GioBatDau) > LucNay()))
            row.LyDoKhongDat.Add("Lớp đích có buổi chốt tương lai; cần rà soát Time Test.");

        // A P6 destination must have a qualified effective teacher on every
        // remaining regular session. A teacher substitute is resolved per session.
        var assign = await _db.PhanCongGiangDays.AsNoTracking()
            .Where(p => p.LopHocId == lop.Id && p.VaiTro == "teacher")
            .Select(p => new { p.KyNangId, p.GiangVienId, p.NgayBatDau, p.NgayKetThuc })
            .ToListAsync();
        var gvIds = assign.Select(p => p.GiangVienId)
            .Concat(pending.Where(b => b.GvDayThayId.HasValue).Select(b => b.GvDayThayId!.Value))
            .Distinct().ToArray();
        var gv = await _db.GiangViens.AsNoTracking().Where(g => gvIds.Contains(g.Id))
            .ToDictionaryAsync(g => g.Id);
        foreach (var b in pending)
        {
            var owners = assign.Where(p => p.KyNangId == b.KyNangId &&
                p.NgayBatDau <= b.Ngay && (!p.NgayKetThuc.HasValue || p.NgayKetThuc >= b.Ngay)).ToList();
            if (owners.Count != 1)
            {
                row.LyDoKhongDat.Add("Thiếu hoặc trùng GV theo phân công hiệu lực.");
                break;
            }
            long id = b.GvDayThayId ?? owners[0].GiangVienId;
            if (!gv.TryGetValue(id, out var teacher) || teacher.DeletedAt.HasValue ||
                teacher.Loai != LoaiGiangVien.Teacher || teacher.KyNangId != b.KyNangId ||
                (teacher.NgayNgungDay.HasValue && teacher.NgayNgungDay.Value <= b.Ngay))
            {
                row.LyDoKhongDat.Add("Thiếu GV đủ chuyên môn/phân công hiệu lực ở lịch P6.");
                break;
            }
        }

        var members = await _db.ThanhVienLops.AsNoTracking()
            .Where(m => m.LopHocId == lop.Id).ToListAsync();
        row.SiSoLucVao = members.Count(m => ThuocKhoang(m.NgayVao, m.NgayRa, ngayVao));
        var ngayCuoi = pending.Count > 0 ? pending.Max(x => x.Ngay) : ngayVao;
        var moc = members.Where(m => m.NgayVao >= ngayVao && m.NgayVao <= ngayCuoi)
            .Select(m => m.NgayVao).Append(ngayVao).Distinct();
        if (moc.Any(d => members.Count(m => ThuocKhoang(m.NgayVao, m.NgayRa, d)) >= row.SucChua))
            row.LyDoKhongDat.Add("Vượt trần sĩ số tại ngày vào hoặc giai đoạn lớp tiếp theo.");
        return row;
    }

    public async Task<P4XuLyHocVienVm?> LayFormAsync(long lopCuId, long hocVienId)
    {
        if (lopCuId <= 0 || hocVienId <= 0) return null;
        var day = HomNay();
        var old = await _db.LopHocs.AsNoTracking().Include(l => l.TrinhDo)
            .SingleOrDefaultAsync(l => l.Id == lopCuId);
        var hv = await _db.HocViens.AsNoTracking().SingleOrDefaultAsync(h => h.Id == hocVienId);
        if (old == null || hv == null) return null;
        var tv = await _db.ThanhVienLops.AsNoTracking()
            .Where(m => m.LopHocId == lopCuId && m.HocVienId == hocVienId &&
                !m.NgayRa.HasValue)
            .OrderByDescending(m => m.NgayVao).FirstOrDefaultAsync();
        if (tv == null) return null;
        var vm = new P4XuLyHocVienVm
        {
            LopCuId = lopCuId, MaLopCu = old.MaLop, HocVienId = hv.Id,
            ThanhVienLopCuId = tv.Id, HoTen = hv.HoTen, MaHocVien = hv.MaHocVien,
            TrinhDoCuId = old.TrinhDoId, TenTrinhDoCu = old.TrinhDo.TenTrinhDo,
            NgayXuLy = day, NgayXacNhanBr08 = old.NgayXacNhanLenTrinhDo ?? default
        };
        var next = await _db.TrinhDos.AsNoTracking()
            .Where(t => t.ChuongTrinhId == old.TrinhDo.ChuongTrinhId && t.ThuTu > old.TrinhDo.ThuTu)
            .OrderBy(t => t.ThuTu).FirstOrDefaultAsync();
        if (next != null)
        {
            vm.TrinhDoMoiId = next.Id;
            vm.TenTrinhDoMoi = next.TenTrinhDo;
        }
        if (old.TrinhDo.LaTrinhDoCuoi || next == null ||
            old.TrangThai != TrangThaiLopHoc.Active || old.DeletedAt.HasValue ||
            !old.NgayXacNhanLenTrinhDo.HasValue || old.NgayXacNhanLenTrinhDo > day)
            vm.LyDoTamDung.Add("Lớp không phải Beginner/Intermediate đã xác nhận BR08 và còn hoạt động.");
        if (_testClock.IsLegacyTestMode)
            vm.LyDoTamDung.Add("Đang bật giờ giả; không được ghi quyết định P4.");
        // DB has CHECK ngay_ra > ngay_vao, so never close membership on its first day.
        if (tv.NgayVao >= day)
            vm.LyDoTamDung.Add("Chỉ được rời lớp từ ngày SAU ngày vào (ràng buộc CSDL).");
        if (hv.DeletedAt.HasValue || hv.TrangThai != TrangThaiHocVien.Studying ||
            hv.TrinhDoId != old.TrinhDoId || tv.NgayVao > day)
            vm.LyDoTamDung.Add("Học viên chưa ở lớp hôm nay, đã ngừng học hoặc trình độ hiện tại đã đổi.");
        var open = await _db.ThanhVienLops.AsNoTracking()
            .Where(m => m.HocVienId == hocVienId && !m.NgayRa.HasValue).ToListAsync();
        if (open.Count != 1 || open[0].Id != tv.Id)
            vm.LyDoTamDung.Add("Có giai đoạn thành viên chưa kết thúc khác; cần xử lý xung đột.");
        if (await _db.BuoiHocs.AsNoTracking().AnyAsync(b =>
            b.CaGoc.LopHocId == lopCuId && b.Ngay >= day &&
            b.TrangThai == TrangThaiBuoiHoc.Pending))
            vm.LyDoTamDung.Add("Lớp cũ còn buổi chưa chốt từ hôm nay; phải xử lý buổi trước khi rời lớp.");
        var luc = LucNay();
        if (await _db.BuoiHocs.AsNoTracking().AnyAsync(b =>
            b.CaGoc.LopHocId == lopCuId && b.Ngay == day &&
            b.GioBatDau <= TimeOnly.FromDateTime(luc) &&
            b.TrangThai != TrangThaiBuoiHoc.Cancelled))
            vm.LyDoTamDung.Add("Lớp cũ có buổi đã bắt đầu hôm nay; tránh mất hiệu lực điểm danh.");
        if (await _db.LuotThamDus.AsNoTracking().AnyAsync(l =>
            l.HocVienId == hocVienId && l.Loai == LoaiLuotThamDu.Main &&
            l.CoMat.HasValue && l.BuoiHoc.CaGoc.LopHocId == lopCuId && l.BuoiHoc.Ngay >= day))
            vm.LyDoTamDung.Add("Có điểm danh lớp cũ từ ngày xử lý; chưa thể kết thúc thành viên.");
        var classCheck = await _br08.LayChiTietAsync(lopCuId);
        if (classCheck == null || classCheck.CoBuoiDaChotTrongTuongLai ||
            !classCheck.DuCaDungKyNang || classCheck.KyNangs.Count == 0 ||
            classCheck.KyNangs.Any(k => k.DaChotHopLeTheoThoiGian < 15))
            vm.LyDoTamDung.Add("Số buổi đã dạy của lớp không còn đạt BR08; cần rà soát lớp.");
        var td = await _progress.LayTienDoAsync(lopCuId, hocVienId);
        if (td == null) return null;
        vm.KyNangs = td.KyNangs;
        vm.BaiConThieu = td.KyNangs.SelectMany(k => k.BaiChuaCoMat).ToList();
        vm.SoBaiThieu = vm.BaiConThieu.Count;
        vm.Du15BaiMoiKyNang = td.DanhMucBaiDayDu && td.KyNangs.All(k =>
            k.SoBaiDaCoMat == 15 && k.BaiChuaCoMat.Count == 0);
        vm.CoDuLieuBatThuong = td.CoDuLieuCanRasoat;
        if (td.CoDuLieuCanRasoat || !td.DanhMucBaiDayDu)
            vm.LyDoTamDung.Add("Dữ liệu Có mặt/chốt tương lai hoặc danh mục 15 bài có bất thường; phải đối chiếu trước.");
        if (vm.BaiConThieu.Any(b => !b.LopCuDaDayBaiNay))
            vm.LyDoTamDung.Add("Còn bài lớp cũ chưa dạy; không thể quyết định học bù theo BR16.");

        var hds = await _db.HopDongs.AsNoTracking()
            .Where(h => h.HocVienId == hocVienId && h.NgayBatDau <= day &&
                (!h.NgayKetThuc.HasValue || h.NgayKetThuc.Value >= day))
            .ToListAsync();
        if (hds.Count != 1 || hds[0].ChuongTrinhId != old.TrinhDo.ChuongTrinhId ||
            hds[0].HinhThucLoaiLopId != old.HinhThucLoaiLopId)
        {
            vm.LyDoTamDung.Add("Phải có đúng một hợp đồng cùng chương trình, hình thức và loại lớp hiệu lực hôm nay.");
            return await TaoChuKyAsync(vm, day);
        }
        if (next == null) return await TaoChuKyAsync(vm, day);
        var lich = await _db.LichRanhHocViens.AsNoTracking()
            .Where(r => r.HocVienId == hocVienId).ToListAsync();
        var skills = await _db.KyNangs.AsNoTracking()
            .Where(k => k.ChuongTrinhId == old.TrinhDo.ChuongTrinhId)
            .Select(k => k.Id).ToListAsync();
        var lopDichs = await _db.LopHocs.AsNoTracking()
            .Include(l => l.TrinhDo).Include(l => l.HinhThucLoaiLop)
            .Where(l => l.TrangThai == TrangThaiLopHoc.Active &&
                (l.TrinhDoId == next.Id || l.TrinhDoId == old.TrinhDoId) &&
                l.Id != old.Id && !l.NgayXacNhanLenTrinhDo.HasValue)
            .OrderBy(l => l.MaLop).Take(120).ToListAsync();
        if (lopDichs.Count == 120)
            vm.LyDoTamDung.Add("Quá nhiều lớp đích; danh sách đối chiếu giới hạn 120, không được kết luận chưa có lớp.");
        foreach (var lop in lopDichs)
        {
            var d = await DanhGiaLopDichAsync(lop, hds[0], day, lich, skills, old.Id);
            if (lop.TrinhDoId == next.Id) vm.LopTrinhDoMoi.Add(d);
            else vm.LopTrinhDoCu.Add(d);
        }
        // P6 must create at least one next-level class with schedules and teachers
        // before BR16 may process ANY student, even BR16(b).
        vm.DaCoLopMoiTuP6 = vm.LopTrinhDoMoi.Any(c =>
            !c.LyDoKhongDat.Any(r => r.StartsWith("P6 chưa", StringComparison.Ordinal) ||
                r.StartsWith("Thiếu GV", StringComparison.Ordinal) ||
                r.StartsWith("Thiếu hoặc trùng GV", StringComparison.Ordinal) ||
                r.StartsWith("Khác chương trình", StringComparison.Ordinal) ||
                r.StartsWith("Lớp đích không còn buổi", StringComparison.Ordinal)));
        if (!vm.DaCoLopMoiTuP6)
            vm.LyDoTamDung.Add("P6 chưa có lớp trình độ mới đủ lịch và GV; lớp cũ tiếp tục chờ, chưa xử lý học viên.");
        return await TaoChuKyAsync(vm, day);
    }

    private async Task<P4XuLyHocVienVm> TaoChuKyAsync(P4XuLyHocVienVm vm, DateOnly day)
    {
        // Stale-snapshot guard. The entire input is rechecked INSIDE the write
        // transaction; a destination is also re-evaluated with locked membership.
        var luot = await _db.LuotThamDus.AsNoTracking()
            .Where(l => l.HocVienId == vm.HocVienId)
            .OrderBy(l => l.Id)
            .Select(l => new { l.Id, l.CoMat, l.Loai, l.BaiHocMucTieuId,
                l.BuoiHocId, l.BuoiHoc.BaiHocId, l.BuoiHoc.TrangThai,
                l.BuoiHoc.Ngay, l.BuoiHoc.GioBatDau }).ToListAsync();
        var source = JsonSerializer.Serialize(new
        {
            version = "P4-BR16-dot2B-v1.1", day, vm.LopCuId, vm.HocVienId,
            vm.ThanhVienLopCuId, vm.TrinhDoCuId, vm.TrinhDoMoiId,
            vm.NgayXacNhanBr08, vm.Du15BaiMoiKyNang, vm.CoDuLieuBatThuong,
            vm.DaCoLopMoiTuP6,
            bai = vm.BaiConThieu.Select(x => new { x.BaiHocId, x.LopCuDaDayBaiNay })
                .OrderBy(x => x.BaiHocId).ToArray(),
            skills = vm.KyNangs.Select(x => new { x.KyNangId, x.SoLuotCoMatHopLe,
                x.SoBaiDaCoMat, x.SoLuotChotTuongLai, x.SoLuotKhongDuDieuKien })
                .OrderBy(x => x.KyNangId).ToArray(),
            stops = vm.LyDoTamDung,
            classes = vm.LopTrinhDoMoi.Concat(vm.LopTrinhDoCu)
                .OrderBy(x => x.LopHocId).Select(c => new { c.LopHocId, c.NgayVao,
                    c.SiSoLucVao, c.BuoiChuaChot, errors = c.LyDoKhongDat }).ToArray(),
            luot
        });
        vm.ChuKyDoiChieu = Convert.ToHexString(SHA256.HashData(
            Encoding.UTF8.GetBytes(source))).ToLowerInvariant();
        return vm;
    }

    public async Task<P4KetQua> XuLyAsync(P4QuyetDinhHocVienVm input, long actorId)
    {
        if (_testClock.IsLegacyTestMode) return P4KetQua.Loi("Không xử lý BR16 khi đang bật Time Test.");
        if (input.LopCuId <= 0 || input.HocVienId <= 0 || input.ThanhVienLopCuId <= 0 ||
            input.NgayXuLy != HomNay() || input.ChuKyDoiChieu?.Length != 64 ||
            !input.XacNhanDaChotDanhSach || !input.XacNhanLichRanhVaHopDong ||
            !input.XacNhanBaiConThieu ||
            (input.Nhanh != P4NhanhXuLy.DuBai && input.Nhanh != P4NhanhXuLy.LenVaBu &&
                input.Nhanh != P4NhanhXuLy.OTrinhDoCu) ||
            (input.LopDichId.HasValue && input.LopDichId.Value <= 0) ||
            (!input.LopDichId.HasValue && !input.XacNhanChoXepLop) ||
            (input.Nhanh == P4NhanhXuLy.LenVaBu && !input.LopDichId.HasValue))
            return P4KetQua.Loi("Chưa đủ lựa chọn, xác nhận nghiệp vụ hoặc dữ liệu form không hợp lệ.");
        try
        {
            await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            await KhoaAsync("AmericanStudy_UC4_DieuHanh_Lich");
            await KhoaAsync($"uc2:hv:{input.HocVienId}");
            var hopDongLockIds = await _db.HopDongs.AsNoTracking()
                .Where(h => h.HocVienId == input.HocVienId &&
                    h.NgayBatDau <= input.NgayXuLy &&
                    (!h.NgayKetThuc.HasValue || h.NgayKetThuc.Value >= input.NgayXuLy))
                .Select(h => h.Id).ToListAsync();
            if (hopDongLockIds.Count != 1)
                return P4KetQua.Loi("Học viên không có đúng một hợp đồng hiệu lực.");
            await KhoaAsync($"uc2:hopdong:{hopDongLockIds[0]}");
            var ids = new[] { input.LopCuId, input.LopDichId ?? input.LopCuId }
                .Distinct().OrderBy(x => x).ToList();
            foreach (var id in ids) await KhoaAsync($"p1:lop:{id}");
            // UC4 point-attendance/locking uses a per-session application lock,
            // not the class lock. Serialise the source/target sessions as BR08
            // and P5 closing do, in ascending ID order to avoid lock cycles.
            var buoiIds = await _db.BuoiHocs.AsNoTracking()
                .Where(b => ids.Contains(b.CaGoc.LopHocId))
                .OrderBy(b => b.Id).Select(b => b.Id).ToListAsync();
            foreach (var buoiId in buoiIds)
                await KhoaAsync($"AmericanStudy_UC4_Buoi_{buoiId}");
            if (!await NhanVienHopLeAsync(actorId))
                return P4KetQua.Loi("Tài khoản NVĐT không còn quyền hoặc đã bị khóa.");
            if (input.NgayXuLy != HomNay())
                return P4KetQua.Loi("Đã sang ngày mới; tải lại trang để đối chiếu.");
            var vm = await LayFormAsync(input.LopCuId, input.HocVienId);
            if (vm == null || vm.ThanhVienLopCuId != input.ThanhVienLopCuId ||
                !vm.DuocXuLy || !string.Equals(vm.ChuKyDoiChieu,
                    input.ChuKyDoiChieu, StringComparison.OrdinalIgnoreCase))
                return P4KetQua.Loi("Dữ liệu học viên/lớp đã thay đổi hoặc chưa đủ điều kiện. Hãy tải lại form.");
            if (vm.Du15BaiMoiKyNang != (input.Nhanh == P4NhanhXuLy.DuBai))
                return P4KetQua.Loi("Nhánh BR16 không khớp số BÀI khác nhau đã học hợp lệ.");
            if (input.Nhanh == P4NhanhXuLy.LenVaBu && vm.SoBaiThieu <= 0)
                return P4KetQua.Loi("BR16(a) chỉ dùng khi còn bài học cần bù.");
            P4LopDichBr16Vm? dich = null;
            if (input.LopDichId.HasValue)
            {
                dich = (input.Nhanh == P4NhanhXuLy.OTrinhDoCu
                    ? vm.LopTrinhDoCu : vm.LopTrinhDoMoi)
                    .SingleOrDefault(d => d.LopHocId == input.LopDichId.Value);
                if (dich == null || !dich.DuDieuKien)
                    return P4KetQua.Loi("Lớp đích không đủ điều kiện BR18/P6; tải lại form.");
            }
            else if ((input.Nhanh == P4NhanhXuLy.OTrinhDoCu
                    ? vm.LopTrinhDoCu : vm.LopTrinhDoMoi).Any(d => d.DuDieuKien))
                return P4KetQua.Loi("Đã có lớp phù hợp. Phải chọn lớp; không được để học viên chưa có lớp.");

            var oldMember = await _db.ThanhVienLops.SingleOrDefaultAsync(m =>
                m.Id == input.ThanhVienLopCuId && m.HocVienId == input.HocVienId &&
                m.LopHocId == input.LopCuId && !m.NgayRa.HasValue && m.NgayVao <= input.NgayXuLy);
            var hv = await _db.HocViens.SingleOrDefaultAsync(h => h.Id == input.HocVienId);
            if (oldMember == null || hv == null || hv.TrinhDoId != vm.TrinhDoCuId)
                return P4KetQua.Loi("Học viên không còn ở lớp cũ hoặc trình độ đã thay đổi.");
            var hd = await _db.HopDongs.AsNoTracking().SingleOrDefaultAsync(h =>
                h.HocVienId == hv.Id && h.NgayBatDau <= input.NgayXuLy &&
                (!h.NgayKetThuc.HasValue || h.NgayKetThuc.Value >= input.NgayXuLy));
            if (hd == null) return P4KetQua.Loi("Không còn hợp đồng hiệu lực; xử lý P3 trước.");
            if (hd.Id != hopDongLockIds[0])
                return P4KetQua.Loi("Hợp đồng đã thay đổi; tải lại form.");
            if (await _db.ThanhVienLops.AnyAsync(m => m.HocVienId == hv.Id &&
                m.Id != oldMember.Id && (!m.NgayRa.HasValue || m.NgayRa.Value > input.NgayXuLy)))
                return P4KetQua.Loi("Có thành viên lớp khác chồng ngày; dừng để rà soát.");
            // R54: with a destination, keep membership in the old class
            // THROUGH the waiting period; [old.start, old.end) meets the new
            // [new.start, new.end) exactly at the new class's start date.
            // With NO destination, release the old class today (unassigned).
            oldMember.NgayRa = dich?.NgayVao ?? input.NgayXuLy;
            if (oldMember.NgayRa <= oldMember.NgayVao)
                return P4KetQua.Loi("Khoảng thành viên lớp cũ không hợp lệ; dừng để kiểm tra ngày vào.");
            oldMember.UpdatedAt = LucNay();
            if (input.Nhanh != P4NhanhXuLy.OTrinhDoCu)
            {
                hv.TrinhDoId = vm.TrinhDoMoiId;
                hv.UpdatedAt = LucNay();
            }
            await _db.SaveChangesAsync(); // free filtered unique 'open' membership before insert
            ThanhVienLop? newMember = null;
            if (dich != null)
            {
                newMember = new ThanhVienLop
                {
                    HocVienId = hv.Id, LopHocId = dich.LopHocId,
                    NgayVao = dich.NgayVao, CreatedAt = LucNay()
                };
                _db.ThanhVienLops.Add(newMember);
                await _db.SaveChangesAsync();
            }
            var action = input.Nhanh switch
            {
                P4NhanhXuLy.LenVaBu => "P4 - BR16(a) lên trình độ và bù bài cũ",
                P4NhanhXuLy.OTrinhDoCu => "P4 - BR16(b) giữ trình độ cũ",
                _ => "P4 - Học đủ bài lên trình độ mới"
            };
            _db.NhatKyThaoTacs.Add(new NhatKyThaoTac
            {
                NguoiThucHienId = actorId, HanhDong = action,
                DoiTuong = "hoc_vien", MaDoiTuong = hv.Id.ToString(CultureInfo.InvariantCulture),
                ThoiDiem = LucNay(),
                ChiTiet = JsonSerializer.Serialize(new
                {
                    version = "P4-2B", hocVienId = hv.Id, lopHocCuId = input.LopCuId,
                    thanhVienCuId = oldMember.Id, trinhDoCuId = vm.TrinhDoCuId,
                    trinhDoMoiId = vm.TrinhDoMoiId, nhanh = input.Nhanh,
                    ngayXuLy = input.NgayXuLy, ngayRa = oldMember.NgayRa,
                    lopHocMoiId = newMember?.LopHocId, thanhVienMoiId = newMember?.Id,
                    ngayVaoMoi = newMember?.NgayVao, hopDongId = hd.Id,
                    baiConThieuIds = vm.BaiConThieu.Select(b => b.BaiHocId).ToArray(),
                    sauXuLyChuaCoLop = newMember == null,
                    xacNhanDaChotDanhSach = input.XacNhanDaChotDanhSach,
                    ghiChu = input.GhiChu
                })
            });
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return P4KetQua.Dat($"Đã ghi P4 cho {vm.MaHocVien}, giữ lịch sử và nhật ký. " +
                (newMember == null ? "Học viên chưa có lớp, xếp lại qua P1. " :
                    $"Giữ thành viên lớp cũ đến ngày vào lớp mới {dich!.NgayVao:dd/MM/yyyy}; " +
                    $"vào lớp {dich.MaLop} từ ngày này (R54). ") +
                (input.Nhanh == P4NhanhXuLy.LenVaBu ?
                    $"Còn {vm.SoBaiThieu} bài cũ: xếp học bù qua UC4, lớp 1-1 dùng buổi bổ sung. " : "") +
                "Không tự đóng lớp cũ; đối chiếu P5 sau khi xử lý hết học viên.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "P4 BR16 transaction failed for student {StudentId}", input.HocVienId);
            return P4KetQua.Loi("Không thể xác nhận BR16; giao dịch chưa được cam kết. Giữ web và gửi log cho người kiểm tra.");
        }
    }
}
