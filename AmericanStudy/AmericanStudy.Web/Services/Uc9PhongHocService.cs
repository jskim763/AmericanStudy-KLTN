using System.Data;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using AmericanStudy.Web.Data;
using AmericanStudy.Web.Models.Entities;
using AmericanStudy.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace AmericanStudy.Web.Services;

// UC9: room assignment per offline session (FR56-58), staff-only FR60.
// All writes are server-checked inside Serializable transaction + common UC9 application lock.
public sealed class Uc9PhongHocService
{
    private readonly AmericanStudyDbContext _db;
    private readonly TrainingTestClock _clock;
    private readonly ILogger<Uc9PhongHocService> _logger;
    public Uc9PhongHocService(AmericanStudyDbContext db, TrainingTestClock clock,
        ILogger<Uc9PhongHocService> logger)
    {
        _db = db; _clock = clock; _logger = logger;
    }

    public DateOnly HomNayVn => _clock.BusinessTodayVn;
    public DateTime LucNayVn => _clock.BusinessNowVn;

    private static IQueryable<BuoiHoc> CoLop(AmericanStudyDbContext db) =>
        db.BuoiHocs.Include(b => b.CaGoc).ThenInclude(c => c.LopHoc)
            .ThenInclude(l => l.HinhThucLoaiLop)
            .Include(b => b.CaGoc).ThenInclude(c => c.KyNang)
            .Include(b => b.PhongHoc);

    private static bool LaOffline(BuoiHoc b) =>
        b.CaGoc.LopHoc.HinhThucLoaiLop.HinhThuc == HinhThucHoc.Offline && !b.HocOnlineThay;

    private static bool DaBatDau(BuoiHoc b, DateTime now) =>
        b.Ngay.ToDateTime(b.GioBatDau) <= now;

    private static Uc9BuoiVm MapBuoi(BuoiHoc b, int siSo) => new()
    {
        BuoiId = b.Id,
        Ngay = b.Ngay,
        GioBatDau = b.GioBatDau,
        GioKetThuc = b.GioKetThuc,
        MaLop = b.CaGoc.LopHoc.MaLop,
        KyNang = b.CaGoc.KyNang.TenKyNang,
        TrangThai = b.TrangThai,
        SiSoBuoi = siSo,
        PhongHocId = b.PhongHocId,
        MaPhong = b.PhongHoc?.MaPhong,
        SucChuaPhong = b.PhongHoc?.SucChua,
        PhongNgungDung = b.PhongHocId.HasValue && (b.PhongHoc == null || b.PhongHoc.TrangThai != TrangThaiPhongHoc.Active)
    };

    // BR27: roster at session date [vao,ra) plus booked makeup students, counted uniquely.
    // Walk-in students during session do not affect the scheduling capacity check.
    private async Task<Dictionary<long, int>> SiSoNgayAsync(IReadOnlyList<BuoiHoc> buois)
    {
        if (buois.Count == 0) return new();
        var ids = buois.Select(x => x.Id).ToArray();
        var lopIds = buois.Select(x => x.CaGoc.LopHocId).Distinct().ToArray();
        var minDate = buois.Min(x => x.Ngay);
        var maxDate = buois.Max(x => x.Ngay);
        var members = await _db.ThanhVienLops.AsNoTracking()
            .Where(t => lopIds.Contains(t.LopHocId) && t.NgayVao <= maxDate &&
                (!t.NgayRa.HasValue || t.NgayRa.Value > minDate))
            .Select(t => new { t.LopHocId, t.HocVienId, t.NgayVao, t.NgayRa })
            .ToListAsync();
        var makeups = await _db.LuotThamDus.AsNoTracking()
            .Where(t => ids.Contains(t.BuoiHocId) && t.DeletedAt == null &&
                t.Loai == LoaiLuotThamDu.Makeup)
            .Select(t => new { t.BuoiHocId, t.HocVienId })
            .ToListAsync();
        var makeupLookup = makeups.ToLookup(x => x.BuoiHocId, x => x.HocVienId);
        var memberLookup = members.ToLookup(x => x.LopHocId);
        var result = new Dictionary<long, int>();
        foreach (var b in buois)
        {
            var idsForSession = memberLookup[b.CaGoc.LopHocId]
                .Where(t => t.NgayVao <= b.Ngay && (!t.NgayRa.HasValue || t.NgayRa.Value > b.Ngay))
                .Select(t => t.HocVienId)
                .Concat(makeupLookup[b.Id])
                .Distinct();
            result[b.Id] = idsForSession.Count();
        }
        return result;
    }

