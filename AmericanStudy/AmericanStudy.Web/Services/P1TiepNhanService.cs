using System.Data;
using System.Text.Json;
using AmericanStudy.Web.Data;
using AmericanStudy.Web.Models.Entities;
using AmericanStudy.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace AmericanStudy.Web.Services;

// P1 / BR01, BR21, BR22, BR23, FR05, FR08.
// KHONG goi luong UC2 DangKyAsync (mo transaction rieng). P1 can mot transaction
// cho hop dong + so cai + trinh do bat dau + danh gia dau vao + audit.
// Dung CHUNG khoa hoc vien voi UC2 de chan hai request dang ky dong thoi.
public sealed class P1TiepNhanService
{
    private readonly AmericanStudyDbContext _db;
    private readonly TimeProvider _clock;
    private readonly ILogger<P1TiepNhanService> _logger;

    public P1TiepNhanService(AmericanStudyDbContext db, TimeProvider clock,
        ILogger<P1TiepNhanService> logger)
    {
        _db = db;
        _clock = clock;
        _logger = logger;
    }

    private DateTime LucNay() => _clock.GetUtcNow().ToOffset(TimeSpan.FromHours(7)).DateTime;
    private DateOnly HomNay() => DateOnly.FromDateTime(LucNay());
    private static string Trim(string? s) => (s ?? "").Trim();
    private static bool DiemHopLe(decimal d) =>
        d >= 0m && d <= 9999.99m && decimal.Round(d, 2) == d;

