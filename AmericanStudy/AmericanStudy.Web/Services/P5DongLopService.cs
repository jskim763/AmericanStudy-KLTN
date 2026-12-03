using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AmericanStudy.Web.Data;
using AmericanStudy.Web.Models.Entities;
using AmericanStudy.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace AmericanStudy.Web.Services;

// BR19: de xuat tinh ra; NV Dao Tao xu ly tat ca thanh vien truoc, roi xac nhan dong.
// Chi HUY cac buoi pending CHUA BAT DAU; khong lui lich va khong sua/xoa luot hoc bu.
public sealed class P5DongLopService
{
    private const string KhoaLichUC4 = "AmericanStudy_UC4_DieuHanh_Lich";
    private readonly AmericanStudyDbContext _db;
    private readonly TrainingTestClock _testClock;
    private readonly ILogger<P5DongLopService> _logger;

    public P5DongLopService(AmericanStudyDbContext db, TrainingTestClock testClock,
        ILogger<P5DongLopService> logger)
    {
        _db = db;
        _testClock = testClock;
        _logger = logger;
    }

    private DateTime LucNay() => _testClock.BusinessNowVn;
    private static bool ChuaBatDau(BuoiHoc b, DateTime now) =>
        b.Ngay.ToDateTime(b.GioBatDau) > now;

    // GUARD UX [SUY LUAN]: chi DANH SACH DE XUAT, KHONG CHAN DONG THEO MA.
    // Khong de xuat lop vua tao, chua van hanh; chi xet lop
    // da den ngay bat dau VA da tung co HV thuc su vao lop, khong co HV cho vao tuong lai.
    // Voi lop sau P4 van ap dung BR08: bat buoc het HV moi de xuat dong.
    public static bool DuocDeXuatBr19(LopHoc lop, int siSo, bool daTungCoThanhVien,
        bool coThanhVienTuongLai, DateOnly today)
    {
        if (lop.TrangThai != TrangThaiLopHoc.Active || lop.DeletedAt != null ||
            lop.NgayBatDau > today || !daTungCoThanhVien || coThanhVienTuongLai)
            return false;
        if (lop.NgayXacNhanLenTrinhDo.HasValue) return siSo == 0;
        if (lop.HinhThucLoaiLop.Loai == LoaiLop.OneOnOne) return siSo == 0;
        return lop.HinhThucLoaiLop.Loai == LoaiLop.Group && siSo < 3;
    }

    private static string LyDoBr19(LopHoc lop, int siSo) =>
        lop.NgayXacNhanLenTrinhDo.HasValue
            ? "Lớp sau P4 đã xử lý hết học viên, sĩ số hiện tại bằng 0."
            : lop.HinhThucLoaiLop.Loai == LoaiLop.OneOnOne
                ? "Lớp 1-1 đã hết học viên."
                : siSo == 0 ? "Lớp nhóm đã hết học viên."
                    : $"Lớp nhóm đang có {siSo} học viên (< 3); phải xử lý hết học viên trước khi đóng.";

