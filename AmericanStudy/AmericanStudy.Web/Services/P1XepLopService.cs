using System.Data;
using System.Text.Json;
using AmericanStudy.Web.Data;
using AmericanStudy.Web.Models.Entities;
using AmericanStudy.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace AmericanStudy.Web.Services;

// P1 / BR15, BR18: chi xep hoc vien CHUA CO lop chinh dang mo.
// Chuyen lop hay dong giai doan cu thuoc P5, doi hop dong thuoc P3.
public sealed class P1XepLopService
{
    private readonly AmericanStudyDbContext _db;
    private readonly TimeProvider _clock;
    private readonly ILogger<P1XepLopService> _logger;

    public P1XepLopService(AmericanStudyDbContext db, TimeProvider clock,
        ILogger<P1XepLopService> logger)
    {
        _db = db;
        _clock = clock;
        _logger = logger;
    }

    private DateTime LucNay() => _clock.GetUtcNow().ToOffset(TimeSpan.FromHours(7)).DateTime;
    private DateOnly HomNay() => DateOnly.FromDateTime(LucNay());
    private async Task KhoaAsync(string resource)
    {
        await _db.Database.ExecuteSqlInterpolatedAsync($@"
DECLARE @result int;
EXEC @result = sys.sp_getapplock
    @Resource = {resource},
    @LockMode = N'Exclusive', @LockOwner = N'Transaction', @LockTimeout = 10000;
IF @result < 0 THROW 51302, N'Khong khoa duoc du lieu xep lop P1.', 1;");
    }

    public async Task<P1TimLopVm?> TimLopAsync(long hocVienId, DateOnly? ngayDuKien)
    {
        var hv = await _db.HocViens.AsNoTracking()
            .Include(x => x.TrinhDo)
            .SingleOrDefaultAsync(x => x.Id == hocVienId);
        if (hv == null) return null;

        var ngay = ngayDuKien ?? HomNay();
        if (ngay < HomNay()) ngay = HomNay();
        var hd = await _db.HopDongs.AsNoTracking()
            .Include(x => x.ChuongTrinh).Include(x => x.HinhThucLoaiLop)
            .Where(x => x.HocVienId == hv.Id && x.NgayKetThuc == null)
            .SingleOrDefaultAsync();
        var lichRanh = await _db.LichRanhHocViens.AsNoTracking()
            .Where(x => x.HocVienId == hv.Id).ToListAsync();

        var vm = new P1TimLopVm
        {
            HocVienId = hv.Id, MaHocVien = hv.MaHocVien,
            HoTen = hv.HoTen, TrangThai = hv.TrangThai,
            MaHopDong = hd?.MaHopDong ?? "",
            TrinhDoId = hv.TrinhDoId,
            TrinhDoKhopHopDong = hv.TrinhDoId.HasValue && hd != null &&
                hv.TrinhDo?.ChuongTrinhId == hd.ChuongTrinhId,
            TenTrinhDo = hv.TrinhDo?.TenTrinhDo ?? "Chưa xác định",
            NgayBatDauHopDong = hd?.NgayBatDau,
            CoLopChinhDangMo = await _db.ThanhVienLops.AsNoTracking()
                .AnyAsync(x => x.HocVienId == hv.Id && !x.NgayRa.HasValue),
            SoKhungLichRanh = lichRanh.Count,
            NgayVaoDuKien = ngay
        };

        if (hv.TrangThai != TrangThaiHocVien.Studying || hd == null ||
            !hv.TrinhDoId.HasValue ||
            !vm.TrinhDoKhopHopDong ||
            vm.CoLopChinhDangMo)
            return vm;

        var dsLop = await _db.LopHocs.AsNoTracking()
            .Include(x => x.HinhThucLoaiLop)
            .Where(x => x.TrangThai == TrangThaiLopHoc.Active &&
                x.TrinhDoId == hv.TrinhDoId &&
                x.HinhThucLoaiLopId == hd.HinhThucLoaiLopId &&
                x.NgayXacNhanLenTrinhDo == null)
            .OrderBy(x => x.NgayBatDau).ThenBy(x => x.MaLop)
            .Take(100).ToListAsync();

        foreach (var lop in dsLop)
        {
            var ngayVao = ngay > lop.NgayBatDau ? ngay : lop.NgayBatDau;
            if (hd.NgayBatDau > ngayVao) ngayVao = hd.NgayBatDau;
            var row = await DanhGiaLopAsync(hv.Id, hd, lop, lichRanh, ngayVao);
            vm.LopDeXuat.Add(row);
        }
        return vm;
    }

    private async Task<P1LopDeXuatVm> DanhGiaLopAsync(
        long hocVienId, HopDong hd, LopHoc lop,
        IReadOnlyList<LichRanhHocVien> lichRanh, DateOnly ngayVao)
    {
        var row = new P1LopDeXuatVm
        {
            LopHocId = lop.Id, MaLop = lop.MaLop,
            HinhThuc = lop.HinhThucLoaiLop.HinhThuc,
            LoaiLop = lop.HinhThucLoaiLop.Loai,
            NgayVaoDeXuat = ngayVao,
            SucChua = lop.HinhThucLoaiLop.SucChua
        };
        if (lop.TrangThai != TrangThaiLopHoc.Active ||
            lop.NgayXacNhanLenTrinhDo.HasValue)
            row.LyDoKhongDat.Add("Lớp đã đóng hoặc đã xác nhận lên trình độ.");
        if (lop.TrinhDoId == 0 || lop.TrinhDoId !=
            (await _db.HocViens.AsNoTracking().Where(x => x.Id == hocVienId)
                .Select(x => x.TrinhDoId).SingleAsync()))
            row.LyDoKhongDat.Add("Trình độ không khớp.");
        if (lop.HinhThucLoaiLopId != hd.HinhThucLoaiLopId ||
            hd.ChuongTrinhId != (await _db.TrinhDos.AsNoTracking()
                .Where(t => t.Id == lop.TrinhDoId)
                .Select(t => t.ChuongTrinhId).SingleAsync()))
            row.LyDoKhongDat.Add("Chương trình/hình thức/loại lớp không khớp hợp đồng.");
        if (ngayVao < lop.NgayBatDau || ngayVao < hd.NgayBatDau ||
            (hd.NgayKetThuc.HasValue && ngayVao > hd.NgayKetThuc.Value))
            row.LyDoKhongDat.Add("Ngày vào lớp nằm ngoài ngày bắt đầu lớp hoặc hiệu lực hợp đồng.");
        if (ngayVao < HomNay())
            row.LyDoKhongDat.Add("Không tạo giai đoạn xếp lớp lùi về trước ngày hiện tại.");

        var caHocs = await _db.CaHocs.AsNoTracking()
            .Where(x => x.LopHocId == lop.Id).ToListAsync();
        if (caHocs.Count == 0)
            row.LyDoKhongDat.Add("Lớp chưa có ca học.");
        var khongKhop = caHocs.Where(c => !lichRanh.Any(r =>
            r.Thu == c.Thu && r.GioBatDau <= c.GioBatDau && r.GioKetThuc >= c.GioKetThuc))
            .ToList();
        row.LichRanhKhop = caHocs.Count > 0 && khongKhop.Count == 0;
        if (khongKhop.Count > 0)
            row.LyDoKhongDat.Add("Lịch rảnh chưa bao phủ tất cả ca: " +
                string.Join(", ", khongKhop.Select(c =>
                    $"thứ {c.Thu}, {c.GioBatDau:HH:mm}-{c.GioKetThuc:HH:mm}")));

        var buois = await _db.BuoiHocs.AsNoTracking()
            .Where(x => x.CaGoc.LopHocId == lop.Id &&
                x.LoaiBuoi == LoaiBuoiHoc.Regular)
            .Select(x => new { x.Id, x.Ngay, x.TrangThai, x.BaiHocId,
                KyNangId = x.CaGoc.KyNangId }).ToListAsync();
        var buoiConLai = buois.Where(b => b.TrangThai == TrangThaiBuoiHoc.Pending &&
            b.Ngay >= ngayVao).ToList();
        if (caHocs.Any(c => !buoiConLai.Any(b => b.KyNangId == c.KyNangId)))
            row.LyDoKhongDat.Add("Không còn buổi theo lịch chưa chốt cho đủ các kỹ năng từ ngày vào.");
        var ngayCuoi = buois.Count > 0 ? buois.Max(b => b.Ngay) : ngayVao;

        var thanhViens = await _db.ThanhVienLops.AsNoTracking()
            .Where(x => x.LopHocId == lop.Id).ToListAsync();
        row.SiSo = thanhViens.Count(m => m.NgayVao <= ngayVao &&
            (!m.NgayRa.HasValue || m.NgayRa.Value > ngayVao));
        var mocNgay = thanhViens.Where(m => m.NgayVao >= ngayVao && m.NgayVao <= ngayCuoi)
            .Select(m => m.NgayVao).Append(ngayVao).Distinct();
        // Hoc vien moi chiem cho tu ngay vao den het lich; tinh ca cho du kien tuong lai.
        row.ConCho = mocNgay.All(d => thanhViens.Count(m => m.NgayVao <= d &&
            (!m.NgayRa.HasValue || m.NgayRa.Value > d)) < row.SucChua);
        if (!row.ConCho)
            row.LyDoKhongDat.Add("Hết chỗ ở ngày vào hoặc giai đoạn dự kiến tiếp theo.");

        var daDay = buois.Where(b => b.TrangThai == TrangThaiBuoiHoc.Locked &&
            b.Ngay < ngayVao).ToList();
        row.SoBuoiDaChotTruocNgayVao = daDay.Count;
        if (daDay.Any(x => x.BaiHocId.HasValue))
        {
            var daHocIds = await _db.LuotThamDus.AsNoTracking()
                .Where(x => x.HocVienId == hocVienId && x.CoMat == true &&
                    x.BuoiHoc.TrangThai == TrangThaiBuoiHoc.Locked)
                .Select(x => x.BaiHocMucTieuId ?? x.BuoiHoc.BaiHocId)
                .ToListAsync();
            var daHocSet = daHocIds.Where(x => x.HasValue)
                .Select(x => x!.Value).ToHashSet();
            var thieuIds = daDay.Where(x => x.BaiHocId.HasValue &&
                !daHocSet.Contains(x.BaiHocId.Value))
                .Select(x => x.BaiHocId!.Value).Distinct().ToList();
            if (thieuIds.Count > 0)
            {
                var baiHocs = await _db.BaiHocs.AsNoTracking()
                    .Include(x => x.KyNang)
                    .Where(x => thieuIds.Contains(x.Id))
                    .OrderBy(x => x.KyNang.ThuTu).ThenBy(x => x.SoThuTu)
                    .ToListAsync();
                row.BaiConThieu = string.Join("; ", baiHocs.Select(b =>
                    $"{b.KyNang.TenKyNang} - bài {b.SoThuTu}"));
            }
        }
        return row;
    }

    public async Task<P1KetQua> XepLopAsync(P1XepLopVm vm, long actorId)
    {
        if (vm.HocVienId <= 0 || vm.LopHocId <= 0 || vm.NgayVao == default ||
            !vm.XacNhanLichRanh)
            return P1KetQua.Loi("Chọn lớp, ngày vào và xác nhận lịch rảnh trước khi xếp.");
        try
        {
            await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            // Dung cung khoa dang ky UC2/P1, sau do khoa rieng lop de tranh vuot si so.
            await KhoaAsync($"uc2:hv:{vm.HocVienId}");
            await KhoaAsync($"p1:lop:{vm.LopHocId}");
            var hv = await _db.HocViens.AsNoTracking().SingleOrDefaultAsync(x => x.Id == vm.HocVienId);
            if (hv == null || hv.TrangThai != TrangThaiHocVien.Studying || !hv.TrinhDoId.HasValue)
                return P1KetQua.Loi("Học viên phải đang học và đã có trình độ bắt đầu.");
            var hd = await _db.HopDongs.AsNoTracking()
                .Where(x => x.HocVienId == vm.HocVienId && x.NgayKetThuc == null)
                .SingleOrDefaultAsync();
            if (hd == null)
                return P1KetQua.Loi("Chưa có hợp đồng đang mở. Phải tiếp nhận/đăng ký trước.");
            if (await _db.ThanhVienLops.AnyAsync(x => x.HocVienId == hv.Id &&
                !x.NgayRa.HasValue))
                return P1KetQua.Loi("Đã có lớp chính chưa kết thúc. Chuyển lớp phải qua P5.");
            if (await _db.ThanhVienLops.AnyAsync(x => x.HocVienId == hv.Id &&
                (!x.NgayRa.HasValue || x.NgayRa.Value > vm.NgayVao)))
                return P1KetQua.Loi("Ngày vào bị chồng một giai đoạn thành viên lớp cũ.");

            var lop = await _db.LopHocs.AsNoTracking()
                .Include(x => x.HinhThucLoaiLop)
                .SingleOrDefaultAsync(x => x.Id == vm.LopHocId);
            if (lop == null)
                return P1KetQua.Loi("Lớp không tồn tại hoặc đã xóa.");
            var lichRanh = await _db.LichRanhHocViens.AsNoTracking()
                .Where(x => x.HocVienId == hv.Id).ToListAsync();
            var danhGia = await DanhGiaLopAsync(hv.Id, hd, lop, lichRanh, vm.NgayVao);
            if (!danhGia.DuDieuKien)
                return P1KetQua.Loi("Không thể xếp lớp: " + string.Join(" ", danhGia.LyDoKhongDat));
            if (danhGia.SoBuoiDaChotTruocNgayVao > 0 && !vm.XacNhanBaiConThieu)
                return P1KetQua.Loi("Lớp đã học dở; cần đối chiếu bài còn thiếu và xác nhận trước khi xếp.");

            var luc = LucNay();
            var thanhVien = new ThanhVienLop
            {
                HocVienId = hv.Id, LopHocId = lop.Id,
                NgayVao = vm.NgayVao, NgayRa = null,
                CreatedAt = luc
            };
            _db.ThanhVienLops.Add(thanhVien);
            await _db.SaveChangesAsync();
            _db.NhatKyThaoTacs.Add(new NhatKyThaoTac
            {
                NguoiThucHienId = actorId,
                HanhDong = "P1 - Xếp học viên vào lớp",
                DoiTuong = "thanh_vien_lop",
                MaDoiTuong = thanhVien.Id.ToString(),
                ThoiDiem = luc,
                ChiTiet = JsonSerializer.Serialize(new
                {
                    hv.Id, lopHocId = lop.Id, lop.MaLop,
                    ngayVao = vm.NgayVao, hopDongId = hd.Id,
                    vm.XacNhanLichRanh, vm.XacNhanBaiConThieu,
                    danhGia.SoBuoiDaChotTruocNgayVao,
                    danhGia.BaiConThieu
                })
            });
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return P1KetQua.Dat("Đã xếp học viên vào lớp; ghi giai đoạn thành viên và nhật ký.", thanhVien.Id);
        }
        catch (DbUpdateException ex)
        {
            _logger.LogWarning(ex, "P1: CSDL tu choi xep hoc vien {HocVienId}", vm.HocVienId);
            return P1KetQua.Loi("CSDL từ chối xếp lớp do ràng buộc hoặc dữ liệu thay đổi đồng thời.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "P1: loi xep hoc vien {HocVienId}", vm.HocVienId);
            return P1KetQua.Loi("Không thể xếp học viên; transaction chưa được xác nhận lưu.");
        }
    }
}
