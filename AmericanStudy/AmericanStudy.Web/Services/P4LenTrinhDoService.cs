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

// P4 / BR08, FR15 - Dot 1. Doi chieu so buoi cua LOP theo TUNG ky nang.
// Xac nhan chi ghi lop_hoc.ngay_xac_nhan_len_trinh_do + nhat_ky;
// KHONG doi trinh do hoc vien, KHONG chuyen thanh vien, KHONG mo khoa Advanced.
public sealed class P4LenTrinhDoService
{
    private readonly AmericanStudyDbContext _db;
    private readonly TrainingTestClock _testClock;
    private readonly ILogger<P4LenTrinhDoService> _logger;

    public P4LenTrinhDoService(AmericanStudyDbContext db, TrainingTestClock testClock,
        ILogger<P4LenTrinhDoService> logger)
    {
        _db = db;
        _testClock = testClock;
        _logger = logger;
    }

    private DateTime LucNay() => _testClock.BusinessNowVn;
    private DateOnly HomNay() => DateOnly.FromDateTime(LucNay());

    private async Task KhoaAsync(string resource)
    {
        await _db.Database.ExecuteSqlInterpolatedAsync($@"
DECLARE @result int;
EXEC @result = sys.sp_getapplock @Resource = {resource},
    @LockMode = N'Exclusive', @LockOwner = N'Transaction', @LockTimeout = 10000;
IF @result < 0 THROW 51840, N'Khong lay duoc khoa P4.', 1;");
    }

    private async Task<bool> NhanVienHopLeAsync(long actorId) =>
        await (from u in _db.Users.AsNoTracking()
               join ur in _db.UserRoles.AsNoTracking() on u.Id equals ur.UserId
               join r in _db.Roles.AsNoTracking() on ur.RoleId equals r.Id
               where u.Id == actorId && u.TrangThai == TrangThaiTaiKhoan.Active && r.Name == "staff"
               select u.Id).AnyAsync();

    public async Task<P4DanhSachVm> LayDanhSachAsync(string? tuKhoa)
    {
        var key = (tuKhoa ?? "").Trim();
        if (key.Length > 100) key = key[..100];
        var query = _db.LopHocs.AsNoTracking().Where(x => x.DeletedAt == null);
        if (key.Length > 0)
            query = query.Where(x => x.MaLop.Contains(key) ||
                x.TrinhDo.TenTrinhDo.Contains(key));
        var ids = await query.OrderByDescending(x => x.NgayBatDau)
            .ThenBy(x => x.MaLop).Select(x => x.Id).Take(80).ToListAsync();
        var result = new P4DanhSachVm { TuKhoa = key };
        foreach (var id in ids)
        {
            var chiTiet = await LayChiTietAsync(id);
            if (chiTiet != null) result.DanhSach.Add(chiTiet);
        }
        return result;
    }

    public async Task<P4LopChiTietVm?> LayChiTietAsync(long lopHocId)
    {
        if (lopHocId <= 0) return null;
        var now = LucNay();
        var day = DateOnly.FromDateTime(now);
        var lop = await _db.LopHocs.AsNoTracking()
            .Include(x => x.TrinhDo).ThenInclude(x => x.ChuongTrinh)
            .SingleOrDefaultAsync(x => x.Id == lopHocId);
        if (lop == null) return null;

        var kyNangs = await _db.KyNangs.AsNoTracking()
            .Where(x => x.ChuongTrinhId == lop.TrinhDo.ChuongTrinhId)
            .OrderBy(x => x.ThuTu).ThenBy(x => x.Id).ToListAsync();
        var caHocs = await _db.CaHocs.AsNoTracking()
            .Where(x => x.LopHocId == lopHocId).OrderBy(x => x.Id).ToListAsync();
        var buois = await _db.BuoiHocs.AsNoTracking()
            .Where(x => x.CaGoc.LopHocId == lopHocId)
            .OrderBy(x => x.Id).ToListAsync();
        var thanhViens = await _db.ThanhVienLops.AsNoTracking()
            .Include(x => x.HocVien)
            .Where(x => x.LopHocId == lopHocId &&
                (!x.NgayRa.HasValue || x.NgayRa > day))
            .OrderBy(x => x.NgayVao).ThenBy(x => x.Id).ToListAsync();
        var next = lop.TrinhDo.LaTrinhDoCuoi ? null :
            await _db.TrinhDos.AsNoTracking()
                .Where(x => x.ChuongTrinhId == lop.TrinhDo.ChuongTrinhId &&
                    x.ThuTu > lop.TrinhDo.ThuTu)
                .OrderBy(x => x.ThuTu).FirstOrDefaultAsync();

        var vm = new P4LopChiTietVm
        {
            LopHocId = lop.Id,
            MaLop = lop.MaLop,
            TenChuongTrinh = lop.TrinhDo.ChuongTrinh.TenChuongTrinh,
            TenTrinhDo = lop.TrinhDo.TenTrinhDo,
            TenTrinhDoTiepTheo = next?.TenTrinhDo ?? "",
            CoTrinhDoTiepTheo = next != null,
            LaTrinhDoCuoi = lop.TrinhDo.LaTrinhDoCuoi,
            TrangThaiLop = lop.TrangThai,
            DaXoaMem = lop.DeletedAt.HasValue,
            NgayBatDau = lop.NgayBatDau,
            NgayDoiChieu = day,
            NgayDaXacNhan = lop.NgayXacNhanLenTrinhDo,
            SoThanhVienHienTai = thanhViens.Count(x => x.NgayVao <= day),
            SoThanhVienChoVao = thanhViens.Count(x => x.NgayVao > day),
            CoBuoiDaChotTrongTuongLai = buois.Any(x =>
                x.TrangThai == TrangThaiBuoiHoc.Locked &&
                x.Ngay.ToDateTime(x.GioBatDau) > now)
        };

        var caTheoKyNang = caHocs.GroupBy(x => x.KyNangId)
            .ToDictionary(x => x.Key, x => x.ToList());
        vm.DuCaDungKyNang = kyNangs.Count > 0 && caHocs.Count == kyNangs.Count &&
            kyNangs.All(x => caTheoKyNang.TryGetValue(x.Id, out var ca) && ca.Count == 1);

        foreach (var kn in kyNangs)
        {
            var idCa = caTheoKyNang.TryGetValue(kn.Id, out var cas)
                ? cas.Select(x => x.Id).ToHashSet() : new HashSet<long>();
            var regular = buois.Where(x => idCa.Contains(x.CaHocId) &&
                x.LoaiBuoi == LoaiBuoiHoc.Regular).ToList();
            vm.KyNangs.Add(new P4KyNangTienDoVm
            {
                KyNangId = kn.Id, TenKyNang = kn.TenKyNang,
                SoCa = idCa.Count,
                SoBuoiTheoLich = regular.Count,
                DaChotHopLeTheoThoiGian = regular.Count(x =>
                    x.TrangThai == TrangThaiBuoiHoc.Locked &&
                    x.Ngay.ToDateTime(x.GioBatDau) <= now),
                DaChotTrongTuongLai = regular.Count(x =>
                    x.TrangThai == TrangThaiBuoiHoc.Locked &&
                    x.Ngay.ToDateTime(x.GioBatDau) > now),
                ChuaChot = regular.Count(x => x.TrangThai == TrangThaiBuoiHoc.Pending),
                DaHuy = regular.Count(x => x.TrangThai == TrangThaiBuoiHoc.Cancelled)
            });
        }

        vm.ThanhViens = thanhViens.Select(x => new P4ThanhVienVm
        {
            HocVienId = x.HocVienId,
            MaHocVien = x.HocVien.MaHocVien,
            HoTen = x.HocVien.HoTen,
            NgayVao = x.NgayVao,
            NgayRa = x.NgayRa,
            TrangThai = x.NgayVao > day ? "Đã xếp - chờ ngày vào" : "Đang ở lớp"
        }).ToList();

        // Doi chieu gia tri GET/POST: server luon tinh lai trong transaction.
        // Chi hash phan lien quan den de xuat/xac nhan LOP (khong la tien do tung HV).
        var source = new StringBuilder();
        source.Append("P4-BR08-dot1-v1|").Append(lop.Id).Append('|')
            .Append(lop.MaLop).Append('|').Append(lop.TrangThai).Append('|')
            .Append(lop.DeletedAt?.ToString("O", CultureInfo.InvariantCulture)).Append('|')
            .Append(lop.TrinhDoId).Append('|').Append(lop.NgayBatDau.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)).Append('|')
            .Append(lop.NgayXacNhanLenTrinhDo?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)).Append('|')
            .Append(day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        foreach (var k in kyNangs)
            source.Append("|K:").Append(k.Id).Append(',').Append(k.ChuongTrinhId)
                .Append(',').Append(k.ThuTu);
        foreach (var ca in caHocs)
            source.Append("|C:").Append(ca.Id).Append(',').Append(ca.KyNangId)
                .Append(',').Append(ca.Thu).Append(',').Append(ca.GioBatDau.ToString("HH:mm:ss", CultureInfo.InvariantCulture))
                .Append(',').Append(ca.GioKetThuc.ToString("HH:mm:ss", CultureInfo.InvariantCulture));
        foreach (var b in buois)
            source.Append("|B:").Append(b.Id).Append(',').Append(b.CaHocId)
                .Append(',').Append(b.Ngay.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))
                .Append(',').Append(b.GioBatDau.ToString("HH:mm:ss", CultureInfo.InvariantCulture))
                .Append(',').Append(b.LoaiBuoi).Append(',').Append(b.TrangThai)
                .Append(',').Append(b.ThoiDiemChot?.ToString("O", CultureInfo.InvariantCulture));
        vm.ChuKyDoiChieu = Convert.ToHexString(SHA256.HashData(
            Encoding.UTF8.GetBytes(source.ToString()))).ToLowerInvariant();
        return vm;
    }

    public async Task<P4KetQua> XacNhanLenTrinhDoAsync(P4XacNhanLopVm input, long actorId)
    {
        if (_testClock.IsLegacyTestMode)
            return P4KetQua.Loi("Không xác nhận P4 khi đang bật đồng hồ giả Time Test.");
        if (input.LopHocId <= 0 || input.ChuKyDoiChieu?.Length != 64 ||
            !input.DaDoiChieuDu15MoiKyNang || !input.DaHieuChuaChuyenHocVien ||
            input.NgayXacNhan != HomNay())
            return P4KetQua.Loi("Cần đối chiếu đủ 15 buổi đã chốt từng kỹ năng, xác nhận phạm vi và dùng ngày thật hôm nay.");
        try
        {
            await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            // Dong bo P5/UC4: khoa dieu hanh lich -> lop P1/P5 -> tung buoi UC4.
            await KhoaAsync("AmericanStudy_UC4_DieuHanh_Lich");
            await KhoaAsync($"p1:lop:{input.LopHocId}");
            var buoiIds = await _db.BuoiHocs.AsNoTracking()
                .Where(x => x.CaGoc.LopHocId == input.LopHocId)
                .OrderBy(x => x.Id).Select(x => x.Id).ToListAsync();
            foreach (var buoiId in buoiIds)
                await KhoaAsync($"AmericanStudy_UC4_Buoi_{buoiId}");

            if (!await NhanVienHopLeAsync(actorId))
                return P4KetQua.Loi("Tài khoản nhân viên không còn hoạt động hoặc không có quyền.");
            var now = LucNay();
            var day = DateOnly.FromDateTime(now);
            if (day != input.NgayXacNhan)
                return P4KetQua.Loi("Ngày đã thay đổi. Tải lại trang để đối chiếu đúng ngày hiện tại.");
            var checkedVm = await LayChiTietAsync(input.LopHocId);
            if (checkedVm == null ||
                !string.Equals(checkedVm.ChuKyDoiChieu, input.ChuKyDoiChieu,
                    StringComparison.OrdinalIgnoreCase))
                return P4KetQua.Loi("Dữ liệu lớp hoặc buổi học đã thay đổi. Tải lại trang, đối chiếu và xác nhận lại.");
            if (!checkedVm.DuDieuKienXacNhanLenTrinhDo)
                return P4KetQua.Loi("Lớp không đủ điều kiện xác nhận lên trình độ BR08. Kiểm tra từng kỹ năng.");

            var lop = await _db.LopHocs.SingleAsync(x => x.Id == input.LopHocId);
            if (lop.TrangThai != TrangThaiLopHoc.Active || lop.DeletedAt.HasValue ||
                lop.NgayXacNhanLenTrinhDo.HasValue)
                return P4KetQua.Loi("Lớp đã đóng, đã xóa hoặc đã được xác nhận P4 trước đó.");
            lop.NgayXacNhanLenTrinhDo = day;
            lop.UpdatedAt = now;
            _db.NhatKyThaoTacs.Add(new NhatKyThaoTac
            {
                NguoiThucHienId = actorId,
                HanhDong = "P4 - Xác nhận lớp đủ điều kiện lên trình độ (BR08)",
                DoiTuong = "lop_hoc", MaDoiTuong = lop.Id.ToString(CultureInfo.InvariantCulture),
                ThoiDiem = now,
                ChiTiet = JsonSerializer.Serialize(new
                {
                    lopHocId = lop.Id, maLop = lop.MaLop, ngayXacNhan = day,
                    trinhDoCu = checkedVm.TenTrinhDo,
                    trinhDoTiepTheo = checkedVm.TenTrinhDoTiepTheo,
                    buoiTheoTungKyNang = checkedVm.KyNangs.Select(x => new
                    {
                        x.KyNangId, x.TenKyNang, daChotDaDienRa = x.DaChotHopLeTheoThoiGian,
                        x.ChuaChot, x.DaHuy
                    }).ToArray(),
                    // Dot 1 KHONG chuyen bat ky hoc vien hay hop dong nao.
                    chuaChuyenHocVien = true, khongTaoLopMoi = true
                })
            });
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return P4KetQua.Dat($"Đã xác nhận lớp {lop.MaLop} đủ điều kiện lên trình độ vào " +
                $"{day:dd/MM/yyyy}. Chưa chuyển học viên; tiếp tục bước P4 xử lý từng học viên.");
        }
        catch (Exception ex) when (ex is DbUpdateException or InvalidOperationException or
            System.Data.Common.DbException)
        {
            _logger.LogWarning(ex, "P4: Xac nhan lop that bai {LopHocId}", input.LopHocId);
            return P4KetQua.Loi("Không thể xác nhận vì dữ liệu thay đổi hoặc không đạt ràng buộc. Chưa ghi giao dịch.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "P4: Loi xac nhan lop {LopHocId}", input.LopHocId);
            return P4KetQua.Loi("Lỗi xác nhận P4. Không tiếp tục thao tác; gửi thông báo cho người kiểm tra.");
        }
    }
}
