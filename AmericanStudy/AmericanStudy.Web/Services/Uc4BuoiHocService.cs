using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using AmericanStudy.Web.Data;
using AmericanStudy.Web.Models.Entities;
using AmericanStudy.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace AmericanStudy.Web.Services;

public sealed record Uc4KetQua(bool ThanhCong, string ThongBao)
{
    public static Uc4KetQua Dat(string msg) => new(true, msg);
    public static Uc4KetQua Loi(string msg) => new(false, msg);
}

// BR03, BR04, BR09, BR13, BR14, BR17, BR18, BR26.
// Dot 1 KHONG lam hoc bu/dy thay/huy/lui/sua sau chot: cac ham ghi chi tac dong buoi pending.
// Clock la TimeProvider de test bang fake clock trong test harness (khong doi dong ho SQL).
public sealed partial class Uc4BuoiHocService
{
    private readonly AmericanStudyDbContext _db;
    private readonly TimeProvider _clock;
    private readonly TimeProvider _businessClock;
    private static readonly TimeZoneInfo MuiGioVN = TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");

    public Uc4BuoiHocService(AmericanStudyDbContext db, TrainingTestClock testClock)
    {
        _db = db;
        _clock = testClock.Provider;
        _businessClock = testClock.BusinessProvider;
    }

    private DateTime LucNayVN() => TimeZoneInfo.ConvertTime(_clock.GetUtcNow(), MuiGioVN).DateTime;
    public DateOnly HomNayVN() => DateOnly.FromDateTime(LucNayVN());
    private bool DaBatDau(BuoiHoc b) => LucNayVN() >= b.Ngay.ToDateTime(b.GioBatDau);
    private bool DaKetThuc(BuoiHoc b) => LucNayVN() >= b.Ngay.ToDateTime(b.GioKetThuc);

    private static bool DangDay(GiangVien? gv, DateOnly ngay) =>
        gv != null && gv.DeletedAt == null &&
        (!gv.NgayNgungDay.HasValue || ngay < gv.NgayNgungDay.Value);

    private IQueryable<BuoiHoc> BuoiCoQuanHe() => _db.BuoiHocs
        .Include(b => b.BaiHoc)
        .Include(b => b.CaGoc).ThenInclude(c => c.KyNang)
        .Include(b => b.CaGoc).ThenInclude(c => c.LopHoc).ThenInclude(l => l.TrinhDo).ThenInclude(t => t.ChuongTrinh)
        .Include(b => b.CaGoc).ThenInclude(c => c.LopHoc).ThenInclude(l => l.HinhThucLoaiLop);

    private async Task<BuoiHoc?> LayBuoiAsync(long buoiId, bool theoDoi = false)
    {
        var q = BuoiCoQuanHe();
        if (!theoDoi) q = q.AsNoTracking();
        return await q.SingleOrDefaultAsync(x => x.Id == buoiId);
    }

    private sealed record NguoiThucTe(long? GvId, long? TaId, string Gv, string Ta);

    private async Task<NguoiThucTe> LayNguoiDayThucTeAsync(BuoiHoc b)
    {
        var ds = await _db.PhanCongGiangDays.AsNoTracking()
            .Include(p => p.GiangVien)
            .Where(p => p.LopHocId == b.CaGoc.LopHocId && p.KyNangId == b.CaGoc.KyNangId &&
                p.NgayBatDau <= b.Ngay && (!p.NgayKetThuc.HasValue || p.NgayKetThuc.Value >= b.Ngay))
            .ToListAsync();
        var gvChinh = ds.FirstOrDefault(p => p.VaiTro == "teacher")?.GiangVien;
        var taChinh = ds.FirstOrDefault(p => p.VaiTro == "assistant")?.GiangVien;
        var gvThay = b.GvDayThayId.HasValue
            ? await _db.GiangViens.AsNoTracking().SingleOrDefaultAsync(g => g.Id == b.GvDayThayId.Value)
            : null;
        var taThay = b.TaDayThayId.HasValue
            ? await _db.GiangViens.AsNoTracking().SingleOrDefaultAsync(g => g.Id == b.TaDayThayId.Value)
            : null;
        // Day thay uu tien hon phan cong. Nguoi ngung day khong duoc phep nhap.
        var gv = b.GvDayThayId.HasValue ? gvThay : gvChinh;
        var ta = b.TaDayThayId.HasValue ? taThay : taChinh;
        if (gv?.Loai != LoaiGiangVien.Teacher || gv.KyNangId != b.CaGoc.KyNangId || !DangDay(gv, b.Ngay)) gv = null;
        if (ta?.Loai != LoaiGiangVien.Assistant || !DangDay(ta, b.Ngay)) ta = null;
        return new(gv?.Id, ta?.Id, gv?.HoTen ?? "Chưa có GV thực tế hợp lệ", ta?.HoTen ?? "Không có TA");
    }