    private async Task<int> SiSoBuoiAsync(BuoiHoc b) =>
        (await SiSoNgayAsync(new[] { b }))[b.Id];

    // UC6 v1.2: one read-only roster count per session, using the EXACT UC9
    // membership + booked-makeup rule. Batch IDs to avoid SQL parameter limits.
    public async Task<Dictionary<long, int>> LaySiSoBuoiBaoCaoAsync(IReadOnlyCollection<long> buoiIds)
    {
        var values = buoiIds.Distinct().ToArray();
        var all = new Dictionary<long, int>();
        foreach (var group in values.Chunk(500))
        {
            var buois = await CoLop(_db).AsNoTracking()
                .Where(b => group.Contains(b.Id)).ToListAsync();
            var counts = await SiSoNgayAsync(buois);
            foreach (var item in counts) all[item.Key] = item.Value;
        }
        return all;
    }

    public async Task<Uc9DanhMucVm> DanhMucAsync()
    {
        return new Uc9DanhMucVm
        {
            Phongs = await _db.PhongHocs.AsNoTracking().OrderBy(x => x.MaPhong)
                .Select(x => new Uc9PhongItemVm
                {
                    Id=x.Id, MaPhong=x.MaPhong, TenPhong=x.TenPhong,
                    SucChua=x.SucChua, TrangThai=x.TrangThai
                }).ToListAsync()
        };
    }

    public async Task<Uc9PhongFormVm?> TimPhongAsync(long id) =>
        await _db.PhongHocs.AsNoTracking().Where(x=>x.Id==id)
            .Select(x => new Uc9PhongFormVm
            {
                Id=x.Id, MaPhong=x.MaPhong, TenPhong=x.TenPhong,
                SucChua=x.SucChua, TrangThai=x.TrangThai
            }).SingleOrDefaultAsync();

    private async Task KhoaGiaoDichAsync()
    {
        const string resource = "AmericanStudy_UC9_XepPhong";
        await _db.Database.ExecuteSqlInterpolatedAsync($@"
DECLARE @result int;
EXEC @result = sys.sp_getapplock @Resource={resource}, @LockMode=N'Exclusive',
    @LockOwner=N'Transaction', @LockTimeout=10000;
IF @result < 0 THROW 51110, N'Khong lay duoc khoa xep phong.', 1;");
    }

    private void GhiNhatKy(long actor, string hanhDong, string doiTuong,
        long id, object content)
    {
        _db.NhatKyThaoTacs.Add(new NhatKyThaoTac
        {
            NguoiThucHienId=actor, HanhDong=hanhDong,
            DoiTuong=doiTuong, MaDoiTuong=id.ToString(),
            ThoiDiem=_clock.BusinessNowVn,
            ChiTiet=JsonSerializer.Serialize(content)
        });
    }

    // Only known SQL contention failures are converted to a user-friendly response.
    // Unexpected schema/programming failures are logged and rethrown for investigation.
    private static bool LaLoiCanhTranh(Exception ex)
    {
        for (Exception? e = ex; e != null; e = e.InnerException)
        {
            if (e is TimeoutException) return true;
            if (e is SqlException sql)
            {
                foreach (SqlError err in sql.Errors)
                    if (err.Number is 1205 or 1222 or -2 or 51110) return true;
            }
        }
        return false;
    }

    private async Task<Uc9KetQua> BaoVeGiaoDichAsync(string thaoTac, long actor,
        long doiTuongId, Func<Task<Uc9KetQua>> operation)
    {
        try { return await operation(); }
        catch (DbUpdateConcurrencyException ex)
        {
            _logger.LogWarning(ex, "UC9 concurrency {ThaoTac} actor={Actor} id={Id}",
                thaoTac, actor, doiTuongId);
        }
        catch (DbUpdateException ex) when (LaLoiCanhTranh(ex))
        {
            _logger.LogWarning(ex, "UC9 database contention {ThaoTac} actor={Actor} id={Id}",
                thaoTac, actor, doiTuongId);
        }
        catch (SqlException ex) when (LaLoiCanhTranh(ex))
        {
            _logger.LogWarning(ex, "UC9 SQL contention {ThaoTac} actor={Actor} id={Id}",
                thaoTac, actor, doiTuongId);
        }
        catch (TimeoutException ex)
        {
            _logger.LogWarning(ex, "UC9 timeout {ThaoTac} actor={Actor} id={Id}",
                thaoTac, actor, doiTuongId);
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "UC9 unexpected DB update failure {ThaoTac} actor={Actor} id={Id}",
                thaoTac, actor, doiTuongId);
            throw;
        }
        catch (SqlException ex)
        {
            _logger.LogError(ex, "UC9 unexpected SQL failure {ThaoTac} actor={Actor} id={Id}",
                thaoTac, actor, doiTuongId);
            throw;
        }
        return new(false, "Dữ liệu đang thay đổi, vui lòng tải lại trang và thử lại.");
    }