    private async Task KhoaAsync(string resource)
    {
        await _db.Database.ExecuteSqlInterpolatedAsync($@"
DECLARE @result int;
EXEC @result = sys.sp_getapplock @Resource = {resource},
    @LockMode = N'Exclusive', @LockOwner = N'Transaction', @LockTimeout = 10000;
IF @result < 0 THROW 51519, N'Khong lay duoc khoa P5 dong lop.', 1;");
    }

    private async Task<bool> ActorHopLeAsync(long actorId) =>
        await (from u in _db.Users.AsNoTracking()
               join ur in _db.UserRoles.AsNoTracking() on u.Id equals ur.UserId
               join r in _db.Roles.AsNoTracking() on ur.RoleId equals r.Id
               where u.Id == actorId && u.TrangThai == TrangThaiTaiKhoan.Active && r.Name == "staff"
               select u.Id).AnyAsync();

    private sealed class DuLieu
    {
        public required P5DongLopTrangVm Trang { get; init; }
        public required List<BuoiHoc> Buois { get; init; }
        public required List<PhanCongGiangDay> PhanCongs { get; init; }
        public required List<LuotThamDu> Luots { get; init; }
    }

    private async Task<DuLieu?> NapAsync(long lopHocId, DateTime now)
    {
        var day = DateOnly.FromDateTime(now);
        var lop = await _db.LopHocs.AsNoTracking().Include(l => l.HinhThucLoaiLop)
            .SingleOrDefaultAsync(l => l.Id == lopHocId);
        if (lop == null) return null;
        var thanhViens = await _db.ThanhVienLops.AsNoTracking().IgnoreQueryFilters()
            .Include(m => m.HocVien)
            .Where(m => m.LopHocId == lopHocId).OrderBy(m => m.Id).ToListAsync();
        var dangOrCho = thanhViens.Where(m => !m.NgayRa.HasValue || m.NgayRa.Value > day)
            .ToList();
        var dangHoc = dangOrCho.Where(m => m.NgayVao <= day).ToList();
        var choVao = dangOrCho.Where(m => m.NgayVao > day).ToList();
        var buois = await _db.BuoiHocs.AsNoTracking()
            .Where(b => b.CaGoc.LopHocId == lopHocId)
            .OrderBy(b => b.Id).ToListAsync();
        var phanCongs = await _db.PhanCongGiangDays.AsNoTracking()
            .Where(p => p.LopHocId == lopHocId).OrderBy(p => p.Id).ToListAsync();
        var ids = buois.Select(b => b.Id).ToArray();
        var luots = ids.Length == 0 ? new List<LuotThamDu>() :
            await _db.LuotThamDus.AsNoTracking()
                .Where(x => ids.Contains(x.BuoiHocId))
                .OrderBy(x => x.Id).ToListAsync();
        var canHuy = buois.Where(b => b.TrangThai == TrangThaiBuoiHoc.Pending &&
            ChuaBatDau(b, now)).ToList();
        var daHuyP5 = buois.Where(b => b.TrangThai == TrangThaiBuoiHoc.Cancelled &&
            b.LyDoHuy != null && b.LyDoHuy.StartsWith("P5/BR19 - ", StringComparison.Ordinal))
            .ToList();
        // Sau khi dong lop van hien thi lich su luot hoc bu bi anh huong.
        var canHuyIds = canHuy.Concat(daHuyP5).Select(x => x.Id).ToHashSet();
        var hocBu = luots.Where(x => canHuyIds.Contains(x.BuoiHocId) &&
            x.Loai == LoaiLuotThamDu.Makeup).ToList();
        var dangHuyIds = canHuy.Select(x => x.Id).ToHashSet();
        var affected = luots.Where(x => dangHuyIds.Contains(x.BuoiHocId) &&
            x.CoMat.HasValue).ToList();
        var soCanHuy = canHuy.Count;
        var view = new P5DongLopTrangVm
        {
            LopHocId = lop.Id, MaLop = lop.MaLop, LoaiLop = lop.HinhThucLoaiLop.Loai,
            TrangThai = lop.TrangThai, NgayBatDau = lop.NgayBatDau, NgayDong = day,
            DaXacNhanLenTrinhDo = lop.NgayXacNhanLenTrinhDo.HasValue,
            SiSoHienTai = dangHoc.Count, SoThanhVienTuongLai = choVao.Count,
            SoBuoiSeHuy = soCanHuy, SoBuoiP5DaHuy = daHuyP5.Count,
            SoBuoiDaBatDauChuaChot = buois.Count(b => b.TrangThai == TrangThaiBuoiHoc.Pending &&
                !ChuaBatDau(b, now)),
            SoBuoiDaChotTrongTuongLai = buois.Count(b => b.TrangThai == TrangThaiBuoiHoc.Locked &&
                ChuaBatDau(b, now)),
            SoBuoiCoDiemDanhKhongDuocHuy = affected.Count,
            SoPhanCongSeKetThuc = phanCongs.Count(p =>
                !p.NgayKetThuc.HasValue || p.NgayKetThuc.Value > day),
            SoLuotHocBuCanXepLai = hocBu.Count,
            LyDoDeXuat = LyDoBr19(lop, dangHoc.Count),
            LopDaXoaMem = lop.DeletedAt != null,
            DuocDeXuat = DuocDeXuatBr19(lop, dangHoc.Count,
                thanhViens.Any(m => m.NgayVao <= day), choVao.Count > 0, day)
        };
        view.ThanhVienCanXuLy = dangOrCho.Select(m => new P5DongLopThanhVienVm
        {
            HocVienId = m.HocVienId, MaHocVien = m.HocVien.MaHocVien,
            HoTen = m.HocVien.HoTen, NgayVao = m.NgayVao, NgayRa = m.NgayRa
        }).ToList();
        view.BuoiSeHuy = canHuy.OrderBy(b => b.Ngay).ThenBy(b => b.GioBatDau)
            .Take(40).Select(b => new P5DongLopBuoiVm
            {
                BuoiHocId = b.Id, Ngay = b.Ngay, GioBatDau = b.GioBatDau,
                LoaiBuoi = b.LoaiBuoi
            }).ToList();
        view.BuoiP5DaHuy = daHuyP5.OrderBy(b => b.Ngay).ThenBy(b => b.GioBatDau)
            .Take(40).Select(b => new P5DongLopBuoiVm
            {
                BuoiHocId = b.Id, Ngay = b.Ngay, GioBatDau = b.GioBatDau,
                LoaiBuoi = b.LoaiBuoi
            }).ToList();
        var hvIds = hocBu.Select(x => x.HocVienId).Distinct().ToArray();
        var maHv = hvIds.Length == 0 ? new Dictionary<long, string>() :
            await _db.HocViens.AsNoTracking().Where(x => hvIds.Contains(x.Id))
                .ToDictionaryAsync(x => x.Id, x => x.MaHocVien);
        var buoiNgay = buois.ToDictionary(x => x.Id, x => x.Ngay);
        view.LuotHocBuCanXepLai = hocBu.Take(100).Select(x => new P5DongLopHocBuVm
        {
            LuotId = x.Id, BuoiHocId = x.BuoiHocId, HocVienId = x.HocVienId,
            MaHocVien = maHv.GetValueOrDefault(x.HocVienId, "?"),
            NgayBuoi = buoiNgay[x.BuoiHocId]
        }).ToList();
        // Snapshot so ID/giai doan/trang thai can doi chieu; khong tin gia tri POST.
        var source = new StringBuilder();
        source.Append($"P5-BR19-v1.1|{lop.Id}|{lop.MaLop}|{lop.TrangThai}|{lop.HinhThucLoaiLopId}|{lop.DeletedAt}|{lop.NgayBatDau}|{lop.NgayXacNhanLenTrinhDo}|{day}");
        foreach (var x in thanhViens)
            source.Append($"|M:{x.Id},{x.HocVienId},{x.NgayVao},{x.NgayRa}");
        foreach (var x in buois)
            source.Append($"|B:{x.Id},{x.CaHocId},{x.Ngay},{x.GioBatDau},{x.GioKetThuc},{x.TrangThai},{x.LoaiBuoi},{x.LyDoHuy},{x.PhongHocId},{x.BaiHocId}");
        foreach (var x in phanCongs)
            source.Append($"|P:{x.Id},{x.GiangVienId},{x.KyNangId},{x.VaiTro},{x.NgayBatDau},{x.NgayKetThuc}");
        foreach (var x in luots)
            source.Append($"|L:{x.Id},{x.BuoiHocId},{x.HocVienId},{x.Loai},{x.CoMat},{x.BaiHocMucTieuId}");
        view.ChuKyDoiChieu = Convert.ToHexString(SHA256.HashData(
            Encoding.UTF8.GetBytes(source.ToString()))).ToLowerInvariant();
        return new DuLieu { Trang = view, Buois = buois, PhanCongs = phanCongs, Luots = luots };
    }

    // Tra theo ma lop, chi doc; ke ca lop khong nam trong danh sach de xuat.
    // Lop da dong van co the xem lich su; lop xoa mem khong mo de xu ly.
    public async Task<long?> TimLopIdTheoMaAsync(string maLop)
    {
        return await _db.LopHocs.AsNoTracking()
            .Where(l => l.DeletedAt == null && l.MaLop == maLop)
            .Select(l => (long?)l.Id).FirstOrDefaultAsync();
    }

    public async Task<P5DongLopTrangVm?> LayDongLopAsync(long lopHocId)
    {
        var duLieu = await NapAsync(lopHocId, LucNay());
        return duLieu?.Trang;
    }

    public async Task<P5KetQua> XacNhanDongAsync(P5DongLopNhapVm input, long actorId)
    {
        if (_testClock.IsLegacyTestMode)
            return P5KetQua.Loi("Không đóng lớp khi bật Time Test. Hãy tắt đồng hồ giả.");
        if (input.LopHocId <= 0 || !input.XacNhanDaXuLyThanhVien ||
            !input.XacNhanHuyKhongLuiLich || !input.XacNhanLuuHocBuDeXepLai ||
            !input.XacNhanDongLop || input.ChuKyDoiChieu?.Length != 64)
            return P5KetQua.Loi("Cần đối chiếu và xác nhận đầy đủ trước khi đóng lớp.");
        try
        {
            await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            // Thu tu dong bo UC4: khoa dieu hanh toan lich -> khoa lop P1/P5
            // -> khoa tung buoi UC4 dot1 theo ID tang.
            await KhoaAsync(KhoaLichUC4);
            await KhoaAsync($"p1:lop:{input.LopHocId}");
            if (!await ActorHopLeAsync(actorId))
                return P5KetQua.Loi("Tài khoản nhân viên không còn hoạt động hoặc không có quyền.");
            var ids = await _db.BuoiHocs.AsNoTracking()
                .Where(b => b.CaGoc.LopHocId == input.LopHocId)
                .OrderBy(b => b.Id).Select(b => b.Id).ToListAsync();
            foreach (var id in ids)
                await KhoaAsync($"AmericanStudy_UC4_Buoi_{id}");

            var now = LucNay();
            var day = DateOnly.FromDateTime(now);
            if (input.NgayDong != day)
                return P5KetQua.Loi("Ngày xác nhận đã thay đổi. Tải lại trang đóng lớp.");
            var data = await NapAsync(input.LopHocId, now);
            if (data == null)
                return P5KetQua.Loi("Không tìm thấy lớp. Không ghi thay đổi.");
            var vm = data.Trang;
            if (vm.ChuKyDoiChieu != input.ChuKyDoiChieu)
                return P5KetQua.Loi("Thành viên, buổi học hoặc phân công đã thay đổi. Tải lại và đối chiếu.");
            // KHONG dua vao DuocDeXuat: lop chua khai giang/chua tung co HV duoc dong
            // chu dong qua ma lop NEU da du dieu kien an toan nhu lop duoc de xuat.
            if (!vm.CoTheXacNhan)
                return P5KetQua.Loi("Chưa đủ điều kiện đóng lớp: phải xử lý hết thành viên hiện tại/chờ vào, " +
                    "buổi đã bắt đầu chưa chốt, buổi đã chốt tương lai hoặc buổi định hủy có điểm danh.");

            var lop = await _db.LopHocs.SingleAsync(x => x.Id == input.LopHocId);
            if (lop.TrangThai != TrangThaiLopHoc.Active || lop.DeletedAt != null)
                return P5KetQua.Loi("Lớp đã đóng, đã xóa hoặc trạng thái đã thay đổi.");
            var canHuy = data.Buois.Where(x => x.TrangThai == TrangThaiBuoiHoc.Pending &&
                ChuaBatDau(x, now)).ToList();
            var canHuyId = canHuy.Select(x => x.Id).ToHashSet();
            var hocBu = data.Luots.Where(x => canHuyId.Contains(x.BuoiHocId) &&
                x.Loai == LoaiLuotThamDu.Makeup).ToList();
            var lyDo = $"P5/BR19 - Lớp đóng ngày {day:dd/MM/yyyy}; không lùi lịch.";
            foreach (var b in canHuy)
            {
                b.TrangThai = TrangThaiBuoiHoc.Cancelled;
                b.LyDoHuy = lyDo;
                b.UpdatedAt = now;
                _db.Entry(b).State = EntityState.Modified;
            }
            var phanCongCanKetThuc = data.PhanCongs.Where(p =>
                !p.NgayKetThuc.HasValue || p.NgayKetThuc.Value > day).ToList();
            foreach (var p in phanCongCanKetThuc)
            {
                // Phan cong chua den ngay bat dau: chot ngay truoc ngay bat dau
                // (CSDL cho phep start - 1), de khong xuat hien phan cong o lop da dong.
                p.NgayKetThuc = p.NgayBatDau > day ? p.NgayBatDau.AddDays(-1) : day;
                p.UpdatedAt = now;
                _db.Entry(p).State = EntityState.Modified;
            }
            lop.TrangThai = TrangThaiLopHoc.Closed;
            lop.UpdatedAt = now;
            _db.NhatKyThaoTacs.Add(new NhatKyThaoTac
            {
                NguoiThucHienId = actorId,
                HanhDong = "P5 - Xác nhận đóng lớp (BR19)",
                DoiTuong = "lop_hoc", MaDoiTuong = lop.Id.ToString(),
                ThoiDiem = now,
                ChiTiet = JsonSerializer.Serialize(new
                {
                    lopHocId = lop.Id, maLop = lop.MaLop, ngayDong = day,
                    siSoTruocDong = vm.SiSoHienTai,
                    soBuoiHuy = canHuy.Count,
                    buoiHuyIds = canHuy.Select(b => b.Id).ToArray(),
                    soPhanCongKetThuc = phanCongCanKetThuc.Count,
                    phanCongKetThucIds = phanCongCanKetThuc.Select(p => p.Id).ToArray(),
                    soLuotHocBuCanXepLai = hocBu.Count,
                    hocBuCanXepLai = hocBu.Select(x => new
                    {
                        luotId = x.Id, x.HocVienId, x.BuoiHocId, x.BaiHocMucTieuId
                    }).ToArray(),
                    luuLichSuHocBu = true, huyKhongLuiLich = true,
                    xuLyThanhVienTruocKhiDong = true
                })
            });
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return P5KetQua.Dat($"Đã đóng lớp {lop.MaLop}; hủy {canHuy.Count} buổi chưa diễn ra, " +
                $"kết thúc {phanCongCanKetThuc.Count} phân công. " +
                $"Giữ {hocBu.Count} lượt học bù làm lịch sử; NVĐT cần xếp lại qua UC4/P2 nếu có.");
        }
        catch (Exception ex) when (ex is DbUpdateException or InvalidOperationException or
            System.Data.Common.DbException or ArgumentOutOfRangeException)
        {
            _logger.LogWarning(ex, "P5 BR19: Dong lop that bai {LopHocId}", input.LopHocId);
            return P5KetQua.Loi("Đóng lớp thất bại do ràng buộc hoặc dữ liệu đã thay đổi. Không cam kết giao dịch.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "P5 BR19: Dong lop that bai {LopHocId}", input.LopHocId);
            return P5KetQua.Loi("Không đóng được lớp. Giữ web và dữ liệu, gửi thông tin lỗi để kiểm tra.");
        }
    }
}
