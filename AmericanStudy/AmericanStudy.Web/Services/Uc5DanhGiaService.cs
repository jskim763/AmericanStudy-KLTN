using System.Data;
using System.Text.Json;
using AmericanStudy.Web.Data;
using AmericanStudy.Web.Models.Entities;
using AmericanStudy.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace AmericanStudy.Web.Services;

// FR27, FR45 / BR07, BR22. Khong sua tien do, trinh do hay so du hop dong.
public sealed class Uc5DanhGiaService
{
    private readonly AmericanStudyDbContext _db;
    private readonly TimeProvider _clock;
    private readonly ILogger<Uc5DanhGiaService> _logger;

    public Uc5DanhGiaService(AmericanStudyDbContext db, TimeProvider clock,
        ILogger<Uc5DanhGiaService> logger)
    {
        _db = db;
        _clock = clock;
        _logger = logger;
    }

    private DateTime BayGio() => _clock.GetUtcNow().ToOffset(TimeSpan.FromHours(7)).DateTime;
    public DateOnly HomNay() => DateOnly.FromDateTime(BayGio());
    private static bool DiemHopLe(decimal? diem) => diem.HasValue &&
        diem.Value >= 0 && diem.Value <= 9999.99m &&
        decimal.Round(diem.Value, 2) == diem.Value;

    public async Task<Uc5BangDiemVm?> LayBangDiemAsync(long hocVienId)
    {
        var hv = await _db.HocViens.AsNoTracking()
            .Where(x => x.Id == hocVienId)
            .Select(x => new { x.Id, x.MaHocVien, x.HoTen })
            .SingleOrDefaultAsync();
        if (hv == null) return null;

        var vm = new Uc5BangDiemVm
        {
            HocVienId = hv.Id, MaHocVien = hv.MaHocVien, HoTen = hv.HoTen
        };
        var ds = await _db.KetQuaDanhGias.AsNoTracking()
            .Where(x => x.HocVienId == hocVienId)
            .Include(x => x.TrinhDo).ThenInclude(x => x.ChuongTrinh)
            .Include(x => x.ChiTietKetQuaDanhGias)
            .OrderByDescending(x => x.NgayDanhGia).ThenByDescending(x => x.Id)
            .ToListAsync();
        var ctIds = ds.Select(x => x.TrinhDo.ChuongTrinhId).Distinct().ToList();
        var thanhPhans = await _db.ThanhPhanDanhGias.AsNoTracking()
            .Where(x => ctIds.Contains(x.ChuongTrinhId))
            .OrderBy(x => x.ThuTu).ThenBy(x => x.Id).ToListAsync();

        foreach (var kq in ds)
        {
            var phieu = new Uc5PhieuDiemVm
            {
                Id = kq.Id, NgayDanhGia = kq.NgayDanhGia,
                Loai = kq.Loai, ChuongTrinh = kq.TrinhDo.ChuongTrinh.TenChuongTrinh,
                TrinhDo = kq.TrinhDo.TenTrinhDo,
                Diem = kq.Diem, DiemToiDa = kq.DiemToiDa,
                NhanXet = kq.NhanXet
            };
            var daNhap = kq.ChiTietKetQuaDanhGias
                .ToDictionary(x => x.ThanhPhanDanhGiaId);
            foreach (var tp in thanhPhans.Where(x => x.ChuongTrinhId == kq.TrinhDo.ChuongTrinhId))
            {
                daNhap.TryGetValue(tp.Id, out var chiTiet);
                phieu.ThanhPhan.Add(new Uc5ChiTietDiemVm
                {
                    TenThanhPhan = tp.TenThanhPhan, ThuTu = tp.ThuTu,
                    Diem = chiTiet?.Diem, DiemToiDa = chiTiet?.DiemToiDa
                });
            }
            vm.PhieuDiems.Add(phieu);
        }
        return vm;
    }