    public Task<Uc9KetQua> LuuPhongAsync(Uc9PhongFormVm vm, long actor) =>
        BaoVeGiaoDichAsync("LuuPhong", actor, vm.Id, () => LuuPhongCoreAsync(vm, actor));

    private async Task<Uc9KetQua> LuuPhongCoreAsync(Uc9PhongFormVm vm, long actor)
    {
        vm.MaPhong=(vm.MaPhong??"").Trim();
        vm.TenPhong=(vm.TenPhong??"").Trim();
        if (vm.MaPhong.Length is < 1 or > 20 || vm.TenPhong.Length is < 1 or > 100 ||
            vm.SucChua < 1 || vm.SucChua > 500 ||
            vm.TrangThai != TrangThaiPhongHoc.Active && vm.TrangThai != TrangThaiPhongHoc.Inactive)
            return new(false, "Thông tin phòng học không hợp lệ.");
        await using var tx=await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await KhoaGiaoDichAsync();
        if (await _db.PhongHocs.AnyAsync(p=>p.MaPhong==vm.MaPhong && p.Id!=vm.Id))
            return new(false, "Mã phòng đã tồn tại.");
        var now = _clock.BusinessNowUtc;
        PhongHoc? room;
        object? before = null;
        if (vm.Id == 0)
        {
            room=new PhongHoc { CreatedAt=now };
            _db.PhongHocs.Add(room);
        }
        else
        {
            room=await _db.PhongHocs.SingleOrDefaultAsync(x=>x.Id==vm.Id);
            if(room==null) return new(false, "Không tìm thấy phòng hoặc phòng đã xóa.");
            before=new { room.MaPhong, room.TenPhong, room.SucChua, room.TrangThai };
            // Inactive is allowed for a formerly used room, but must not silently break future bookings.
            if (vm.TrangThai == TrangThaiPhongHoc.Inactive && room.TrangThai != TrangThaiPhongHoc.Inactive)
            {
                bool hasFuture = await CoLop(_db).AsNoTracking().AnyAsync(b =>
                    b.PhongHocId==room.Id && b.TrangThai==TrangThaiBuoiHoc.Pending &&
                    !b.HocOnlineThay && b.Ngay >= _clock.BusinessTodayVn);
                if (hasFuture) return new(false,"Phòng còn buổi chưa diễn ra đã xếp. Chuyển phòng trước khi ngừng dùng.");
            }
            // UC9 v1.1 B3: check the proposed lower capacity inside the same Serializable
            // transaction and UC9 application lock used for assigning the room.
            if (vm.SucChua < room.SucChua)
            {
                var candidates = await CoLop(_db).AsNoTracking()
                    .Where(b => b.PhongHocId == room.Id &&
                        b.TrangThai == TrangThaiBuoiHoc.Pending &&
                        !b.HocOnlineThay && b.Ngay >= _clock.BusinessTodayVn)
                    .ToListAsync();
                var nowVn = LucNayVn;
                var upcoming = candidates.Where(b => !DaBatDau(b, nowVn)).ToList();
                var numbers = await SiSoNgayAsync(upcoming);
                var excessive = upcoming.Where(b => numbers[b.Id] > vm.SucChua)
                    .OrderBy(b => b.Ngay).ThenBy(b => b.GioBatDau).ThenBy(b => b.Id)
                    .ToList();
                if (excessive.Count != 0)
                {
                    var details = string.Join("; ", excessive.Take(5).Select(b =>
                        $"#{b.Id} ({b.CaGoc.LopHoc.MaLop}, {b.Ngay:dd/MM/yyyy} " +
                        $"{b.GioBatDau:HH:mm}, sĩ số {numbers[b.Id]} > {vm.SucChua})"));
                    var more = excessive.Count > 5 ? $"; và {excessive.Count - 5} buổi khác" : "";
                    return new(false, "Không thể giảm sức chứa; hãy đổi phòng cho các buổi chưa bắt đầu: " + details + more);
                }
            }
        }
        room.MaPhong=vm.MaPhong; room.TenPhong=vm.TenPhong;
        room.SucChua=vm.SucChua; room.TrangThai=vm.TrangThai; room.UpdatedAt=now;
        // Save room first only to obtain ID; v2 interceptor adds a safe business clock anchor.
        await _db.SaveChangesAsync();
        GhiNhatKy(actor, vm.Id==0 ? "UC9 - Tạo phòng học" : "UC9 - Sửa phòng học", "phong_hoc", room.Id,
            new { Truoc=before, Sau=new { room.MaPhong,room.TenPhong,room.SucChua,room.TrangThai } });
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
        return new(true, "Đã lưu phòng học và nhật ký.");
    }