    // BR17: duy nhat mot nguoi ghi nhan buoi: TA thuc te neu co, nguoc lai GV thuc te.
    // Quyen doc lap: NV Dao Tao duoc nhap thay va chot neu du dieu kien tuong ung.
    private Uc4QuyenBuoiVm TinhQuyenBuoi(BuoiHoc b, NguoiThucTe actual,
        bool laStaff, long? giangVienId)
    {
        bool laGvTa = giangVienId.HasValue &&
            (actual.GvId == giangVienId || actual.TaId == giangVienId);
        bool laNguoiGhiNhan = giangVienId.HasValue &&
            (actual.TaId.HasValue ? actual.TaId == giangVienId
                                  : actual.GvId.HasValue && actual.GvId == giangVienId);
        bool choGhi = b.TrangThai == TrangThaiBuoiHoc.Pending;
        return new Uc4QuyenBuoiVm
        {
            DuocXem = laStaff || laGvTa,
            DuocGhiNhan = !laStaff && laNguoiGhiNhan && choGhi && DaBatDau(b),
            DuocNhapThay = laStaff && choGhi && DaBatDau(b),
            DuocChot = laStaff && choGhi && DaKetThuc(b),
            DuocSuaSauChot = laStaff && b.TrangThai == TrangThaiBuoiHoc.Locked
        };
    }

    // Dung lai o FR53, trang chu va danh sach; caller da xac thuc theo User claims.
    // Khong dung ham doc nay de cap quyen POST: phai doi chieu role/user trong giao dich.
    public async Task<Uc4QuyenBuoiVm?> LayQuyenBuoiAsync(long buoiId,
        bool laStaff, long? giangVienId)
    {
        var buoi = await LayBuoiAsync(buoiId);
        if (buoi == null) return null;
        var actual = await LayNguoiDayThucTeAsync(buoi);
        return TinhQuyenBuoi(buoi, actual, laStaff, giangVienId);
    }

    private async Task<bool> TaiKhoanCoRoleAsync(long taiKhoanId, string role)
    {
        return await (from u in _db.Users.AsNoTracking()
            join ur in _db.UserRoles.AsNoTracking() on u.Id equals ur.UserId
            join r in _db.Roles.AsNoTracking() on ur.RoleId equals r.Id
            where u.Id == taiKhoanId && u.TrangThai == TrangThaiTaiKhoan.Active && r.Name == role
            select u.Id).AnyAsync();
    }

    private async Task<bool> TaiKhoanGiangVienHopLeAsync(long taiKhoanId, long giangVienId)
    {
        return await TaiKhoanCoRoleAsync(taiKhoanId, "teacher") &&
            await _db.GiangViens.AsNoTracking().AnyAsync(g => g.Id == giangVienId &&
                g.TaiKhoanId == taiKhoanId && g.DeletedAt == null);
    }

    // UC6 FR36: expose the SAME session-level actual-teacher resolver used by UC4.
    // Read-only; replaces neither assignment nor attendance.
    public async Task<(long? Id, string Name)> LayGvThucTeBaoCaoAsync(long buoiId)
    {
        var buoi = await LayBuoiAsync(buoiId);
        if (buoi == null) return (null, "Không có buổi");
        var actual = await LayNguoiDayThucTeAsync(buoi);
        return (actual.GvId, actual.Gv);
    }

    // UC6 v1.2: same UC4 resolver for GV AND TA; no duplicate teacher rules.
    public async Task<(long? GvId, string TenGv, long? TaId, string TenTa)> LayNguoiDayThucTeBaoCaoAsync(long buoiId)
    {
        var buoi = await LayBuoiAsync(buoiId);
        if (buoi == null) return (null, "Chưa có GV", null, "Không có TA");
        var actual = await LayNguoiDayThucTeAsync(buoi);
        return (actual.GvId, actual.Gv, actual.TaId, actual.Ta);
    }

