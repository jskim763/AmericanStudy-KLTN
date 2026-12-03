using System.Data;
using System.Text.Json;
using AmericanStudy.Web.Data;
using AmericanStudy.Web.Models.Entities;
using AmericanStudy.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace AmericanStudy.Web.Services;

public sealed record Uc2KetQuaSoBuoi(bool ThanhCong, string ThongBao, long? HopDongId = null)
{
    public static Uc2KetQuaSoBuoi Dat(string message, long? id = null) => new(true, message, id);
    public static Uc2KetQuaSoBuoi Loi(string message) => new(false, message);
}

// UC2 - BR01, BR02, BR11, FR08-FR10. Chi doc/ghi bang da co trong CSDL 5.3.2.
// KHONG sua/xoa dong so cai; sai so cai thi them dong adjust co ly do.
// Doi chuong trinh/hinh thuc/loai lop (BR23 / P3) KHONG thuoc Service nay.
public sealed class Uc2SoBuoiService
{
    private readonly AmericanStudyDbContext _db;
    private readonly ILogger<Uc2SoBuoiService> _logger;
    private readonly TimeProvider _clock;

    public Uc2SoBuoiService(AmericanStudyDbContext db, ILogger<Uc2SoBuoiService> logger,
        TrainingTestClock testClock)
    {
        _db = db;
        _logger = logger;
        _clock = testClock.Provider;
    }

    private DateTime LucNay() => _clock.GetUtcNow().ToOffset(TimeSpan.FromHours(7)).DateTime;
    private DateOnly HomNay() => DateOnly.FromDateTime(LucNay());
    public DateOnly HomNayVietNam() => HomNay();
    private static string Trim(string? s) => (s ?? "").Trim();