    public async Task<Uc9LichNgayVm> LichNgayAsync(DateOnly ngay)
    {
        var all=await CoLop(_db).AsNoTracking().Where(x => x.Ngay==ngay &&
            x.TrangThai!=TrangThaiBuoiHoc.Cancelled &&
            x.CaGoc.LopHoc.HinhThucLoaiLop.HinhThuc==HinhThucHoc.Offline &&
            !x.HocOnlineThay).OrderBy(x=>x.GioBatDau).ThenBy(x=>x.Id).ToListAsync();
        var counts=await SiSoNgayAsync(all);
        var buoiVms = all.Select(x => MapBuoi(x, counts[x.Id])).ToList();
        // B2: one batched room query, then group the already loaded sessions in memory.
        // Even a room without any session must appear on the room-based schedule.
        var rooms = await _db.PhongHocs.AsNoTracking()
            .Where(p => p.TrangThai == TrangThaiPhongHoc.Active)
            .OrderBy(p => p.MaPhong)
            .Select(p => new Uc9LichPhongVm
            {
                Id=p.Id, MaPhong=p.MaPhong, TenPhong=p.TenPhong, SucChua=p.SucChua
            }).ToListAsync();
        var byRoom = buoiVms.Where(x => x.PhongHocId.HasValue)
            .ToLookup(x => x.PhongHocId!.Value);
        foreach (var room in rooms)
            room.Buois = byRoom[room.Id].OrderBy(x => x.GioBatDau)
                .ThenBy(x => x.BuoiId).ToList();
        return new Uc9LichNgayVm { Ngay=ngay, BuoiOffline=buoiVms,
            LichTheoPhong=rooms };
    }

    public async Task<Uc9XepPhongVm?> XemXepPhongAsync(long buoiId)
    {
        var b=await CoLop(_db).AsNoTracking().SingleOrDefaultAsync(x=>x.Id==buoiId);
        if (b==null || !LaOffline(b) || b.TrangThai!=TrangThaiBuoiHoc.Pending) return null;
        int siSo=await SiSoBuoiAsync(b);
        var statuses = await TinhTrangPhongAsync(b, siSo);
        return new Uc9XepPhongVm
        {
            Buoi=MapBuoi(b,siSo),
            TinhTrangPhong=statuses,
            GoiY=statuses.Where(x => x.CoTheChon).Select(x => new Uc9PhongGoiYVm
            {
                Id=x.Id, MaPhong=x.MaPhong, TenPhong=x.TenPhong,
                SucChua=x.SucChua, SiSoBuoi=siSo
            }).ToList()
        };
    }