    private async Task KhoaHocVienAsync(long hocVienId)
    {
        var resource = $"uc2:hv:{hocVienId}";
        await _db.Database.ExecuteSqlInterpolatedAsync($@"
DECLARE @result int;
EXEC @result = sys.sp_getapplock
    @Resource = {resource},
    @LockMode = N'Exclusive', @LockOwner = N'Transaction', @LockTimeout = 10000;
IF @result < 0 THROW 51301, N'Khong khoa duoc hoc vien P1.', 1;");
    }

    // Bo sung cho ho so DA DANG KY UC2 truoc khi P1 duoc xay: chi dien
    // trinh do CHUA CO; khong tao them hop dong/so cai va khong doi chuong trinh.
    public async Task<P1KetQua> XacNhanTrinhDoThieuAsync(
        P1XacNhanTrinhDoVm vm, long actorId)
    {
        if (vm.HocVienId <= 0 || vm.TrinhDoBatDauId <= 0)
            return P1KetQua.Loi("Học viên hoặc trình độ không hợp lệ.");
        try
        {
            await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            await KhoaHocVienAsync(vm.HocVienId);
            var hv = await _db.HocViens.SingleOrDefaultAsync(x => x.Id == vm.HocVienId);
            if (hv == null || hv.TrangThai != TrangThaiHocVien.Studying)
                return P1KetQua.Loi("Chỉ học viên Đang học mới được xác định trình độ.");
            if (hv.TrinhDoId.HasValue)
                return P1KetQua.Loi("Trình độ đã có. Không đổi trình độ trong bước P1 này.");
            var hd = await _db.HopDongs.AsNoTracking()
                .SingleOrDefaultAsync(x => x.HocVienId == hv.Id && x.NgayKetThuc == null);
            if (hd == null)
                return P1KetQua.Loi("Chưa có hợp đồng đang mở.");
            if (!await _db.TrinhDos.AnyAsync(x => x.Id == vm.TrinhDoBatDauId &&
                x.ChuongTrinhId == hd.ChuongTrinhId))
                return P1KetQua.Loi("Trình độ phải thuộc chương trình hợp đồng hiện tại.");
            if (await _db.ThanhVienLops.AnyAsync(x => x.HocVienId == hv.Id && !x.NgayRa.HasValue))
                return P1KetQua.Loi("Đã có lớp chính; không được sửa trình độ ở bước này.");
            hv.TrinhDoId = vm.TrinhDoBatDauId;
            hv.UpdatedAt = LucNay();
            _db.NhatKyThaoTacs.Add(new NhatKyThaoTac
            {
                NguoiThucHienId = actorId,
                HanhDong = "P1 - Xác nhận trình độ bắt đầu cho hợp đồng cũ",
                DoiTuong = "hoc_vien", MaDoiTuong = hv.Id.ToString(),
                ThoiDiem = LucNay(),
                ChiTiet = JsonSerializer.Serialize(new
                {
                    hocVienId = hv.Id, hopDongId = hd.Id,
                    trinhDoBatDauId = vm.TrinhDoBatDauId
                })
            });
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return P1KetQua.Dat("Đã xác nhận trình độ bắt đầu, giữ nguyên hợp đồng và sổ cái.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "P1: khong xac nhan duoc trinh do {HocVienId}", vm.HocVienId);
            return P1KetQua.Loi("Không thể xác nhận trình độ bắt đầu; không có thay đổi nào được xác nhận.");
        }
    }

    public async Task<P1KetQua> DangKyVaXacDinhTrinhDoAsync(P1TiepNhanVm vm, long actorId)
    {
        var ma = Trim(vm.MaHopDong);
        var ghiChu = Trim(vm.GhiChuHopDong);
        var nhanXet = Trim(vm.NhanXetDauVao);
        if (vm.HocVienId <= 0 || vm.ChuongTrinhId <= 0 || vm.TrinhDoBatDauId <= 0 ||
            vm.HinhThucLoaiLopId <= 0 || vm.NgayBatDau == default ||
            ma.Length is < 1 or > 30 || ghiChu.Length > 500 || nhanXet.Length > 500 ||
            vm.SoBuoiDangKy is < 1 or > short.MaxValue ||
            vm.ThanhPhan == null || vm.ThanhPhan.Count > 100)
            return P1KetQua.Loi("Thông tin hợp đồng hoặc trình độ bắt đầu không hợp lệ.");

        bool coTong = vm.DiemTong.HasValue || vm.DiemToiDa.HasValue;
        if (coTong && (!vm.DiemTong.HasValue || !vm.DiemToiDa.HasValue ||
                       !DiemHopLe(vm.DiemTong.Value) || !DiemHopLe(vm.DiemToiDa.Value) ||
                       vm.DiemToiDa.Value <= 0 || vm.DiemTong.Value > vm.DiemToiDa.Value))
            return P1KetQua.Loi("Điểm tổng và điểm tối đa phải hợp lệ, từ 0 đến điểm tối đa.");
        if (!coTong && (nhanXet.Length > 0 || vm.ThanhPhan.Any(x => x.Diem.HasValue || x.DiemToiDa.HasValue)))
            return P1KetQua.Loi("Nếu nhập điểm thành phần hoặc nhận xét đánh giá, phải nhập cả điểm tổng và điểm tối đa.");

        var diemThanhPhan = vm.ThanhPhan
            .Where(x => x.Diem.HasValue || x.DiemToiDa.HasValue).ToList();
        if (diemThanhPhan.Any(x => !x.Diem.HasValue || !x.DiemToiDa.HasValue ||
                !DiemHopLe(x.Diem!.Value) || !DiemHopLe(x.DiemToiDa!.Value) ||
                x.DiemToiDa.Value <= 0 || x.Diem.Value > x.DiemToiDa.Value) ||
            diemThanhPhan.Select(x => x.ThanhPhanDanhGiaId).Distinct().Count() != diemThanhPhan.Count)
            return P1KetQua.Loi("Điểm thành phần bị thiếu, vượt điểm tối đa hoặc nhập trùng.");

        try
        {
            await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            await KhoaHocVienAsync(vm.HocVienId);

            var hv = await _db.HocViens.SingleOrDefaultAsync(x => x.Id == vm.HocVienId);
            if (hv == null || hv.TrangThai != TrangThaiHocVien.Studying)
                return P1KetQua.Loi("Chỉ tiếp nhận học viên đang học. Trường hợp tạm dừng cần cập nhật trạng thái trước.");
            if (!await _db.ChuongTrinhs.AnyAsync(x => x.Id == vm.ChuongTrinhId) ||
                !await _db.HinhThucLoaiLops.AnyAsync(x => x.Id == vm.HinhThucLoaiLopId))
                return P1KetQua.Loi("Chương trình hoặc hình thức/loại lớp không tồn tại.");
            if (!await _db.TrinhDos.AnyAsync(x => x.Id == vm.TrinhDoBatDauId &&
                x.ChuongTrinhId == vm.ChuongTrinhId))
                return P1KetQua.Loi("Trình độ bắt đầu phải thuộc chương trình trên hợp đồng.");

            var hopDongCu = await _db.HopDongs.IgnoreQueryFilters()
                .Where(x => x.HocVienId == hv.Id && x.DeletedAt == null)
                .Select(x => x.NgayKetThuc).ToListAsync();
            if (hopDongCu.Any(x => !x.HasValue))
                return P1KetQua.Loi("Học viên đang có hợp đồng chưa kết thúc. Phải gia hạn hoặc đổi hợp đồng theo P3.");
            if (hopDongCu.Any(x => x.HasValue && vm.NgayBatDau <= x.Value))
                return P1KetQua.Loi("Ngày bắt đầu hợp đồng mới phải sau ngày kết thúc mọi hợp đồng cũ.");
            if (await _db.HopDongs.IgnoreQueryFilters().AnyAsync(x => x.MaHopDong == ma))
                return P1KetQua.Loi("Mã hợp đồng đã tồn tại.");
            if (await _db.ThanhVienLops.AnyAsync(x => x.HocVienId == hv.Id && !x.NgayRa.HasValue))
                return P1KetQua.Loi("Học viên đang có giai đoạn thành viên lớp chưa kết thúc. Cần kiểm tra P3/P5.");

            var idsThanhPhan = diemThanhPhan.Select(x => x.ThanhPhanDanhGiaId).ToList();
            if (idsThanhPhan.Any(x => x <= 0))
                return P1KetQua.Loi("Thành phần đánh giá không hợp lệ.");
            int soThanhPhanHopLe = await _db.ThanhPhanDanhGias.AsNoTracking()
                .CountAsync(x => idsThanhPhan.Contains(x.Id) && x.ChuongTrinhId == vm.ChuongTrinhId);
            if (soThanhPhanHopLe != idsThanhPhan.Count)
                return P1KetQua.Loi("Một số thành phần đánh giá không thuộc chương trình hợp đồng.");

            var luc = LucNay();
            var hd = new HopDong
            {
                MaHopDong = ma, HocVienId = hv.Id, ChuongTrinhId = vm.ChuongTrinhId,
                HinhThucLoaiLopId = vm.HinhThucLoaiLopId, NgayBatDau = vm.NgayBatDau,
                NgayKetThuc = null, CreatedAt = luc
            };
            _db.HopDongs.Add(hd);
            hv.TrinhDoId = vm.TrinhDoBatDauId;
            hv.UpdatedAt = luc;
            await _db.SaveChangesAsync(); // Lay hd.Id, van trong transaction.

            _db.SoCaiSoBuois.Add(new SoCaiSoBuoi
            {
                HopDongId = hd.Id, NguoiGhiId = actorId,
                LoaiDong = LoaiDongSoCai.Register,
                SoBuoi = checked((short)vm.SoBuoiDangKy),
                NgayGhi = HomNay(), GhiChu = ghiChu.Length > 0 ? ghiChu : null,
                CreatedAt = luc
            });

            if (coTong)
            {
                var kq = new KetQuaDanhGia
                {
                    HocVienId = hv.Id, TrinhDoId = vm.TrinhDoBatDauId,
                    NguoiGhiId = actorId, Loai = LoaiDanhGia.Entry,
                    NgayDanhGia = HomNay(), Diem = vm.DiemTong!.Value,
                    DiemToiDa = vm.DiemToiDa!.Value,
                    NhanXet = nhanXet.Length > 0 ? nhanXet : null,
                    CreatedAt = luc
                };
                foreach (var tp in diemThanhPhan)
                    kq.ChiTietKetQuaDanhGias.Add(new ChiTietKetQuaDanhGia
                    {
                        ThanhPhanDanhGiaId = tp.ThanhPhanDanhGiaId,
                        Diem = tp.Diem!.Value, DiemToiDa = tp.DiemToiDa!.Value
                    });
                _db.KetQuaDanhGias.Add(kq);
            }

            _db.NhatKyThaoTacs.Add(new NhatKyThaoTac
            {
                NguoiThucHienId = actorId,
                HanhDong = "P1 - Tiếp nhận và đăng ký học",
                DoiTuong = "hop_dong", MaDoiTuong = hd.Id.ToString(),
                ThoiDiem = luc,
                ChiTiet = JsonSerializer.Serialize(new
                {
                    hocVienId = hv.Id, hopDongId = hd.Id, maHopDong = ma,
                    vm.ChuongTrinhId, vm.HinhThucLoaiLopId,
                    vm.TrinhDoBatDauId, vm.NgayBatDau, vm.SoBuoiDangKy,
                    coDanhGiaDauVao = coTong,
                    soThanhPhanDaNhap = diemThanhPhan.Count
                })
            });
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return P1KetQua.Dat("Đã ghi hợp đồng, sổ cái, trình độ bắt đầu" +
                (coTong ? " và đánh giá đầu vào" : "") + " trong một lần lưu.", hd.Id);
        }
        catch (DbUpdateException ex)
        {
            _logger.LogWarning(ex, "P1: bi CSDL tu choi dang ky / diem dau vao");
            return P1KetQua.Loi("CSDL từ chối ghi; kiểm tra mã hợp đồng, ràng buộc điểm hoặc dữ liệu vừa thay đổi.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "P1: loi tiep nhan hoc vien {HocVienId}", vm.HocVienId);
            return P1KetQua.Loi("Không thể tiếp nhận học viên; transaction chưa được xác nhận lưu.");
        }
    }
}