    // Lop lai khoa song song theo hoc vien hoac hop dong; gia tri la ma so, khong nhan dau vao SQL tuy y.
    private async Task KhoaAsync(string nguon)
    {
        await _db.Database.ExecuteSqlInterpolatedAsync($@"
DECLARE @ketqua int;
EXEC @ketqua = sys.sp_getapplock
    @Resource = {nguon}, @LockMode = N'Exclusive',
    @LockOwner = N'Transaction', @LockTimeout = 10000;
IF @ketqua < 0 THROW 51040, N'Không thể khóa dữ liệu số buổi; vui lòng thử lại.', 1;");
    }

    private void Audit(long actorId, string hanhDong, string loaiDoiTuong, long ma, object chiTiet)
    {
        _db.NhatKyThaoTacs.Add(new NhatKyThaoTac
        {
            NguoiThucHienId = actorId,
            HanhDong = hanhDong,
            DoiTuong = loaiDoiTuong,
            MaDoiTuong = ma.ToString(),
            ThoiDiem = LucNay(),
            ChiTiet = JsonSerializer.Serialize(chiTiet)
        });
    }

    // D1: So du = tong so cai - so luot Co Mat da chot trong ngay hieu luc hop dong.
    // Lich su da chot la su kien da dien ra: khong loc theo trang thai HV HIEN TAI;
    // khong tinh luot xoa mem, vang mat, buoi chua chot/huy.
    public async Task<(int TongSoCai, int DaHoc)> DemSoBuoiAsync(HopDong hd)
    {
        int tongSoCai = await _db.SoCaiSoBuois.AsNoTracking()
            .Where(x => x.HopDongId == hd.Id)
            .SumAsync(x => (int?)x.SoBuoi) ?? 0;

        long hocVienId = hd.HocVienId;
        DateOnly ngayBatDau = hd.NgayBatDau;
        DateOnly ngayKetThuc = hd.NgayKetThuc ?? DateOnly.MaxValue;
        int daHoc = await _db.LuotThamDus.IgnoreQueryFilters().AsNoTracking()
            .CountAsync(x => x.HocVienId == hocVienId &&
                x.DeletedAt == null && x.CoMat == true &&
                x.BuoiHoc.TrangThai == TrangThaiBuoiHoc.Locked &&
                x.BuoiHoc.Ngay >= ngayBatDau && x.BuoiHoc.Ngay <= ngayKetThuc);
        return (tongSoCai, daHoc);
    }

    public async Task<Uc2ChiTietSoBuoiVm?> ChiTietAsync(long hocVienId)
    {
        var hv = await _db.HocViens.AsNoTracking().SingleOrDefaultAsync(x => x.Id == hocVienId);
        if (hv == null) return null;
        var today = HomNay();
        var model = new Uc2ChiTietSoBuoiVm
        {
            HocVienId = hv.Id,
            MaHocVien = hv.MaHocVien,
            HoTen = hv.HoTen,
            TrangThai = hv.TrangThai
        };

        var hopDongs = await _db.HopDongs.AsNoTracking()
            .Where(x => x.HocVienId == hv.Id)
            .Include(x => x.ChuongTrinh)
            .Include(x => x.HinhThucLoaiLop)
            .OrderByDescending(x => x.NgayBatDau).ThenByDescending(x => x.Id)
            .ToListAsync();
        model.CoHopDongMo = hopDongs.Any(x => x.NgayKetThuc == null);

        foreach (var hd in hopDongs)
        {
            var (tong, daHoc) = await DemSoBuoiAsync(hd);
            var lichSu = await _db.SoCaiSoBuois.AsNoTracking()
                .Where(x => x.HopDongId == hd.Id)
                .OrderBy(x => x.NgayGhi).ThenBy(x => x.Id)
                .Select(x => new Uc2SoCaiItemVm
                {
                    Id = x.Id,
                    LoaiDong = x.LoaiDong,
                    SoBuoi = x.SoBuoi,
                    NgayGhi = x.NgayGhi,
                    GhiChu = x.GhiChu,
                    NguoiGhi = x.NguoiGhi.UserName ?? ""
                })
                .ToListAsync();

            model.HopDongs.Add(new Uc2HopDongSoBuoiItemVm
            {
                Id = hd.Id,
                MaHopDong = hd.MaHopDong,
                ChuongTrinh = hd.ChuongTrinh.TenChuongTrinh,
                HinhThuc = hd.HinhThucLoaiLop.HinhThuc,
                LoaiLop = hd.HinhThucLoaiLop.Loai,
                NgayBatDau = hd.NgayBatDau,
                NgayKetThuc = hd.NgayKetThuc,
                HieuLucHomNay = hd.NgayBatDau <= today &&
                                   (!hd.NgayKetThuc.HasValue || hd.NgayKetThuc.Value >= today),
                TongSoCai = tong,
                DaHoc = daHoc,
                LichSu = lichSu
            });
        }
        return model;
    }

    private static bool HopDongCoHieuLuc(HopDong hd, DateOnly ngay) =>
        hd.NgayBatDau <= ngay && (!hd.NgayKetThuc.HasValue || hd.NgayKetThuc.Value >= ngay);

    public async Task<Uc2KetQuaSoBuoi> DangKyAsync(Uc2DangKySoBuoiVm vm, long actorId)
    {
        var ma = Trim(vm.MaHopDong);
        var ghiChu = Trim(vm.GhiChu);
        if (vm.HocVienId <= 0 || vm.ChuongTrinhId <= 0 || vm.HinhThucLoaiLopId <= 0 ||
            ma.Length is 0 or > 30 || vm.NgayBatDau == default ||
            vm.SoBuoiDangKy is < 1 or > short.MaxValue || ghiChu.Length > 500)
            return Uc2KetQuaSoBuoi.Loi("Thông tin đăng ký không hợp lệ.");
        try
        {
            await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            await KhoaAsync($"uc2:hv:{vm.HocVienId}");
            var hv = await _db.HocViens.SingleOrDefaultAsync(x => x.Id == vm.HocVienId);
            if (hv == null || hv.TrangThai == TrangThaiHocVien.Quit)
                return Uc2KetQuaSoBuoi.Loi("Học viên không tồn tại hoặc đã nghỉ hẳn.");
            if (!await _db.ChuongTrinhs.AnyAsync(x => x.Id == vm.ChuongTrinhId) ||
                !await _db.HinhThucLoaiLops.AnyAsync(x => x.Id == vm.HinhThucLoaiLopId))
                return Uc2KetQuaSoBuoi.Loi("Chương trình hoặc hình thức/loại lớp không tồn tại.");
            if (hv.TrinhDoId.HasValue &&
                !await _db.TrinhDos.AnyAsync(x => x.Id == hv.TrinhDoId.Value &&
                                                  x.ChuongTrinhId == vm.ChuongTrinhId))
                return Uc2KetQuaSoBuoi.Loi("Trình độ hiện tại của học viên không thuộc chương trình đăng ký. Cần kiểm tra lại quy trình tiếp nhận P1.");
            if (await _db.HopDongs.IgnoreQueryFilters().AnyAsync(x => x.MaHopDong == ma))
                return Uc2KetQuaSoBuoi.Loi("Mã hợp đồng đã tồn tại.");
            // UC2 cho dang ky moi neu tat ca hop dong cu da ket thuc (vi du quay lai P1
            // sau khi nghi han - BR10/BR21). Khong duoc lap de chong ngay.
            // Con hop dong chua ket thuc: khong lap hop dong thu hai de lach P3 (BR23).
            // Du lieu xoa mem nhap nham (BR11) khong tinh la hop dong con gia tri.
            var hopDongCu = await _db.HopDongs.IgnoreQueryFilters()
                .Where(x => x.HocVienId == vm.HocVienId && x.DeletedAt == null)
                .Select(x => x.NgayKetThuc)
                .ToListAsync();
            if (hopDongCu.Any(x => !x.HasValue))
                return Uc2KetQuaSoBuoi.Loi("Học viên còn hợp đồng chưa kết thúc. Đổi hợp đồng phải thực hiện qua P3.");
            if (hopDongCu.Any(x => x.HasValue && vm.NgayBatDau <= x.Value))
                return Uc2KetQuaSoBuoi.Loi("Ngày bắt đầu hợp đồng mới phải sau ngày kết thúc của mọi hợp đồng cũ.");

            var hd = new HopDong
            {
                MaHopDong = ma,
                HocVienId = vm.HocVienId,
                ChuongTrinhId = vm.ChuongTrinhId,
                HinhThucLoaiLopId = vm.HinhThucLoaiLopId,
                NgayBatDau = vm.NgayBatDau,
                NgayKetThuc = null,
                CreatedAt = LucNay()
            };
            _db.HopDongs.Add(hd);
            await _db.SaveChangesAsync();

            _db.SoCaiSoBuois.Add(new SoCaiSoBuoi
            {
                HopDongId = hd.Id,
                NguoiGhiId = actorId,
                LoaiDong = LoaiDongSoCai.Register,
                SoBuoi = checked((short)vm.SoBuoiDangKy),
                NgayGhi = HomNay(),
                GhiChu = string.IsNullOrEmpty(ghiChu) ? null : ghiChu,
                CreatedAt = LucNay()
            });
            Audit(actorId, "Đăng ký số buổi", "hop_dong", hd.Id,
                new { ma, vm.HocVienId, vm.ChuongTrinhId, vm.HinhThucLoaiLopId,
                    vm.NgayBatDau, vm.SoBuoiDangKy });
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return Uc2KetQuaSoBuoi.Dat("Đã tạo hợp đồng và ghi dòng đăng ký số buổi.", hd.Id);
        }
        catch (DbUpdateException ex)
        {
            _logger.LogWarning(ex, "UC2: Dang ky so buoi bi database tu choi");
            return Uc2KetQuaSoBuoi.Loi("Không lưu được: mã hợp đồng trùng hoặc dữ liệu có ràng buộc. Hãy tải lại.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "UC2: Dang ky so buoi that bai");
            return Uc2KetQuaSoBuoi.Loi("Không thể đăng ký số buổi; chưa có dữ liệu nào được xác nhận lưu.");
        }
    }

    // Gia han/dieu chinh chi THEM dong so cai. Muc dich khac "doi hop dong" cua P3.
    private async Task<Uc2KetQuaSoBuoi> GhiSoCaiAsync(
        long hopDongId, int soBuoi, string loaiDong, string? ghiChu, long actorId)
    {
        var reason = Trim(ghiChu);
        if (hopDongId <= 0 || soBuoi < short.MinValue || soBuoi > short.MaxValue ||
            (loaiDong == LoaiDongSoCai.Extend && soBuoi <= 0) ||
            (loaiDong == LoaiDongSoCai.Adjust && (soBuoi == 0 || reason.Length < 3)) ||
            reason.Length > 500)
            return Uc2KetQuaSoBuoi.Loi("Số buổi hoặc lý do không hợp lệ.");
        try
        {
            await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            await KhoaAsync($"uc2:hopdong:{hopDongId}");
            var hd = await _db.HopDongs.Include(x => x.HocVien)
                .SingleOrDefaultAsync(x => x.Id == hopDongId);
            if (hd == null)
                return Uc2KetQuaSoBuoi.Loi("Không tìm thấy hợp đồng.");
            if (loaiDong == LoaiDongSoCai.Extend)
            {
                if (!HopDongCoHieuLuc(hd, HomNay()) || hd.NgayKetThuc.HasValue ||
                    hd.HocVien.TrangThai == TrangThaiHocVien.Quit)
                    return Uc2KetQuaSoBuoi.Loi("Chỉ gia hạn hợp đồng đang hiệu lực của học viên chưa nghỉ hẳn.");
            }
            // Sua sai so cai cho phep tren hop dong da dong (giu lich su).
            // Khong dung "adjust" de tu dong doi chuong trinh/hinh thuc/loai lop.
            var (tongCu, daHoc) = await DemSoBuoiAsync(hd);
            _db.SoCaiSoBuois.Add(new SoCaiSoBuoi
            {
                HopDongId = hd.Id,
                NguoiGhiId = actorId,
                LoaiDong = loaiDong,
                SoBuoi = checked((short)soBuoi),
                NgayGhi = HomNay(),
                GhiChu = string.IsNullOrEmpty(reason) ? null : reason,
                CreatedAt = LucNay()
            });
            Audit(actorId,
                loaiDong == LoaiDongSoCai.Extend ? "Gia hạn số buổi" : "Điều chỉnh số buổi",
                "hop_dong", hd.Id,
                new { hd.MaHopDong, loaiDong, soBuoi, lyDo = reason,
                    soDuTruoc = tongCu - daHoc, soDuSau = tongCu + soBuoi - daHoc });
            await _db.SaveChangesAsync();

            // BR14 / FR29: sau gia han hoac dieu chinh, neu hop dong DANG HIEU LUC
            // co so du >= 3, tu dong dong TAT CA canh bao so du dang mo.
            // Khong xoa canh bao da xu ly; viec dong nam cung transaction so cai.
            int soDuMoi = tongCu + soBuoi - daHoc;
            if (HopDongCoHieuLuc(hd, HomNay()) && soDuMoi >= 3)
            {
                var thoiDiemDong = LucNay();
                var canhBaoDangMo = await _db.CanhBaos
                    .Where(c => c.HocVienId == hd.HocVienId &&
                        c.Loai == LoaiCanhBao.LowBalance &&
                        c.TrangThai == TrangThaiCanhBao.Open)
                    .ToListAsync();
                foreach (var canhBao in canhBaoDangMo)
                {
                    canhBao.TrangThai = TrangThaiCanhBao.AutoClosed;
                    canhBao.ThoiDiemXuLy = thoiDiemDong;
                    canhBao.UpdatedAt = thoiDiemDong;
                    Audit(actorId, "UC5 - Tự đóng cảnh báo số dư sau ghi sổ cái", "canh_bao", canhBao.Id,
                        new { canhBao.HocVienId, hd.MaHopDong, soDuTruoc = tongCu - daHoc,
                            soDuSau = soDuMoi, TrangThaiCu = TrangThaiCanhBao.Open,
                            TrangThaiMoi = TrangThaiCanhBao.AutoClosed });
                }
                if (canhBaoDangMo.Count > 0) await _db.SaveChangesAsync();
            }
            await tx.CommitAsync();
            return Uc2KetQuaSoBuoi.Dat(
                loaiDong == LoaiDongSoCai.Extend ? "Đã ghi nhận gia hạn." : "Đã ghi nhận điều chỉnh có lý do.", hd.Id);
        }
        catch (DbUpdateException ex)
        {
            _logger.LogWarning(ex, "UC2: database tu choi ghi so cai");
            return Uc2KetQuaSoBuoi.Loi("Database từ chối dòng sổ cái. Không có thay đổi nào được xác nhận.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "UC2: ghi so cai that bai");
            return Uc2KetQuaSoBuoi.Loi("Không thể ghi sổ cái. Vui lòng kiểm tra và thử lại.");
        }
    }

    public Task<Uc2KetQuaSoBuoi> GiaHanAsync(Uc2GiaHanSoBuoiVm vm, long actorId) =>
        GhiSoCaiAsync(vm.HopDongId, vm.SoBuoiGiaHan, LoaiDongSoCai.Extend, vm.GhiChu, actorId);

    public Task<Uc2KetQuaSoBuoi> DieuChinhAsync(Uc2DieuChinhSoBuoiVm vm, long actorId) =>
        GhiSoCaiAsync(vm.HopDongId, vm.SoBuoiDieuChinh, LoaiDongSoCai.Adjust, vm.LyDo, actorId);
}