    // B1: load all rooms, overlapping sessions and attendee counts in batches.
    // Exclude the session being assigned so its OWN current room is not marked busy.
    private async Task<List<Uc9TinhTrangPhongVm>> TinhTrangPhongAsync(BuoiHoc b, int siSo)
    {
        var rooms = await _db.PhongHocs.AsNoTracking()
            .OrderBy(p => p.TrangThai == TrangThaiPhongHoc.Active ? 0 : 1)
            .ThenBy(p => p.SucChua).ThenBy(p => p.MaPhong).ToListAsync();
        var occupied = await CoLop(_db).AsNoTracking()
            .Where(x => x.Id != b.Id && x.PhongHocId.HasValue &&
                x.Ngay == b.Ngay && x.TrangThai != TrangThaiBuoiHoc.Cancelled &&
                !x.HocOnlineThay && x.GioBatDau < b.GioKetThuc &&
                x.GioKetThuc > b.GioBatDau)
            .OrderBy(x => x.GioBatDau).ThenBy(x => x.Id).ToListAsync();
        var counts = await SiSoNgayAsync(occupied);
        var byRoom = occupied.ToLookup(x => x.PhongHocId!.Value);
        var now = LucNayVn;
        return rooms.Select(p => new Uc9TinhTrangPhongVm
        {
            Id=p.Id, MaPhong=p.MaPhong, TenPhong=p.TenPhong,
            SucChua=p.SucChua, TrangThai=p.TrangThai,
            SiSoBuoiDangXep=siSo, LaPhongHienTai=b.PhongHocId == p.Id,
            BuoiDangChiem=byRoom[p.Id].Select(x => new Uc9BuoiChiemPhongVm
            {
                BuoiId=x.Id, MaLop=x.CaGoc.LopHoc.MaLop,
                KyNang=x.CaGoc.KyNang.TenKyNang,
                GioBatDau=x.GioBatDau, GioKetThuc=x.GioKetThuc,
                SiSo=counts[x.Id], TrangThai=x.TrangThai,
                CoTheDoiPhong=x.TrangThai == TrangThaiBuoiHoc.Pending && !DaBatDau(x,now)
            }).ToList()
        }).ToList();
    }

    private async Task<List<Uc9PhongGoiYVm>> GoiYPhongAsync(BuoiHoc b,int siSo)
    {
        var overlap=await _db.BuoiHocs.AsNoTracking()
            .Where(x=>x.Ngay==b.Ngay && x.Id!=b.Id &&
                x.TrangThai!=TrangThaiBuoiHoc.Cancelled && !x.HocOnlineThay &&
                x.PhongHocId!=null && x.GioBatDau < b.GioKetThuc && x.GioKetThuc > b.GioBatDau)
            .Select(x=>x.PhongHocId!.Value).Distinct().ToListAsync();
        var phong=await _db.PhongHocs.AsNoTracking()
            .Where(x=>x.TrangThai==TrangThaiPhongHoc.Active && x.SucChua>=siSo &&
                !overlap.Contains(x.Id))
            .OrderBy(x=>x.SucChua).ThenBy(x=>x.MaPhong).ToListAsync();
        return phong.Select(x=>new Uc9PhongGoiYVm
        { Id=x.Id,MaPhong=x.MaPhong,TenPhong=x.TenPhong,SucChua=x.SucChua,SiSoBuoi=siSo }).ToList();
    }

    public Task<Uc9KetQua> XepPhongAsync(long buoiId, long phongId, long actor) =>
        BaoVeGiaoDichAsync("XepPhong", actor, buoiId,
            () => XepPhongCoreAsync(buoiId, phongId, actor));

    private async Task<Uc9KetQua> XepPhongCoreAsync(long buoiId,long phongId,long actor)
    {
        await using var tx=await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await KhoaGiaoDichAsync();
        var b=await CoLop(_db).SingleOrDefaultAsync(x=>x.Id==buoiId);
        if(b==null || !LaOffline(b) || b.TrangThai!=TrangThaiBuoiHoc.Pending)
            return new(false,"Chỉ xếp phòng cho buổi Offline chưa chốt, chưa hủy.");
        if(DaBatDau(b,LucNayVn)) return new(false,"Buổi đã bắt đầu, không được xếp phòng hồi tố.");
        int siso=await SiSoBuoiAsync(b);
        var rooms=await GoiYPhongAsync(b,siso);
        if(!rooms.Any(x=>x.Id==phongId))
            return new(false,"Phòng đã ngừng dùng, thiếu sức chứa hoặc trùng giờ. Tải lại danh sách.");
        var old=b.PhongHocId;
        if(old==phongId) return new(true,"Buổi đã dùng phòng này, không có thay đổi.");
        b.PhongHocId=phongId;
        b.UpdatedAt=_clock.BusinessNowUtc;
        GhiNhatKy(actor,"UC9 - Xếp phòng cho buổi", "buoi_hoc",b.Id,
            new { b.Ngay,b.GioBatDau,b.GioKetThuc, SiSo=siso,
                PhongTruoc=old, PhongSau=phongId });
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
        return new(true,"Đã xếp phòng, kiểm trùng và sức chứa; có nhật ký.");
    }