    // Co the ghi diem cuoi khoa cho trinh do hien tai hoac trinh do da hoc trong lich su.
    // Diem khong bat buoc du 15 buoi va KHONG dung de xac nhan len trinh do (BR07).
    public async Task<List<Uc5TrinhDoChonVm>> LayTrinhDoChoPhepAsync(long hocVienId)
    {
        var idHienTai = await _db.HocViens.AsNoTracking()
            .Where(x => x.Id == hocVienId)
            .Select(x => x.TrinhDoId).SingleOrDefaultAsync();
        var ids = await _db.ThanhVienLops.AsNoTracking()
            .Where(x => x.HocVienId == hocVienId)
            .Select(x => x.LopHoc.TrinhDoId).Distinct().ToListAsync();
        if (idHienTai.HasValue) ids.Add(idHienTai.Value);
        ids = ids.Distinct().ToList();
        // Trinh do co lich su lop hoac hien tai, va da tung co hop dong cung chuong trinh.
        return await _db.TrinhDos.AsNoTracking()
            .Where(x => ids.Contains(x.Id) && _db.HopDongs.Any(h =>
                h.HocVienId == hocVienId && h.ChuongTrinhId == x.ChuongTrinhId))
            .OrderBy(x => x.ChuongTrinh.MaChuongTrinh).ThenBy(x => x.ThuTu)
            .Select(x => new Uc5TrinhDoChonVm
            {
                Id = x.Id, ChuongTrinhId = x.ChuongTrinhId,
                TenHienThi = x.ChuongTrinh.TenChuongTrinh + " - " + x.TenTrinhDo
            }).ToListAsync();
    }

    public async Task NapFormAsync(Uc5GhiCuoiKhoaVm vm)
    {
        var hv = await _db.HocViens.AsNoTracking()
            .Where(x => x.Id == vm.HocVienId)
            .Select(x => new { x.MaHocVien, x.HoTen })
            .SingleOrDefaultAsync();
        vm.MaHocVien = hv?.MaHocVien ?? "";
        vm.HoTen = hv?.HoTen ?? "";
        vm.TrinhDos = hv == null ? new() : await LayTrinhDoChoPhepAsync(vm.HocVienId);

        var daNhap = (vm.ThanhPhan ?? new()).GroupBy(x => x.ThanhPhanDanhGiaId)
            .ToDictionary(x => x.Key, x => x.First());
        vm.ThanhPhan = await _db.ThanhPhanDanhGias.AsNoTracking()
            .OrderBy(x => x.ChuongTrinhId).ThenBy(x => x.ThuTu)
            .Select(x => new Uc5DiemThanhPhanNhapVm
            {
                ThanhPhanDanhGiaId = x.Id,
                ChuongTrinhId = x.ChuongTrinhId,
                TenThanhPhan = x.TenThanhPhan
            }).ToListAsync();
        foreach (var tp in vm.ThanhPhan)
        {
            if (daNhap.TryGetValue(tp.ThanhPhanDanhGiaId, out var c))
            {
                tp.Diem = c.Diem;
                tp.DiemToiDa = c.DiemToiDa;
            }
        }
    }