    private static Uc4BuoiItemVm HienThi(BuoiHoc b, NguoiThucTe nguoi, Uc4QuyenBuoiVm quyen, bool daKetThuc)
    {
        return new Uc4BuoiItemVm
        {
            Id = b.Id, LopHocId = b.CaGoc.LopHocId, KyNangId = b.CaGoc.KyNangId,
            MaLop = b.CaGoc.LopHoc.MaLop,
            ChuongTrinh = b.CaGoc.LopHoc.TrinhDo.ChuongTrinh.TenChuongTrinh,
            TrinhDo = b.CaGoc.LopHoc.TrinhDo.TenTrinhDo,
            KyNang = b.CaGoc.KyNang.TenKyNang,
            BaiHoc = b.BaiHoc?.TenBai,
            LoaiBuoi = b.LoaiBuoi, TrangThai = b.TrangThai, Ngay = b.Ngay,
            GioBatDau = b.GioBatDau, GioKetThuc = b.GioKetThuc,
            TenGvThucTe = nguoi.Gv, TenTaThucTe = nguoi.Ta,
            DuocDiemDanh = quyen.DuocGhiNhan,
            Quyen = quyen,
            DaQuaGioKetThuc = daKetThuc
        };
    }

    public async Task<Uc4DanhSachVm> DanhSachAsync(bool laStaff, long? giangVienId, DateOnly tu, DateOnly den)
    {
        // Loc theo phan cong/day thay ngay trong SQL, TRUOC Take(350).
        // Bo buoc nay co the cat mat buoi cua GV khi nhieu lop cung hoc.
        var query = BuoiCoQuanHe().AsNoTracking()
            .Where(b => b.Ngay >= tu && b.Ngay <= den);
        var vm = new Uc4DanhSachVm { LaStaff = laStaff, TuNgay = tu, DenNgay = den };
        if (!laStaff)
        {
            if (!giangVienId.HasValue) return vm;
            var gvId = giangVienId.Value;
            query = query.Where(b =>
                b.GvDayThayId == gvId || b.TaDayThayId == gvId ||
                _db.PhanCongGiangDays.Any(p =>
                    p.GiangVienId == gvId &&
                    p.LopHocId == b.CaGoc.LopHocId &&
                    p.KyNangId == b.CaGoc.KyNangId &&
                    p.NgayBatDau <= b.Ngay &&
                    (!p.NgayKetThuc.HasValue || p.NgayKetThuc.Value >= b.Ngay) &&
                    ((p.VaiTro == "teacher" && b.GvDayThayId == null) ||
                     (p.VaiTro == "assistant" && b.TaDayThayId == null))));
        }
        var buois = await query
            .OrderBy(b => b.Ngay).ThenBy(b => b.GioBatDau).ThenBy(b => b.Id)
            .Take(350).ToListAsync();
        foreach (var b in buois)
        {
            var nguoi = await LayNguoiDayThucTeAsync(b);
            var quyen = TinhQuyenBuoi(b, nguoi, laStaff, giangVienId);
            if (!quyen.DuocXem) continue;
            vm.BuoiHocs.Add(HienThi(b, nguoi, quyen, DaKetThuc(b)));
        }
        return vm;
    }

    private static bool HopDongChoLopChinh(HopDong h, BuoiHoc b) =>
        h.ChuongTrinhId == b.CaGoc.LopHoc.TrinhDo.ChuongTrinhId &&
        h.HinhThucLoaiLopId == b.CaGoc.LopHoc.HinhThucLoaiLopId;

