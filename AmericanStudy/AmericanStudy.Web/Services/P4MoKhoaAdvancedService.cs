using System.Data;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AmericanStudy.Web.Data;
using AmericanStudy.Web.Models.Entities;
using AmericanStudy.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace AmericanStudy.Web.Services;

// P4/BR20 + FR59: gia han khoa Advanced trong CUNG lop.
// Khong tao lop moi, khong doi trinh do, khong doi thanh vien lop,
// khong sua cac buoi cu. Moi ky nang duoc tao dung 15 buoi regular moi
// va chi commit neu TAT CA deu hop le.
public sealed class P4MoKhoaAdvancedService
{
    private readonly AmericanStudyDbContext _db;
    private readonly TrainingTestClock _testClock;
    private readonly ILogger<P4MoKhoaAdvancedService> _logger;

    public P4MoKhoaAdvancedService(AmericanStudyDbContext db,
        TrainingTestClock testClock, ILogger<P4MoKhoaAdvancedService> logger)
    {
        _db = db;
        _testClock = testClock;
        _logger = logger;
    }

    private DateTime LucNay() => _testClock.BusinessNowVn;
    private DateOnly HomNay() => DateOnly.FromDateTime(LucNay());
    private static byte LayThu(DateOnly d) => d.DayOfWeek == DayOfWeek.Sunday
        ? (byte)8 : (byte)((int)d.DayOfWeek + 1);
    private static bool HieuLuc(PhanCongGiangDay p, DateOnly ngay) =>
        p.NgayBatDau <= ngay && (!p.NgayKetThuc.HasValue || p.NgayKetThuc >= ngay);
    private static bool ChoiGio(TimeOnly bd1, TimeOnly kt1, TimeOnly bd2, TimeOnly kt2) =>
        bd1 < kt2 && bd2 < kt1;