    public async Task<Uc5KetQuaLuu> GhiCuoiKhoaAsync(Uc5GhiCuoiKhoaVm vm, long actorId)
    {
        var nhanXet = (vm.NhanXet ?? "").Trim();
        var ds = vm.ThanhPhan ?? new();
        if (vm.HocVienId <= 0 || vm.TrinhDoId <= 0 || vm.NgayDanhGia == default ||
            vm.NgayDanhGia > HomNay() || !DiemHopLe(vm.Diem) ||
            !DiemHopLe(vm.DiemToiDa) || vm.DiemToiDa!.Value <= 0 ||
            vm.Diem!.Value > vm.DiemToiDa.Value || nhanXet.Length > 500 || ds.Count > 100)
            return Uc5KetQuaLuu.Loi("Ngày đánh giá không được ở tương lai; điểm tổng phải từ 0 đến điểm tối đa, tối đa 2 chữ số thập phân.");

        var coDiem = ds.Where(x => x.Diem.HasValue || x.DiemToiDa.HasValue).ToList();
        if (coDiem.Any(x => x.ThanhPhanDanhGiaId <= 0 || !DiemHopLe(x.Diem) ||
            !DiemHopLe(x.DiemToiDa) || x.DiemToiDa!.Value <= 0 ||
            x.Diem!.Value > x.DiemToiDa.Value) ||
            coDiem.Select(x => x.ThanhPhanDanhGiaId).Distinct().Count() != coDiem.Count)
            return Uc5KetQuaLuu.Loi("Điểm thành phần thiếu cặp điểm, vượt điểm tối đa hoặc nhập trùng.");

        try
        {
            await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            // Chung khoa voi UC2/P1 de trinh do/hop dong khong doi giua luc ghi.
            var resource = $"uc2:hv:{vm.HocVienId}";
            await _db.Database.ExecuteSqlInterpolatedAsync($@"
DECLARE @result int;
EXEC @result = sys.sp_getapplock
    @Resource = {resource}, @LockMode = N'Exclusive',
    @LockOwner = N'Transaction', @LockTimeout = 10000;
IF @result < 0 THROW 51311, N'Khong khoa duoc hoc vien UC5.', 1;");

            var hv = await _db.HocViens.AsNoTracking()
                .SingleOrDefaultAsync(x => x.Id == vm.HocVienId);
            if (hv == null) return Uc5KetQuaLuu.Loi("Học viên không tồn tại.");
            var td = await _db.TrinhDos.AsNoTracking()
                .SingleOrDefaultAsync(x => x.Id == vm.TrinhDoId);
            if (td == null) return Uc5KetQuaLuu.Loi("Trình độ không tồn tại.");

            var duocPhep = await LayTrinhDoChoPhepAsync(vm.HocVienId);
            if (!duocPhep.Any(x => x.Id == vm.TrinhDoId))
                return Uc5KetQuaLuu.Loi("Trình độ đánh giá phải thuộc chương trình đã đăng ký và đã học/đang học.");

            // Ngay danh gia phai khong truoc ngay bat dau hop dong cua chuong trinh.
            bool coHopDongTaiNgay = await _db.HopDongs.AnyAsync(x =>
                x.HocVienId == hv.Id && x.ChuongTrinhId == td.ChuongTrinhId &&
                x.NgayBatDau <= vm.NgayDanhGia);
            if (!coHopDongTaiNgay)
                return Uc5KetQuaLuu.Loi("Ngày đánh giá phải từ ngày bắt đầu hợp đồng của chương trình.");

            var ids = coDiem.Select(x => x.ThanhPhanDanhGiaId).ToList();
            int soThanhPhan = await _db.ThanhPhanDanhGias.AsNoTracking()
                .CountAsync(x => ids.Contains(x.Id) && x.ChuongTrinhId == td.ChuongTrinhId);
            if (soThanhPhan != ids.Count)
                return Uc5KetQuaLuu.Loi("Thành phần điểm không thuộc chương trình của trình độ được đánh giá.");

            var luc = BayGio();
            var kq = new KetQuaDanhGia
            {
                HocVienId = hv.Id, TrinhDoId = td.Id, NguoiGhiId = actorId,
                Loai = LoaiDanhGia.Final, NgayDanhGia = vm.NgayDanhGia,
                Diem = vm.Diem.Value, DiemToiDa = vm.DiemToiDa.Value,
                NhanXet = nhanXet.Length > 0 ? nhanXet : null,
                CreatedAt = luc
            };
            foreach (var tp in coDiem)
                kq.ChiTietKetQuaDanhGias.Add(new ChiTietKetQuaDanhGia
                {
                    ThanhPhanDanhGiaId = tp.ThanhPhanDanhGiaId,
                    Diem = tp.Diem!.Value, DiemToiDa = tp.DiemToiDa!.Value
                });
            _db.KetQuaDanhGias.Add(kq);
            await _db.SaveChangesAsync();

            _db.NhatKyThaoTacs.Add(new NhatKyThaoTac
            {
                NguoiThucHienId = actorId,
                HanhDong = "UC5 - Ghi kết quả đánh giá cuối khóa",
                DoiTuong = "ket_qua_danh_gia", MaDoiTuong = kq.Id.ToString(),
                ThoiDiem = luc,
                ChiTiet = JsonSerializer.Serialize(new
                {
                    hocVienId = hv.Id, trinhDoId = td.Id, ketQuaId = kq.Id,
                    ngayDanhGia = vm.NgayDanhGia, diem = vm.Diem.Value,
                    diemToiDa = vm.DiemToiDa.Value, soThanhPhan = coDiem.Count
                })
            });
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return Uc5KetQuaLuu.Dat("Đã lưu đánh giá cuối khóa và điểm thành phần trong một transaction; không thay đổi trình độ hay số dư.", kq.Id);
        }
        catch (DbUpdateException ex)
        {
            _logger.LogWarning(ex, "UC5: CSDL tu choi ket qua cuoi khoa cho {HocVienId}", vm.HocVienId);
            return Uc5KetQuaLuu.Loi("CSDL từ chối ghi kết quả; không có phiếu điểm nào được xác nhận.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "UC5: khong ghi duoc danh gia cho {HocVienId}", vm.HocVienId);
            return Uc5KetQuaLuu.Loi("Không lưu được đánh giá cuối khóa; transaction chưa được xác nhận.");
        }
    }
}