    // BR04: Khoang thanh vien lop ngay_vao <= D < ngay_ra.
    // Hoc vien khong hop le giu luot lich su nhung khong hien trong form diem danh.
    private async Task<(List<Uc4DiemDanhDongVm> Dong, int KhongHopLe)> LayDanhSachHopLeAsync(BuoiHoc b)
    {
        var lop = b.CaGoc.LopHoc;
        // BR04/BR25: buoi Da huy khong co bat ky luot DIEM DANH HOP LE nao.
        // Moi luot da ghi van duoc giu trong bang lam lich su (khong xoa).
        if (b.TrangThai == TrangThaiBuoiHoc.Cancelled)
        {
            int luotLichSu = await _db.LuotThamDus.AsNoTracking()
                .CountAsync(x => x.BuoiHocId == b.Id);
            return (new List<Uc4DiemDanhDongVm>(), luotLichSu);
        }
        var thanhViens = await _db.ThanhVienLops.AsNoTracking().Include(x => x.HocVien)
            .Where(m => m.LopHocId == lop.Id && m.NgayVao <= b.Ngay &&
                (!m.NgayRa.HasValue || m.NgayRa.Value > b.Ngay))
            .ToListAsync();
        var luots = await _db.LuotThamDus.AsNoTracking().Include(x => x.HocVien)
            .Where(x => x.BuoiHocId == b.Id).ToListAsync();
        var ids = thanhViens.Select(m => m.HocVienId).Concat(luots.Select(l => l.HocVienId))
            .Distinct().ToList();
        var hds = await _db.HopDongs.AsNoTracking()
            .Include(h => h.HinhThucLoaiLop)
            .Where(h => ids.Contains(h.HocVienId) && h.NgayBatDau <= b.Ngay &&
                (!h.NgayKetThuc.HasValue || h.NgayKetThuc.Value >= b.Ngay))
            .ToListAsync();
        var hopDongTheoHV = hds.GroupBy(h => h.HocVienId)
            .ToDictionary(g => g.Key, g => g.ToList());
        var bangLuot = luots.ToDictionary(x => x.HocVienId);
        var ketQua = new List<Uc4DiemDanhDongVm>();
        int khongHopLe = 0;

        foreach (var m in thanhViens.GroupBy(x => x.HocVienId).Select(g => g.First()))
        {
            if (m.HocVien.TrangThai != TrangThaiHocVien.Studying ||
                !hopDongTheoHV.TryGetValue(m.HocVienId, out var hd) || hd.Count != 1 ||
                !HopDongChoLopChinh(hd[0], b)) continue;
            // D3b / thiet ke CSDL muc 8.3: hoc vien da co luot hoc bu
            // sau do chuyen vao chinh lop nay => uu tien MAIN. Khi Luu tat ca,
            // doi tai cho luot MAKEUP thanh MAIN, khong tao luot thu hai.
            bangLuot.TryGetValue(m.HocVienId, out var daCo);
            ketQua.Add(TaoDong(m.HocVien, daCo, LoaiLuotThamDu.Main));
        }

        foreach (var x in luots.Where(x => x.Loai == LoaiLuotThamDu.Makeup))
        {
            // Da la thanh vien chinh thuc thi khong tinh luot cu la loi,
            // va khong hien trung mot hoc vien hai dong.
            if (ketQua.Any(d => d.HocVienId == x.HocVienId)) continue;
            var hv = x.HocVien;
            bool laNhom = lop.HinhThucLoaiLop.Loai == LoaiLop.Group;
            bool laBuoi11 = lop.HinhThucLoaiLop.Loai == LoaiLop.OneOnOne &&
                b.LoaiBuoi == LoaiBuoiHoc.Extra &&
                thanhViens.Any(m => m.HocVienId == x.HocVienId);
            bool hopDong = hopDongTheoHV.TryGetValue(x.HocVienId, out var ds) && ds.Count == 1 &&
                ds[0].ChuongTrinhId == lop.TrinhDo.ChuongTrinhId &&
                ds[0].HinhThucLoaiLop.HinhThuc == lop.HinhThucLoaiLop.HinhThuc &&
                (laNhom && ds[0].HinhThucLoaiLop.Loai == LoaiLop.Group || laBuoi11);
            bool bai = x.BaiHocMucTieuId == b.BaiHocId;
            bool dungKyNang = !b.BaiHocId.HasValue || (b.BaiHoc != null && b.BaiHoc.KyNangId == b.CaGoc.KyNangId);
            if (hv.TrangThai == TrangThaiHocVien.Studying && hopDong && bai && dungKyNang &&
                (laNhom || laBuoi11) && !ketQua.Any(d => d.HocVienId == x.HocVienId))
                ketQua.Add(TaoDong(hv, x, LoaiLuotThamDu.Makeup));
            else khongHopLe++;
        }
        khongHopLe += luots.Count(x => x.Loai == LoaiLuotThamDu.Main &&
            !ketQua.Any(d => d.HocVienId == x.HocVienId));
        return (ketQua.OrderBy(x => x.MaHocVien).ToList(), khongHopLe);
    }

    private static bool BuoiCoBaiHopLe(BuoiHoc b)
    {
        // Buoi Advanced khong can bai. Buoi bo sung 1-1 co the mang bai trinh do truoc.
        if (!b.BaiHocId.HasValue) return b.CaGoc.LopHoc.TrinhDo.LaTrinhDoCuoi;
        if (b.BaiHoc == null || b.BaiHoc.KyNangId != b.CaGoc.KyNangId) return false;
        return b.BaiHoc.TrinhDoId == b.CaGoc.LopHoc.TrinhDoId ||
               (b.LoaiBuoi == LoaiBuoiHoc.Extra &&
                b.CaGoc.LopHoc.HinhThucLoaiLop.Loai == LoaiLop.OneOnOne);
    }

    private static Uc4DiemDanhDongVm TaoDong(HocVien hv, LuotThamDu? x, string loai) => new()
    {
        HocVienId = hv.Id, HoTen = hv.HoTen, MaHocVien = hv.MaHocVien,
        Loai = loai, CoMat = x?.CoMat, NhanXet = x?.NhanXet, DiemLamBai = x?.DiemLamBai
    };