    // FR60: staff alone decides online conversion after receptionist reports the room shortage.
    public Task<Uc9KetQua> ChuyenOnlineAsync(long buoiId, string? lyDo,
        bool leTanDaRaSoat, long actor) =>
        BaoVeGiaoDichAsync("ChuyenOnline", actor, buoiId,
            () => ChuyenOnlineCoreAsync(buoiId, lyDo, leTanDaRaSoat, actor));

    private async Task<Uc9KetQua> ChuyenOnlineCoreAsync(long buoiId,string? lyDo,
        bool leTanDaRaSoat,long actor)
    {
        lyDo=(lyDo??"").Trim();
        if(!leTanDaRaSoat || lyDo.Length is < 10 or > 255)
            return new(false,"NVĐT cần xác nhận Lễ tân đã rà soát hết phương án phòng và nhập lý do (10–255 ký tự).");
        await using var tx=await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await KhoaGiaoDichAsync();
        var b=await CoLop(_db).SingleOrDefaultAsync(x=>x.Id==buoiId);
        if(b==null || !LaOffline(b) || b.TrangThai!=TrangThaiBuoiHoc.Pending ||
            b.PhongHocId.HasValue || DaBatDau(b,LucNayVn))
            return new(false,"FR60 chỉ áp dụng buổi Offline chưa bắt đầu/chưa xếp phòng, đang pending.");
        int siso=await SiSoBuoiAsync(b);
        var rooms=await GoiYPhongAsync(b,siso);
        if(rooms.Count!=0)
            return new(false,"Vẫn có phòng phù hợp. Lễ tân cần xếp phòng trước khi xét chuyển Online.");
        long? gv=b.GvDayThayId;
        if(!gv.HasValue)
            gv=await _db.PhanCongGiangDays.AsNoTracking()
                .Where(p=>p.LopHocId==b.CaGoc.LopHocId && p.KyNangId==b.CaGoc.KyNangId &&
                    p.VaiTro==LoaiGiangVien.Teacher && p.NgayBatDau<=b.Ngay &&
                    (!p.NgayKetThuc.HasValue || p.NgayKetThuc.Value>b.Ngay))
                .OrderByDescending(p=>p.NgayBatDau).Select(p=>(long?)p.GiangVienId)
                .FirstOrDefaultAsync();
        if(!gv.HasValue) return new(false,"Chưa tìm được giáo viên thực tế của buổi.");
        var teacher=await _db.GiangViens.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==gv.Value);
        if(teacher==null || teacher.DeletedAt!=null || string.IsNullOrWhiteSpace(teacher.LinkOnline) ||
            teacher.NgayNgungDay.HasValue && teacher.NgayNgungDay.Value<=b.Ngay)
            return new(false,"Giáo viên thực tế chưa có link Online hợp lệ hoặc đã ngừng dạy.");
        b.HocOnlineThay=true;
        b.PhongHocId=null;
        b.UpdatedAt=_clock.BusinessNowUtc;
        GhiNhatKy(actor,"FR60 - NVĐT chuyển buổi Offline sang Online","buoi_hoc",b.Id,
            new { b.Ngay,b.GioBatDau,b.GioKetThuc, SiSo=siso,
                GvThucTe=gv.Value, LyDo=lyDo, LeTanDaRasoat=true,
                HinhThucSau="online",PhongHocIdSau=(long?)null });
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
        return new(true,"Đã chuyển buổi sang Online, giữ lớp gốc, có nhật ký. NVĐT/GV cần báo học viên ngoài hệ thống.");
    }
}