    private async Task KhoaAsync(string resource)
    {
        await _db.Database.ExecuteSqlInterpolatedAsync($@"
DECLARE @ret int;
EXEC @ret = sys.sp_getapplock @Resource = {resource},
    @LockMode = N'Exclusive', @LockOwner = N'Transaction', @LockTimeout = 10000;
IF @ret < 0 THROW 51920, N'Khong lay duoc khoa P4 BR20.', 1;");
    }

    private async Task<bool> NhanVienHopLeAsync(long id) =>
        await (from u in _db.Users.AsNoTracking()
               join ur in _db.UserRoles.AsNoTracking() on u.Id equals ur.UserId
               join r in _db.Roles.AsNoTracking() on ur.RoleId equals r.Id
               where u.Id == id && u.TrangThai == TrangThaiTaiKhoan.Active && r.Name == "staff"
               select u.Id).AnyAsync();

    private sealed record LichMoi(long KyNangId, long CaHocId, DateOnly Ngay,
        TimeOnly BatDau, TimeOnly KetThuc, long Gv, long? Ta);

    public async Task<P4MoKhoaAdvancedVm?> LayFormAsync(long lopHocId)
    {
        if (lopHocId <= 0) return null;
        var now = LucNay();
        var today = DateOnly.FromDateTime(now);
        var lop = await _db.LopHocs.AsNoTracking().Include(l => l.TrinhDo)
            .SingleOrDefaultAsync(l => l.Id == lopHocId);
        if (lop == null) return null;
        var kyNangs = await _db.KyNangs.AsNoTracking()
            .Where(k => k.ChuongTrinhId == lop.TrinhDo.ChuongTrinhId)
            .OrderBy(k => k.ThuTu).ThenBy(k => k.Id).ToListAsync();
        var caHocs = await _db.CaHocs.AsNoTracking()
            .Where(c => c.LopHocId == lop.Id).OrderBy(c => c.Id).ToListAsync();
        var buois = await _db.BuoiHocs.AsNoTracking()
            .Where(b => b.CaGoc.LopHocId == lop.Id)
            .OrderBy(b => b.Id).ToListAsync();
        var regular = buois.Where(b => b.LoaiBuoi == LoaiBuoiHoc.Regular).ToList();
        var members = await _db.ThanhVienLops.AsNoTracking()
            .Where(m => m.LopHocId == lop.Id).OrderBy(m => m.Id).ToListAsync();
        var phanCongs = await _db.PhanCongGiangDays.AsNoTracking()
            .Where(p => p.LopHocId == lop.Id).OrderBy(p => p.Id).ToListAsync();
        var hocVienIds = members.Select(m => m.HocVienId).Distinct().ToArray();
        var hocViens = await _db.HocViens.AsNoTracking()
            .Where(h => hocVienIds.Contains(h.Id)).OrderBy(h => h.Id).ToListAsync();
        var nhanSu = await _db.GiangViens.AsNoTracking()
            .Where(g => !g.DeletedAt.HasValue).OrderBy(g => g.HoTen).ToListAsync();

        DateOnly? ngayCuoi = regular.Count > 0 ? regular.Max(b => b.Ngay) : null;
        var earliest = today.AddDays(1);
        if (ngayCuoi.HasValue && ngayCuoi.Value >= earliest)
            earliest = ngayCuoi.Value.AddDays(1);
        var vm = new P4MoKhoaAdvancedVm
        {
            LopHocId = lop.Id, MaLop = lop.MaLop, TenTrinhDo = lop.TrinhDo.TenTrinhDo,
            NgayDoiChieu = today, NgayBuoiTheoLichCuoi = ngayCuoi,
            NgayBatDauSomNhat = earliest, NgayBatDauKhoaMoi = earliest
        };
        if (_testClock.IsLegacyTestMode) vm.LyDoChuaTheMo.Add("Đang bật đồng hồ giả Time Test.");
        if (lop.TrangThai != TrangThaiLopHoc.Active || lop.DeletedAt.HasValue)
            vm.LyDoChuaTheMo.Add("Lớp đã đóng hoặc bị xóa mềm.");
        if (!lop.TrinhDo.LaTrinhDoCuoi)
            vm.LyDoChuaTheMo.Add("Chỉ mở khóa tiếp theo cho trình độ Advanced.");
        if (lop.NgayBatDau > today)
            vm.LyDoChuaTheMo.Add("Lớp chưa đến ngày bắt đầu.");
        if (lop.NgayXacNhanLenTrinhDo.HasValue)
            vm.LyDoChuaTheMo.Add("Lớp đã có xác nhận lên trình độ bất thường.");
        if (!members.Any(m => m.NgayVao <= today && (!m.NgayRa.HasValue || m.NgayRa > today) &&
            hocViens.Any(h => h.Id == m.HocVienId && !h.DeletedAt.HasValue &&
                h.TrangThai == TrangThaiHocVien.Studying)))
            vm.LyDoChuaTheMo.Add("Không có học viên đang học trong lớp hôm nay; cần xử lý P3/P5.");
        if (regular.Any(b => b.TrangThai == TrangThaiBuoiHoc.Locked &&
            b.Ngay.ToDateTime(b.GioBatDau) > now))
            vm.LyDoChuaTheMo.Add("Có buổi đã chốt ở tương lai (Time Test/bất thường).");
        if (regular.Any(b => b.TrangThai == TrangThaiBuoiHoc.Pending))
            vm.LyDoChuaTheMo.Add("Vẫn còn buổi Theo lịch chưa chốt trong khóa cũ.");
        if (kyNangs.Count == 0 || caHocs.Count != kyNangs.Count ||
            caHocs.Select(c => c.KyNangId).Distinct().Count() != kyNangs.Count ||
            kyNangs.Any(k => caHocs.Count(c => c.KyNangId == k.Id) != 1))
            vm.LyDoChuaTheMo.Add("P6 chưa cấu hình đúng một ca cho mỗi kỹ năng.");

        var soBuoiTheoKyNang = new List<int>();
        foreach (var kn in kyNangs)
        {
            var ca = caHocs.FirstOrDefault(c => c.KyNangId == kn.Id);
            var buoiKn = ca == null ? new List<BuoiHoc>() :
                regular.Where(b => b.CaHocId == ca.Id).ToList();
            int locked = buoiKn.Count(b => b.TrangThai == TrangThaiBuoiHoc.Locked &&
                b.Ngay.ToDateTime(b.GioBatDau) <= now);
            soBuoiTheoKyNang.Add(locked);
            // Q13/RV3: khong lay so buoi 15, boi 15 hay can bang giua ky nang
            // lam dieu kien CHAN. Chi can khong con regular pending va khong
            // co locked o tuong lai. Neu so buoi lech, NV xem canh bao.
            if (buoiKn.Count == 0)
                vm.LyDoChuaTheMo.Add($"{kn.TenKyNang}: lớp chưa có buổi Theo lịch nào để kết thúc khóa.");
            if (locked == 0 && buoiKn.Count > 0)
                vm.CanhBaoDoiChieu.Add($"{kn.TenKyNang}: chưa có buổi Theo lịch đã chốt và đã diễn ra; kiểm tra việc hủy/lùi lịch trước khi mở khóa.");
            if (locked > 0 && locked % 15 != 0)
                vm.CanhBaoDoiChieu.Add($"{kn.TenKyNang}: có {locked} buổi đã chốt (không chia hết 15); cần đối chiếu, đây không phải điều kiện chặn Q13.");
            if (ca == null) continue;
            var gv = phanCongs.Where(p => p.KyNangId == kn.Id && p.VaiTro == "teacher" &&
                HieuLuc(p, earliest)).ToList();
            var ta = phanCongs.Where(p => p.KyNangId == kn.Id && p.VaiTro == "assistant" &&
                HieuLuc(p, earliest)).ToList();
            vm.CacCa.Add(new P4AdvancedCaMoKhoaVm
            {
                KyNangId = kn.Id, TenKyNang = kn.TenKyNang, CaHocId = ca.Id,
                Thu = ca.Thu, GioBatDau = ca.GioBatDau, GioKetThuc = ca.GioKetThuc,
                GiangVienId = gv.Count == 1 ? gv[0].GiangVienId : 0,
                TroGiangId = ta.Count == 1 ? ta[0].GiangVienId : null,
                DaChotDaDienRa = locked, DaHuy = buoiKn.Count(b => b.TrangThai == TrangThaiBuoiHoc.Cancelled),
                ChuaChot = buoiKn.Count(b => b.TrangThai == TrangThaiBuoiHoc.Pending),
                GiaoViens = nhanSu.Where(g => g.Loai == LoaiGiangVien.Teacher &&
                    g.KyNangId == kn.Id).Select(g => new P4AdvancedNhanSuVm
                        { Id = g.Id, HoTen = g.HoTen }).ToList(),
                TroGiangs = nhanSu.Where(g => g.Loai == LoaiGiangVien.Assistant &&
                    !g.KyNangId.HasValue).Select(g => new P4AdvancedNhanSuVm
                        { Id = g.Id, HoTen = g.HoTen }).ToList()
            });
        }
        if (soBuoiTheoKyNang.Count > 0 && soBuoiTheoKyNang.Distinct().Count() > 1)
            vm.CanhBaoDoiChieu.Add("Số buổi đã chốt chưa bằng nhau giữa các kỹ năng; đối chiếu khóa/hủy/lùi lịch, nhưng Q13 không dùng điều kiện này để chặn.");
        if (soBuoiTheoKyNang.Count > 0 && soBuoiTheoKyNang.Min() >= 15)
            vm.SoKhoaDaHoanTat = soBuoiTheoKyNang.Min() / 15;

        // Snapshot tinh tu du lieu nghiep vu, khong dung nhat ky lam trang thai.
        var text = new StringBuilder();
        text.Append("P4-BR20-v1|").Append(lop.Id).Append('|').Append(lop.MaLop)
            .Append('|').Append(lop.TrangThai).Append('|').Append(lop.DeletedAt?.ToString("O"))
            .Append('|').Append(lop.TrinhDoId).Append('|').Append(lop.NgayBatDau)
            .Append('|').Append(lop.NgayXacNhanLenTrinhDo).Append('|').Append(today);
        foreach (var kn in kyNangs)
            text.Append("|K:").Append(kn.Id).Append(',').Append(kn.ThuTu);
        foreach (var c in caHocs)
            text.Append("|C:").Append(c.Id).Append(',').Append(c.KyNangId).Append(',')
                .Append(c.Thu).Append(',').Append(c.GioBatDau).Append(',').Append(c.GioKetThuc);
        foreach (var b in buois)
            text.Append("|B:").Append(b.Id).Append(',').Append(b.CaHocId).Append(',')
                .Append(b.Ngay).Append(',').Append(b.GioBatDau).Append(',')
                .Append(b.GioKetThuc).Append(',').Append(b.LoaiBuoi).Append(',')
                .Append(b.TrangThai).Append(',').Append(b.ThoiDiemChot?.ToString("O"))
                .Append(',').Append(b.PhongHocId).Append(',').Append(b.GvDayThayId)
                .Append(',').Append(b.TaDayThayId);
        foreach (var p in phanCongs)
            text.Append("|P:").Append(p.Id).Append(',').Append(p.KyNangId).Append(',')
                .Append(p.GiangVienId).Append(',').Append(p.VaiTro).Append(',')
                .Append(p.NgayBatDau).Append(',').Append(p.NgayKetThuc);
        foreach (var m in members)
            text.Append("|M:").Append(m.Id).Append(',').Append(m.HocVienId)
                .Append(',').Append(m.NgayVao).Append(',').Append(m.NgayRa);
        foreach (var h in hocViens)
            text.Append("|H:").Append(h.Id).Append(',').Append(h.TrangThai)
                .Append(',').Append(h.DeletedAt?.ToString("O"));
        vm.ChuKyDoiChieu = Convert.ToHexString(SHA256.HashData(
            Encoding.UTF8.GetBytes(text.ToString()))).ToLowerInvariant();
        return vm;
    }

    // FR51/BR26: KHONG cap nhat lich ranh; chi phat canh bao va yeu cau
    // NV xem truoc + xac nhan. Trung nguoi day, sai chuyen mon, ngay ngung
    // day va lich lop van la hard-block rieng o MoKhoaAsync.
    private async Task<List<string>> TinhCanhBaoAsync(
        P4MoKhoaAdvancedVm input, P4MoKhoaAdvancedVm doiChieu)
    {
        var warnings = new List<string>(doiChieu.CanhBaoDoiChieu);
        var nguoiIds = input.CacCa.Select(c => c.GiangVienId)
            .Concat(input.CacCa.Where(c => c.TroGiangId.HasValue)
                .Select(c => c.TroGiangId!.Value))
            .Where(id => id > 0).Distinct().ToArray();
        var nguoi = await _db.GiangViens.AsNoTracking()
            .Where(g => nguoiIds.Contains(g.Id))
            .ToDictionaryAsync(g => g.Id);
        var ranhGv = await _db.LichRanhGiangViens.AsNoTracking()
            .Where(r => nguoiIds.Contains(r.GiangVienId)).ToListAsync();

        // Canh bao HV chi khi THUC SU doi thu/khung gio ca mau.
        // Kiểm tra HV tiếp tục là thành viên tại ít nhất một trong 15 buổi mới.
        var changed = input.CacCa.Where(c => doiChieu.CacCa.Any(old =>
            old.KyNangId == c.KyNangId &&
            (old.Thu != c.Thu || old.GioBatDau != c.GioBatDau ||
             old.GioKetThuc != c.GioKetThuc))).ToList();
        var students = new List<ThanhVienLop>();
        var ranhHv = new List<LichRanhHocVien>();
        if (changed.Count > 0)
        {
            var maxEnd = input.NgayBatDauKhoaMoi.AddDays(104);
            students = await _db.ThanhVienLops.AsNoTracking()
                .Include(m => m.HocVien)
                .Where(m => m.LopHocId == input.LopHocId &&
                    m.NgayVao <= maxEnd &&
                    (!m.NgayRa.HasValue || m.NgayRa > input.NgayBatDauKhoaMoi) &&
                    m.HocVien.TrangThai == TrangThaiHocVien.Studying &&
                    !m.HocVien.DeletedAt.HasValue)
                .OrderBy(m => m.HocVien.MaHocVien).ToListAsync();
            var hvIds = students.Select(m => m.HocVienId).Distinct().ToArray();
            ranhHv = await _db.LichRanhHocViens.AsNoTracking()
                .Where(r => hvIds.Contains(r.HocVienId)).ToListAsync();
        }

        foreach (var choice in input.CacCa.OrderBy(c => c.KyNangId))
        {
            var ca = doiChieu.CacCa.Single(c => c.KyNangId == choice.KyNangId);
            foreach (var (id, role) in new (long?, string)[]
                { (choice.GiangVienId, "GV"), (choice.TroGiangId, "TA") })
            {
                if (!id.HasValue) continue;
                if (!ranhGv.Any(r => r.GiangVienId == id.Value && r.Thu == choice.Thu &&
                    r.GioBatDau <= choice.GioBatDau && r.GioKetThuc >= choice.GioKetThuc))
                {
                    var name = nguoi.TryGetValue(id.Value, out var person)
                        ? person.HoTen : $"ID {id.Value}";
                    warnings.Add($"{role} {name} – {ca.TenKyNang}: thứ {choice.Thu}, " +
                        $"{choice.GioBatDau:HH:mm}–{choice.GioKetThuc:HH:mm} ngoài lịch rảnh đã lưu (FR51). " +
                        "Có thể xác nhận sau khi đối chiếu, nhưng trùng giờ vẫn bị chặn.");
                }
            }
            if (!changed.Any(c => c.KyNangId == choice.KyNangId)) continue;
            var first = input.NgayBatDauKhoaMoi;
            while (LayThu(first) != choice.Thu) first = first.AddDays(1);
            foreach (var m in students)
            {
                var anySession = Enumerable.Range(0, 15).Any(i =>
                {
                    var day = first.AddDays(i * 7);
                    return m.NgayVao <= day && (!m.NgayRa.HasValue || m.NgayRa > day);
                });
                if (!anySession) continue;
                if (!ranhHv.Any(r => r.HocVienId == m.HocVienId &&
                    r.Thu == choice.Thu && r.GioBatDau <= choice.GioBatDau &&
                    r.GioKetThuc >= choice.GioKetThuc))
                    warnings.Add($"HV {m.HocVien.MaHocVien} – {m.HocVien.HoTen}: lịch rảnh không phủ " +
                        $"ca {ca.TenKyNang} mới (thứ {choice.Thu}, " +
                        $"{choice.GioBatDau:HH:mm}–{choice.GioKetThuc:HH:mm}); " +
                        "cần hỏi lại học viên/cập nhật lịch hoặc xem xét P5. CHỈ CẢNH BÁO.");
            }
        }
        return warnings.Distinct(StringComparer.Ordinal).ToList();
    }

    private static string ChuKyCanhBao(P4MoKhoaAdvancedVm input, IReadOnlyList<string> warnings)
    {
        var text = new StringBuilder("P4-BR20-PREVIEW-v1.1|");
        text.Append(input.LopHocId).Append('|').Append(input.ChuKyDoiChieu)
            .Append('|').Append(input.NgayBatDauKhoaMoi);
        foreach (var c in input.CacCa.OrderBy(c => c.KyNangId))
            text.Append("|CA:").Append(c.KyNangId).Append(',').Append(c.Thu)
                .Append(',').Append(c.GioBatDau.ToString("HH:mm", CultureInfo.InvariantCulture))
                .Append(',').Append(c.GioKetThuc.ToString("HH:mm", CultureInfo.InvariantCulture))
                .Append(',').Append(c.GiangVienId).Append(',').Append(c.TroGiangId);
        foreach (var w in warnings) text.Append("|W:").Append(w);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text.ToString())))
            .ToLowerInvariant();
    }

    // POST xem truoc KHONG ghi DB, dung de render canh bao va su ly preview.
    public async Task<(P4MoKhoaAdvancedVm? Form, string? Loi)> XemTruocAsync(
        P4MoKhoaAdvancedVm input)
    {
        if (_testClock.IsLegacyTestMode) return (null, "Đang bật Time Test, không thể đối chiếu BR20.");
        var current = await LayFormAsync(input.LopHocId);
        if (current == null) return (null, "Không tìm thấy lớp.");
        if (!current.DuDieuKien) return (null, "Lớp chưa đủ điều kiện BR20; xem lại trang chi tiết.");
        if (!string.Equals(current.ChuKyDoiChieu, input.ChuKyDoiChieu,
                StringComparison.OrdinalIgnoreCase) || current.NgayDoiChieu != HomNay())
            return (null, "Dữ liệu lớp đã thay đổi; cần tải lại trang rồi xem trước.");
        if (input.NgayBatDauKhoaMoi < current.NgayBatDauSomNhat)
            return (null, "Ngày mở khóa phải sau ngày sớm nhất được phép.");
        if (input.CacCa == null || input.CacCa.Count != current.CacCa.Count ||
            input.CacCa.Select(c => c.KyNangId).Distinct().Count() != current.CacCa.Count ||
            current.CacCa.Any(c => input.CacCa.Count(x => x.KyNangId == c.KyNangId) != 1) ||
            input.CacCa.Any(c => c.Thu is < 2 or > 8 ||
                c.GioKetThuc <= c.GioBatDau || c.GiangVienId <= 0 ||
                c.GiangVienId == c.TroGiangId ||
                (c.TroGiangId.HasValue && c.TroGiangId <= 0)))
            return (null, "Ca/giờ/GV/TA không hợp lệ; kiểm tra lại lựa chọn.");
        var warnings = await TinhCanhBaoAsync(input, current);
        foreach (var row in current.CacCa)
        {
            var choice = input.CacCa.Single(c => c.KyNangId == row.KyNangId);
            row.Thu = choice.Thu;
            row.GioBatDau = choice.GioBatDau;
            row.GioKetThuc = choice.GioKetThuc;
            row.GiangVienId = choice.GiangVienId;
            row.TroGiangId = choice.TroGiangId;
        }
        current.NgayBatDauKhoaMoi = input.NgayBatDauKhoaMoi;
        current.DaHoanTatChotDanhSach = input.DaHoanTatChotDanhSach;
        current.DaKiemTraGiangVienVaLich = input.DaKiemTraGiangVienVaLich;
        current.CanhBaoCanXacNhan = warnings;
        current.ChuKyCanhBao = ChuKyCanhBao(input, warnings);
        current.DaXemTruocCanhBao = true;
        current.DaXacNhanCanhBao = false; // phai tick SAU khi nhin canh bao moi
        return (current, null);
    }

    public async Task<P4KetQua> MoKhoaAsync(P4MoKhoaAdvancedVm input, long actorId)
    {
        if (_testClock.IsLegacyTestMode)
            return P4KetQua.Loi("Không mở khóa Advanced khi bật giờ giả Time Test.");
        if (input.LopHocId <= 0 || input.ChuKyDoiChieu?.Length != 64 ||
            !input.DaHoanTatChotDanhSach || !input.DaKiemTraGiangVienVaLich ||
            input.CacCa == null || input.CacCa.Count == 0)
            return P4KetQua.Loi("Chưa xác nhận chốt danh sách, kiểm lịch hoặc thông tin biểu mẫu không hợp lệ.");

        try
        {
            await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            // Same global order as UC4/P5; also block concurrent P6 creation,
            // then acquire class lock shared with P1/P5/P4.
            await KhoaAsync("AmericanStudy_UC4_DieuHanh_Lich");
            await KhoaAsync("AmericanStudy_UC3_TaoLop");
            await KhoaAsync($"p1:lop:{input.LopHocId}");
            if (!await NhanVienHopLeAsync(actorId))
                return P4KetQua.Loi("Nhân viên không còn hoạt động hoặc đã mất quyền.");
            var now = LucNay();
            var today = DateOnly.FromDateTime(now);
            var checkedVm = await LayFormAsync(input.LopHocId);
            if (checkedVm == null || checkedVm.NgayDoiChieu != today ||
                !string.Equals(checkedVm.ChuKyDoiChieu, input.ChuKyDoiChieu,
                    StringComparison.OrdinalIgnoreCase))
                return P4KetQua.Loi("Dữ liệu lớp/giảng viên/buổi học đã thay đổi. Tải lại trang.");
            if (!checkedVm.DuDieuKien || _testClock.IsLegacyTestMode)
                return P4KetQua.Loi("Lớp chưa đủ điều kiện BR20; xem lý do trên trang đối chiếu.");
            if (input.NgayBatDauKhoaMoi < checkedVm.NgayBatDauSomNhat)
                return P4KetQua.Loi("Ngày bắt đầu khóa mới phải sau buổi theo lịch cuối cùng và sau hôm nay.");
            // Students continuing into the next course must still be members
            // when that course begins (not merely at form-review time).
            if (!await _db.ThanhVienLops.AsNoTracking().AnyAsync(m =>
                m.LopHocId == input.LopHocId &&
                m.NgayVao <= input.NgayBatDauKhoaMoi &&
                (!m.NgayRa.HasValue || m.NgayRa > input.NgayBatDauKhoaMoi) &&
                m.HocVien.TrangThai == TrangThaiHocVien.Studying &&
                !m.HocVien.DeletedAt.HasValue))
                return P4KetQua.Loi("Không còn học viên đang học vào ngày bắt đầu khóa mới; đối chiếu P3/P5.");
            if (input.CacCa.Count != checkedVm.CacCa.Count ||
                input.CacCa.Select(c => c.KyNangId).Distinct().Count() != checkedVm.CacCa.Count ||
                checkedVm.CacCa.Any(c => input.CacCa.Count(x => x.KyNangId == c.KyNangId) != 1))
                return P4KetQua.Loi("Phải nhập đúng một ca cho mỗi kỹ năng của lớp.");

            var lop = await _db.LopHocs.Include(l => l.TrinhDo)
                .SingleAsync(l => l.Id == input.LopHocId);
            var trackedCa = await _db.CaHocs
                .Where(c => c.LopHocId == lop.Id).OrderBy(c => c.Id).ToListAsync();
            var assignments = await _db.PhanCongGiangDays
                .Where(p => p.LopHocId == lop.Id).OrderBy(p => p.Id).ToListAsync();
            var plans = new List<LichMoi>();
            var allEndDates = new Dictionary<long, DateOnly>();
            foreach (var choice in input.CacCa)
            {
                var ca = trackedCa.Single(c => c.KyNangId == choice.KyNangId);
                if (choice.Thu is < 2 or > 8 || choice.GioKetThuc <= choice.GioBatDau ||
                    choice.GiangVienId <= 0 || choice.TroGiangId == choice.GiangVienId ||
                    (choice.TroGiangId.HasValue && choice.TroGiangId <= 0))
                    return P4KetQua.Loi("Ngày trong tuần, giờ học hoặc giảng viên không hợp lệ.");
                var date = input.NgayBatDauKhoaMoi;
                while (LayThu(date) != choice.Thu) date = date.AddDays(1);
                for (int n = 0; n < 15; n++)
                {
                    plans.Add(new LichMoi(choice.KyNangId, ca.Id,
                        date, choice.GioBatDau, choice.GioKetThuc,
                        choice.GiangVienId, choice.TroGiangId));
                    if (n != 14) date = date.AddDays(7);
                }
                allEndDates[choice.KyNangId] = date;
            }
            // Do not accept overlapping timetable rows in the same class,
            // regardless of which teacher is selected.
            foreach (var g in plans.GroupBy(p => p.Ngay))
            {
                var sorted = g.OrderBy(p => p.BatDau).ToList();
                for (int i = 1; i < sorted.Count; i++)
                    if (sorted[i].BatDau < sorted[i - 1].KetThuc)
                        return P4KetQua.Loi("Hai kỹ năng trong cùng lớp bị trùng ngày/giờ.");
            }

            var minDay = plans.Min(p => p.Ngay);
            var maxDay = plans.Max(p => p.Ngay);
            if (!await _db.ThanhVienLops.AsNoTracking().AnyAsync(m =>
                m.LopHocId == input.LopHocId && m.NgayVao <= minDay &&
                (!m.NgayRa.HasValue || m.NgayRa > minDay) &&
                m.HocVien.TrangThai == TrangThaiHocVien.Studying &&
                !m.HocVien.DeletedAt.HasValue))
                return P4KetQua.Loi("Không còn học viên đang học tại buổi đầu khóa mới; cần đối chiếu P3/P5.");
            var idsStaff = plans.Select(p => p.Gv)
                .Concat(plans.Where(p => p.Ta.HasValue).Select(p => p.Ta!.Value))
                .Distinct().ToArray();
            var people = await _db.GiangViens.AsNoTracking()
                .Where(g => idsStaff.Contains(g.Id)).ToDictionaryAsync(g => g.Id);
            foreach (var choice in input.CacCa)
            {
                var endDate = allEndDates[choice.KyNangId];
                if (!people.TryGetValue(choice.GiangVienId, out var teacher) ||
                    teacher.DeletedAt.HasValue || teacher.Loai != LoaiGiangVien.Teacher ||
                    teacher.KyNangId != choice.KyNangId ||
                    (teacher.NgayNgungDay.HasValue && teacher.NgayNgungDay.Value <= endDate))
                    return P4KetQua.Loi("Giảng viên không hợp lệ, sai chuyên môn hoặc ngừng dạy trước khóa mới.");
                if (choice.TroGiangId.HasValue &&
                    (!people.TryGetValue(choice.TroGiangId.Value, out var ta) ||
                     ta.DeletedAt.HasValue || ta.Loai != LoaiGiangVien.Assistant ||
                     ta.KyNangId.HasValue ||
                     (ta.NgayNgungDay.HasValue && ta.NgayNgungDay.Value <= endDate)))
                    return P4KetQua.Loi("Trợ giảng không hợp lệ hoặc ngừng hỗ trợ trước khóa mới.");
                // Do not silently overwrite already-planned future assignments.
                if (assignments.Any(p => p.KyNangId == choice.KyNangId &&
                    (p.VaiTro == "teacher" || p.VaiTro == "assistant") &&
                    p.NgayBatDau > input.NgayBatDauKhoaMoi))
                    return P4KetQua.Loi("Có phân công tương lai đã tồn tại; cần rà soát UC8/P6 trước khi mở khóa.");
                foreach (var role in new[] { "teacher", "assistant" })
                {
                    var effective = assignments.Where(p => p.KyNangId == choice.KyNangId &&
                        p.VaiTro == role && HieuLuc(p, input.NgayBatDauKhoaMoi)).ToList();
                    if (effective.Count > 1)
                        return P4KetQua.Loi("Có phân công giáo viên/trợ giảng chồng khoảng ngày.");
                    if (effective.Count == 1 && effective[0].NgayBatDau >= input.NgayBatDauKhoaMoi &&
                        (role == "teacher" ? effective[0].GiangVienId != choice.GiangVienId :
                            effective[0].GiangVienId != choice.TroGiangId))
                        return P4KetQua.Loi("Không thể sửa phân công ngay tại ngày bắt đầu của chính phân công đó.");
                }
            }

            // Cross-class conflict uses ACTUAL teachers/assistants on each real session,
            // including substitutes; cancelled sessions free their timeslot.
            var existing = await _db.BuoiHocs.AsNoTracking().Include(b => b.CaGoc)
                .Where(b => b.Ngay >= minDay && b.Ngay <= maxDay &&
                    b.TrangThai != TrangThaiBuoiHoc.Cancelled).ToListAsync();
            // Business guard: do not put two sessions of the same ca on one date,
            // even if their time ranges do not overlap (prevents unclear numbering).
            if (plans.Any(p => existing.Any(b => b.CaHocId == p.CaHocId && b.Ngay == p.Ngay)))
                return P4KetQua.Loi("Ca đã có buổi trong ngày dự kiến; chọn ngày/ca khác.");
            var classIds = existing.Select(b => b.CaGoc.LopHocId).Distinct().ToArray();
            var assigned = await _db.PhanCongGiangDays.AsNoTracking()
                .Where(p => classIds.Contains(p.LopHocId)).ToListAsync();
            foreach (var p in plans)
            {
                foreach (var old in existing.Where(b => b.Ngay == p.Ngay &&
                    ChoiGio(b.GioBatDau, b.GioKetThuc, p.BatDau, p.KetThuc)))
                {
                    if (old.CaGoc.LopHocId == lop.Id)
                        return P4KetQua.Loi("Trùng một buổi hiện có trong chính lớp Advanced (kể cả buổi bổ sung).");
                    var ass = assigned.Where(a => a.LopHocId == old.CaGoc.LopHocId &&
                        a.KyNangId == old.CaGoc.KyNangId && a.VaiTro == "teacher" &&
                        HieuLuc(a, old.Ngay)).ToList();
                    var tas = assigned.Where(a => a.LopHocId == old.CaGoc.LopHocId &&
                        a.KyNangId == old.CaGoc.KyNangId && a.VaiTro == "assistant" &&
                        HieuLuc(a, old.Ngay)).ToList();
                    if (ass.Count > 1 || tas.Count > 1 ||
                        (ass.Count == 0 && !old.GvDayThayId.HasValue))
                        return P4KetQua.Loi("Lịch lớp khác thiếu/trùng phân công; cần rà soát trước khi xác nhận.");
                    long? actualGv = old.GvDayThayId ?? ass.FirstOrDefault()?.GiangVienId;
                    long? actualTa = old.TaDayThayId ?? tas.FirstOrDefault()?.GiangVienId;
                    if (actualGv == p.Gv || actualTa == p.Gv ||
                        (p.Ta.HasValue && (actualGv == p.Ta || actualTa == p.Ta)))
                        return P4KetQua.Loi("Trùng lịch GV/TA thực tế với lớp khác; đổi ca hoặc chọn người khác.");
                }
            }
            // Also ensure one person does not teach/support two NEW skills simultaneously.
            foreach (var g in plans.GroupBy(p => p.Ngay))
            {
                var rows = g.ToList();
                for (int i = 0; i < rows.Count; i++)
                    for (int j = i + 1; j < rows.Count; j++)
                        if (ChoiGio(rows[i].BatDau, rows[i].KetThuc,
                                rows[j].BatDau, rows[j].KetThuc) &&
                            (rows[i].Gv == rows[j].Gv || rows[i].Gv == rows[j].Ta ||
                             rows[i].Ta == rows[j].Gv ||
                             (rows[i].Ta.HasValue && rows[i].Ta == rows[j].Ta)))
                            return P4KetQua.Loi("GV/TA bị trùng giữa các ca mới.");
            }

            // Luon tinh lai canh bao trong transaction. Chu ky preview bao gom
            // ca/GV/ngay da chon + danh sach canh bao hien tai. Neu staff sua
            // form, lich ranh thay doi, hoac chua xem truoc: KHONG GHI.
            var canhBao = await TinhCanhBaoAsync(input, checkedVm);
            var currentPreview = ChuKyCanhBao(input, canhBao);
            if (!string.Equals(input.ChuKyCanhBao, currentPreview,
                    StringComparison.OrdinalIgnoreCase))
                return P4KetQua.Loi("Phải xem trước lại các cảnh báo với ngày/ca/GV hiện tại trước khi xác nhận.");
            if (canhBao.Count > 0 && !input.DaXacNhanCanhBao)
                return P4KetQua.Loi("Có cảnh báo lịch rảnh/tiến độ. Cần tích xác nhận sau khi xem trước.");

            // All checks passed: update only the *template* for FUTURE sessions,
            // and close/reopen assignments by effective date. Old session rows untouched.
            var utc = _testClock.BusinessNowUtc;
            var phanCongMoi = new List<PhanCongGiangDay>();
            foreach (var choice in input.CacCa)
            {
                var ca = trackedCa.Single(c => c.KyNangId == choice.KyNangId);
                ca.Thu = choice.Thu;
                ca.GioBatDau = choice.GioBatDau;
                ca.GioKetThuc = choice.GioKetThuc;
                ca.UpdatedAt = utc;
                foreach (var role in new[] { "teacher", "assistant" })
                {
                    long? selected = role == "teacher" ? choice.GiangVienId : choice.TroGiangId;
                    var current = assignments.SingleOrDefault(p =>
                        p.KyNangId == choice.KyNangId && p.VaiTro == role &&
                        HieuLuc(p, input.NgayBatDauKhoaMoi));
                    if (current != null && current.GiangVienId == selected &&
                        (!current.NgayKetThuc.HasValue ||
                         current.NgayKetThuc.Value >= allEndDates[choice.KyNangId]))
                        continue;
                    if (current != null)
                    {
                        if (current.NgayBatDau >= input.NgayBatDauKhoaMoi)
                            return P4KetQua.Loi("Phân công không thể kết thúc trước ngày bắt đầu; rà soát lịch.");
                        current.NgayKetThuc = input.NgayBatDauKhoaMoi.AddDays(-1);
                        current.UpdatedAt = utc;
                    }
                    if (selected.HasValue)
                        phanCongMoi.Add(new PhanCongGiangDay
                        {
                            LopHocId = lop.Id, KyNangId = choice.KyNangId,
                            GiangVienId = selected.Value, VaiTro = role,
                            NgayBatDau = input.NgayBatDauKhoaMoi,
                            CreatedAt = utc, UpdatedAt = utc
                        });
                }
            }
            // The DB has a FILTERED UNIQUE index for assignments with NULL
            // end date. Close old open assignments FIRST within this transaction,
            // otherwise EF may INSERT the new NULL-ended row before UPDATE.
            await _db.SaveChangesAsync();
            _db.PhanCongGiangDays.AddRange(phanCongMoi);
            foreach (var b in plans)
                _db.BuoiHocs.Add(new BuoiHoc
                {
                    CaHocId = b.CaHocId, BaiHocId = null, PhongHocId = null,
                    GvDayThayId = null, TaDayThayId = null,
                    Ngay = b.Ngay, GioBatDau = b.BatDau, GioKetThuc = b.KetThuc,
                    LoaiBuoi = LoaiBuoiHoc.Regular, TrangThai = TrangThaiBuoiHoc.Pending,
                    HocOnlineThay = false, CreatedAt = utc, UpdatedAt = utc
                });
            lop.UpdatedAt = utc;
            _db.NhatKyThaoTacs.Add(new NhatKyThaoTac
            {
                NguoiThucHienId = actorId,
                HanhDong = "P4 - Mở khóa Advanced tiếp theo (BR20)",
                DoiTuong = "lop_hoc", MaDoiTuong = lop.Id.ToString(CultureInfo.InvariantCulture),
                ThoiDiem = now,
                ChiTiet = JsonSerializer.Serialize(new
                {
                    lopHocId = lop.Id, lop.MaLop,
                    // Chi so tham khao theo nhom 15, khong phai trang thai
                    // nghiep vu hay dieu kien xac nhan (Q13).
                    khoaDaHoanTatUocTinh = checkedVm.SoKhoaDaHoanTat,
                    khoaMoiUocTinh = checkedVm.SoKhoaDaHoanTat + 1,
                    ngayDuKienBatDau = input.NgayBatDauKhoaMoi,
                    soKyNang = input.CacCa.Count, soBuoiMoi = plans.Count,
                    moiKyNang15Buoi = true, giuNguyenLop = true,
                    khongDoiTrinhDoHocVien = true,
                    daHoanTatChotDanhSach = input.DaHoanTatChotDanhSach,
                    daXemTruocCanhBao = true,
                    daXacNhanCanhBao = input.DaXacNhanCanhBao,
                    canhBaoDaDoiChieu = canhBao,
                    lichTheoKyNang = input.CacCa.Select(c => new
                    {
                        c.KyNangId, c.Thu, c.GioBatDau, c.GioKetThuc,
                        c.GiangVienId, c.TroGiangId,
                        ngayBuoiCuoiMoi = allEndDates[c.KyNangId]
                    }).ToArray()
                })
            });
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return P4KetQua.Dat($"Đã mở khóa Advanced tiếp theo cho lớp {lop.MaLop}: " +
                $"sinh {plans.Count} buổi ({input.CacCa.Count} kỹ năng × 15). " +
                "Lớp và học viên giữ nguyên. Buổi Offline cần lễ tân xếp phòng theo P6.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "BR20 mo khoa Advanced that bai lop {LopHocId}", input.LopHocId);
            return P4KetQua.Loi("Không thể mở khóa Advanced. Giao dịch đã hủy; tải lại trang và kiểm tra lịch, phân công.");
        }
    }
}