    public async Task<Uc4ChiTietVm?> ChiTietAsync(long buoiId, bool laStaff, long? gvId)
    {
        var buoi = await LayBuoiAsync(buoiId);
        if (buoi == null) return null;
        var nguoi = await LayNguoiDayThucTeAsync(buoi);
        var quyen = TinhQuyenBuoi(buoi, nguoi, laStaff, gvId);
        if (!quyen.DuocXem) return null;
        var (danhSach, khongHopLe) = await LayDanhSachHopLeAsync(buoi);
        return new Uc4ChiTietVm
        {
            LaStaff = laStaff, CoQuyenDiemDanh = quyen.DuocGhiNhan, Quyen = quyen,
            DaQuaGioKetThuc = DaKetThuc(buoi), LuotKhongHopLe = khongHopLe,
            Buoi = HienThi(buoi, nguoi, quyen, DaKetThuc(buoi)),
            GhiChuBuoi = buoi.GhiChu, ThoiDiemChot = buoi.ThoiDiemChot,
            DiemDanh = new Uc4DiemDanhVm
            {
                BuoiHocId = buoi.Id, GhiChuBuoi = buoi.GhiChu, DanhSach = danhSach
            }
        };
    }

    private async Task KhoaBuoiAsync(long buoiId)
    {
        string resource = $"AmericanStudy_UC4_Buoi_{buoiId}";
        await _db.Database.ExecuteSqlInterpolatedAsync($@"
DECLARE @result int;
EXEC @result = sys.sp_getapplock
    @Resource = {resource}, @LockMode = N'Exclusive',
    @LockOwner = N'Transaction', @LockTimeout = 10000;
IF @result < 0 THROW 51070, N'Khong lay duoc khoa buoi hoc UC4.', 1;");
    }

    private void GhiAudit(long actorId, string action, long buoiId, object payload)
    {
        _db.NhatKyThaoTacs.Add(new NhatKyThaoTac
        {
            NguoiThucHienId = actorId, HanhDong = action, DoiTuong = "buoi_hoc",
            MaDoiTuong = buoiId.ToString(), ThoiDiem = LucNayVN(),
            ChiTiet = JsonSerializer.Serialize(payload)
        });
    }

    // Hai POST khac nhau, mot duong ghi du lieu. Khong co ghi tung phan.
    public Task<Uc4KetQua> LuuTatCaAsync(Uc4DiemDanhVm vm, long actorId, long giangVienId) =>
        LuuTatCaNoiBoAsync(vm, actorId, giangVienId, nhapThay: false);

    public Task<Uc4KetQua> NhapThayAsync(Uc4DiemDanhVm vm, long actorId) =>
        LuuTatCaNoiBoAsync(vm, actorId, null, nhapThay: true);

    private async Task<Uc4KetQua> LuuTatCaNoiBoAsync(Uc4DiemDanhVm vm, long actorId,
        long? giangVienId, bool nhapThay)
    {
        if (vm.BuoiHocId <= 0 || vm.GhiChuBuoi?.Length > 500 || vm.DanhSach == null || vm.DanhSach.Count > 300)
            return Uc4KetQua.Loi("Thông tin buổi học hoặc ghi chú không hợp lệ.");
        var lyDo = vm.LyDoNhapThay?.Trim();
        if (nhapThay && (string.IsNullOrWhiteSpace(lyDo) || lyDo.Length > 500))
            return Uc4KetQua.Loi("Nhập thay phải có lý do (tối đa 500 ký tự).");
        // Khong tin role/giangVienId tu form. Xac nhan tai khoan ngay tai Service.
        if (nhapThay)
        {
            if (!await TaiKhoanCoRoleAsync(actorId, "staff"))
                return Uc4KetQua.Loi("Chỉ nhân viên đào tạo được nhập thay.");
        }
        else if (!giangVienId.HasValue ||
            !await TaiKhoanGiangVienHopLeAsync(actorId, giangVienId.Value))
            return Uc4KetQua.Loi("Tài khoản không có quyền ghi nhận buổi này.");
        try
        {
            await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            await KhoaBuoiAsync(vm.BuoiHocId);
            var buoi = await LayBuoiAsync(vm.BuoiHocId, theoDoi: true);
            if (buoi == null || buoi.TrangThai != TrangThaiBuoiHoc.Pending || !DaBatDau(buoi))
                return Uc4KetQua.Loi("Chỉ điểm danh buổi chưa chốt đã bắt đầu và không bị hủy.");
            var nguoi = await LayNguoiDayThucTeAsync(buoi);
            var quyen = TinhQuyenBuoi(buoi, nguoi, nhapThay, giangVienId);
            if (nhapThay ? !quyen.DuocNhapThay : !quyen.DuocGhiNhan)
                return Uc4KetQua.Loi("Chỉ người phụ trách ghi nhận buổi được lưu; NVĐT nhập thay phải theo đường ngoại lệ.");
            if (!BuoiCoBaiHopLe(buoi))
                return Uc4KetQua.Loi("Buổi chưa gắn bài hợp lệ theo kỹ năng/trình độ; Advanced thông thường không có bài.");
            var (hopLe, soSai) = await LayDanhSachHopLeAsync(buoi);
            // BR04/BR17: luot lich su sai bai/hop dong bi loai khoi danh sach
            // va canh bao cho NVDT, KHONG chan luot hop le cua ca buoi.
            if (hopLe.Count == 0)
                return Uc4KetQua.Loi("Buổi chưa có học viên hợp lệ. Cần xếp lớp qua P1 trước khi điểm danh.");
            var expected = hopLe.Select(x => x.HocVienId).OrderBy(x => x).ToArray();
            var incoming = vm.DanhSach.Select(x => x.HocVienId).OrderBy(x => x).ToArray();
            if (!expected.SequenceEqual(incoming))
                return Uc4KetQua.Loi("Danh sách học viên đã thay đổi hoặc có ID giả; vui lòng tải lại.");
            for (int i = 0; i < vm.DanhSach.Count; i++)
            {
                var d = vm.DanhSach[i];
                if (!d.CoMat.HasValue || d.NhanXet?.Length > 1000 ||
                    (d.DiemLamBai.HasValue &&
                        (d.DiemLamBai.Value < 0 || d.DiemLamBai.Value > 999.99m ||
                         decimal.Round(d.DiemLamBai.Value, 2) != d.DiemLamBai.Value)))
                    return Uc4KetQua.Loi($"Dòng {i + 1}: phải chọn Có mặt/Vắng, nhận xét tối đa 1000 ký tự, điểm 0–999,99 (2 chữ số thập phân).");
            }
            var ids = expected.ToList();
            var luots = await _db.LuotThamDus
                .Where(l => l.BuoiHocId == buoi.Id && ids.Contains(l.HocVienId))
                .ToDictionaryAsync(l => l.HocVienId);
            var before = luots.Values.Select(x => new
            {
                x.HocVienId, x.Loai, x.BaiHocMucTieuId,
                x.CoMat, x.NhanXet, x.DiemLamBai
            }).ToList();
            foreach (var d in vm.DanhSach)
            {
                var expectedRow = hopLe.Single(x => x.HocVienId == d.HocVienId);
                if (!luots.TryGetValue(d.HocVienId, out var luot))
                {
                    if (expectedRow.Loai != LoaiLuotThamDu.Main)
                        return Uc4KetQua.Loi("Không thể tự tạo lượt học bù bằng form điểm danh.");
                    luot = new LuotThamDu
                    {
                        BuoiHocId = buoi.Id, HocVienId = d.HocVienId,
                        Loai = LoaiLuotThamDu.Main, CreatedAt = LucNayVN()
                    };
                    _db.LuotThamDus.Add(luot);
                    luots[d.HocVienId] = luot; // Bao gom luot moi trong audit gia tri Sau.
                }
                else if (luot.Loai == LoaiLuotThamDu.Makeup &&
                         expectedRow.Loai == LoaiLuotThamDu.Main)
                {
                    // K10: doi loai ngay tren dong cu, khong chen dong trung.
                    luot.Loai = LoaiLuotThamDu.Main;
                    luot.BaiHocMucTieuId = null;
                }
                else if (luot.Loai != expectedRow.Loai)
                {
                    return Uc4KetQua.Loi("Loại lượt đã thay đổi; vui lòng tải lại danh sách điểm danh.");
                }
                luot.CoMat = d.CoMat;
                luot.NhanXet = string.IsNullOrWhiteSpace(d.NhanXet) ? null : d.NhanXet.Trim();
                luot.DiemLamBai = d.DiemLamBai;
                luot.UpdatedAt = LucNayVN();
            }
            buoi.GhiChu = string.IsNullOrWhiteSpace(vm.GhiChuBuoi) ? null : vm.GhiChuBuoi.Trim();
            buoi.UpdatedAt = LucNayVN();
            GhiAudit(actorId, nhapThay ? "BR17 - NVĐT nhập thay (ngoại lệ)" : "Lưu tất cả điểm danh", buoi.Id,
                new { NgoaiLeNhapThay = nhapThay, NguoiChiuTrachNhiemId = actorId,
                    LyDoNhapThay = nhapThay ? lyDo : null,
                    ThoiDiemNghiepVu = LucNayVN(),
                    GvThucTeId = nguoi.GvId, TaThucTeId = nguoi.TaId,
                    Truoc = before,
                    Sau = luots.Values.Select(x => new {
                        x.HocVienId, x.Loai, x.BaiHocMucTieuId,
                        x.CoMat, x.NhanXet, x.DiemLamBai
                    }), buoi.GhiChu, LuotLichSuKhongHopLe = soSai });
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return Uc4KetQua.Dat(soSai > 0
                ? $"Đã lưu toàn bộ lượt hợp lệ; {soSai} lượt lịch sử không hợp lệ được giữ nguyên để NVĐT xếp lại."
                : "Đã lưu toàn bộ điểm danh và ghi chú trong một transaction.");
        }
        catch (Exception ex) when (ex is DbUpdateException or InvalidOperationException or System.Data.Common.DbException)
        {
            return Uc4KetQua.Loi("Không lưu được điểm danh vì dữ liệu thay đổi hoặc lỗi ràng buộc. Kiểm tra lại, không bấm lưu lặp.");
        }
    }

    public async Task<Uc4KetQua> ChotBuoiAsync(long buoiId, long actorId)
    {
        if (buoiId <= 0) return Uc4KetQua.Loi("Buổi học không hợp lệ.");
        try
        {
            await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            await KhoaBuoiAsync(buoiId);
            var buoi = await LayBuoiAsync(buoiId, theoDoi: true);
            if (buoi == null || buoi.TrangThai != TrangThaiBuoiHoc.Pending)
                return Uc4KetQua.Loi("Chỉ chốt được buổi ở trạng thái Chưa chốt.");
            if (!DaKetThuc(buoi))
                return Uc4KetQua.Loi("Buổi chưa kết thúc theo giờ Việt Nam; không được chốt trước.");
            if (!BuoiCoBaiHopLe(buoi))
                return Uc4KetQua.Loi("Buổi chưa gắn bài học hợp lệ theo kỹ năng và trình độ.");
            var (hopLe, soSai) = await LayDanhSachHopLeAsync(buoi);
            // BR04: luot khong hop le van ton tai lam lich su,
            // nhung khong ngan buoi co day du luot diem danh hop le duoc chot.
            if (hopLe.Count == 0 || hopLe.Any(x => !x.CoMat.HasValue))
                return Uc4KetQua.Loi("Chưa có đủ lượt điểm danh hợp lệ. Cần người ghi nhận buổi lưu đầy đủ trước khi chốt.");
            var ids = hopLe.Select(x => x.HocVienId).ToList();
            var luots = await _db.LuotThamDus.AsNoTracking()
                .Where(l => l.BuoiHocId == buoiId && ids.Contains(l.HocVienId)).ToListAsync();
            if (luots.Count != ids.Count || luots.Any(l => !l.CoMat.HasValue))
                return Uc4KetQua.Loi("Điểm danh chưa được lưu đủ. Cần người ghi nhận buổi lưu tất cả trước khi chốt.");
            var loaiCanCo = hopLe.ToDictionary(x => x.HocVienId, x => x.Loai);
            if (luots.Any(l => l.Loai != loaiCanCo[l.HocVienId]))
                return Uc4KetQua.Loi("Có lượt chuyển từ học bù sang Chính; cần người ghi nhận buổi Lưu tất cả để đổi loại trước khi chốt.");
            if (!(await LayNguoiDayThucTeAsync(buoi)).GvId.HasValue)
                return Uc4KetQua.Loi("Buổi không có GV thực tế hợp lệ. Phải bố trí GV dạy thay hoặc hủy buổi.");
            buoi.TrangThai = TrangThaiBuoiHoc.Locked;
            buoi.NguoiChotId = actorId;
            buoi.ThoiDiemChot = LucNayVN();
            buoi.UpdatedAt = LucNayVN();
            GhiAudit(actorId, "Chốt buổi học", buoiId,
                new { buoi.Ngay, buoi.CaHocId, LuotLichSuKhongHopLe = soSai,
                    Luot = hopLe.Select(x => new { x.HocVienId, x.CoMat }) });
            await _db.SaveChangesAsync();
            await XuLyCanhBaoSauChotAsync(buoi, hopLe);
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return Uc4KetQua.Dat(soSai > 0
                ? $"Đã chốt lượt hợp lệ; {soSai} lượt lịch sử không hợp lệ vẫn được giữ để NVĐT xử lý."
                : "Đã chốt buổi, ghi audit và cập nhật cảnh báo trong cùng transaction.");
        }
        catch (Exception ex) when (ex is DbUpdateException or InvalidOperationException or System.Data.Common.DbException)
        {
            return Uc4KetQua.Loi("Chốt buổi không thành công. Không có dữ liệu nào được cam kết; hãy kiểm tra lại.");
        }
    }

    private async Task XuLyCanhBaoSauChotAsync(BuoiHoc buoi, List<Uc4DiemDanhDongVm> dong)
    {
        // BR09: 3 lan vang lien tiep o LOP CHINH; bo qua buoi huy va luot hoc bu.
        // BR14: so du <3 la canh bao; khong luu so du thanh cot.
        var now = LucNayVN();
        var today = DateOnly.FromDateTime(now);
        foreach (var d in dong)
        {
            if (d.Loai == LoaiLuotThamDu.Main)
            {
                var ganNhat = await _db.LuotThamDus.AsNoTracking()
                    .Where(x => x.HocVienId == d.HocVienId && x.Loai == LoaiLuotThamDu.Main &&
                        x.BuoiHoc.CaGoc.LopHocId == buoi.CaGoc.LopHocId &&
                        x.BuoiHoc.TrangThai == TrangThaiBuoiHoc.Locked &&
                        (x.BuoiHoc.Ngay < buoi.Ngay ||
                         x.BuoiHoc.Ngay == buoi.Ngay && x.BuoiHoc.GioBatDau <= buoi.GioBatDau))
                    .OrderByDescending(x => x.BuoiHoc.Ngay)
                    .ThenByDescending(x => x.BuoiHoc.GioBatDau).ThenByDescending(x => x.BuoiHocId)
                    .Take(3).Select(x => x.CoMat).ToListAsync();
                if (ganNhat.Count == 3 && ganNhat.All(x => x == false) && d.CoMat == false)
                    _db.CanhBaos.Add(new CanhBao
                    {
                        HocVienId = d.HocVienId, BuoiHocId = buoi.Id,
                        Loai = LoaiCanhBao.Absence, TrangThai = TrangThaiCanhBao.Open,
                        ThoiDiemTao = now, CreatedAt = now
                    });
                else if (d.CoMat == true)
                    await TuDongDongAsync(d.HocVienId, LoaiCanhBao.Absence, now);
            }

            // Hop dong dang hieu luc HOM NAY va co hieu luc tai ngay buoi.
            var hd = await _db.HopDongs.AsNoTracking()
                .Where(h => h.HocVienId == d.HocVienId && h.NgayBatDau <= buoi.Ngay &&
                    (!h.NgayKetThuc.HasValue || h.NgayKetThuc.Value >= buoi.Ngay) &&
                    h.NgayBatDau <= today && (!h.NgayKetThuc.HasValue || h.NgayKetThuc.Value >= today))
                .ToListAsync();
            if (hd.Count != 1) continue;
            var hieuLuc = hd[0];
            var tong = await _db.SoCaiSoBuois.AsNoTracking()
                .Where(x => x.HopDongId == hieuLuc.Id).SumAsync(x => (int?)x.SoBuoi) ?? 0;
            var daHoc = await _db.LuotThamDus.AsNoTracking()
                .CountAsync(x => x.HocVienId == d.HocVienId && x.CoMat == true &&
                    x.BuoiHoc.TrangThai == TrangThaiBuoiHoc.Locked &&
                    x.BuoiHoc.Ngay >= hieuLuc.NgayBatDau &&
                    (!hieuLuc.NgayKetThuc.HasValue || x.BuoiHoc.Ngay <= hieuLuc.NgayKetThuc.Value));
            if (tong - daHoc < 3)
                _db.CanhBaos.Add(new CanhBao
                {
                    HocVienId = d.HocVienId, BuoiHocId = buoi.Id,
                    Loai = LoaiCanhBao.LowBalance, TrangThai = TrangThaiCanhBao.Open,
                    ThoiDiemTao = now, CreatedAt = now
                });
            else
                await TuDongDongAsync(d.HocVienId, LoaiCanhBao.LowBalance, now);
        }
    }

    private async Task TuDongDongAsync(long hvId, string loai, DateTime thoiDiem)
    {
        var mo = await _db.CanhBaos.Where(c => c.HocVienId == hvId &&
            c.Loai == loai && c.TrangThai == TrangThaiCanhBao.Open).ToListAsync();
        foreach (var c in mo)
        {
            c.TrangThai = TrangThaiCanhBao.AutoClosed;
            c.ThoiDiemXuLy = thoiDiem;
            c.UpdatedAt = thoiDiem;
        }
    }
}
