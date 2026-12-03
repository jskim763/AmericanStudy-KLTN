using System;
using System.Data;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using AmericanStudy.Web.Data;
using AmericanStudy.Web.Models.Entities;
using AmericanStudy.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace AmericanStudy.Web.Services;

public sealed record Uc5KetQuaXuLyCanhBao(bool ThanhCong, string ThongBao)
{
    public static Uc5KetQuaXuLyCanhBao Dat(string text) => new(true, text);
    public static Uc5KetQuaXuLyCanhBao Loi(string text) => new(false, text);
}

// BR09/BR14/FR29: xem, danh dau da xu ly; lien he ngoai he thong, KHONG luu ket qua lien he.
// Tao canh bao khi chot buoi va tu dong dong khi co mat thuoc UC4 (da co san).
// Tu dong dong khi HV tam dung/nghi han thuoc UC1 (da co san).
public sealed class Uc5CanhBaoService
{
    private readonly AmericanStudyDbContext _db;
    private readonly TimeProvider _clock;
    private static readonly TimeZoneInfo MuiGioVN =
        TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");

    public Uc5CanhBaoService(AmericanStudyDbContext db, TimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    private DateTime LucNayVN() =>
        TimeZoneInfo.ConvertTime(_clock.GetUtcNow(), MuiGioVN).DateTime;

    public async Task<Uc5CanhBaoIndexVm> DanhSachAsync(string? tuKhoa,
        string? loai, string? trangThai)
    {
        var key = (tuKhoa ?? "").Trim();
        if (key.Length > 100) key = key[..100];
        var filterLoai = loai == LoaiCanhBao.Absence || loai == LoaiCanhBao.LowBalance
            ? loai! : "all";
        var filterTrangThai = trangThai == TrangThaiCanhBao.Handled ||
            trangThai == TrangThaiCanhBao.AutoClosed || trangThai == "all"
            ? trangThai! : TrangThaiCanhBao.Open;

        var vm = new Uc5CanhBaoIndexVm
        {
            TuKhoa = key,
            Loai = filterLoai,
            TrangThai = filterTrangThai,
            TongDangMo = await _db.CanhBaos.AsNoTracking()
                .CountAsync(x => x.TrangThai == TrangThaiCanhBao.Open),
            TongDaXuLy = await _db.CanhBaos.AsNoTracking()
                .CountAsync(x => x.TrangThai == TrangThaiCanhBao.Handled),
            TongTuDongDong = await _db.CanhBaos.AsNoTracking()
                .CountAsync(x => x.TrangThai == TrangThaiCanhBao.AutoClosed)
        };

        // Canh bao la lich su: giu hien thi ca khi lop/ho so nguon da xoa mem.
        var query = _db.CanhBaos.IgnoreQueryFilters().AsNoTracking().AsQueryable();
        if (filterLoai != "all") query = query.Where(x => x.Loai == filterLoai);
        if (filterTrangThai != "all") query = query.Where(x => x.TrangThai == filterTrangThai);
        if (key.Length > 0)
            query = query.Where(x => x.HocVien.MaHocVien.Contains(key) ||
                x.HocVien.HoTen.Contains(key));

        // Loc TRUOC Take de khong bi cat mat canh bao can xu ly.
        vm.DanhSach = await query.OrderByDescending(x => x.ThoiDiemTao)
            .ThenByDescending(x => x.Id).Take(200)
            .Select(x => new Uc5CanhBaoItemVm
            {
                Id = x.Id,
                HocVienId = x.HocVienId,
                MaHocVien = x.HocVien.MaHocVien,
                HoTen = x.HocVien.HoTen,
                BuoiHocId = x.BuoiHocId,
                MaLop = x.BuoiHoc.CaGoc.LopHoc.MaLop,
                NgayBuoi = x.BuoiHoc.Ngay,
                Loai = x.Loai,
                TrangThai = x.TrangThai,
                ThoiDiemTao = x.ThoiDiemTao,
                ThoiDiemXuLy = x.ThoiDiemXuLy,
                NguoiXuLy = x.NguoiXuLy == null ? null : x.NguoiXuLy.UserName
            }).ToListAsync();
        return vm;
    }

    public async Task<Uc5KetQuaXuLyCanhBao> DanhDauDaXuLyAsync(long canhBaoId, long actorId)
    {
        if (canhBaoId <= 0 || actorId <= 0)
            return Uc5KetQuaXuLyCanhBao.Loi("Mã cảnh báo hoặc người xử lý không hợp lệ.");
        try
        {
            await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var resource = $"uc5:canhbao:{canhBaoId}";
            await _db.Database.ExecuteSqlInterpolatedAsync($@"
DECLARE @result int;
EXEC @result = sys.sp_getapplock
    @Resource = {resource}, @LockMode = N'Exclusive',
    @LockOwner = N'Transaction', @LockTimeout = 10000;
IF @result < 0 THROW 51085, N'Khong the khoa canh bao UC5.', 1;");

            // Chot quyen lan nua o Service: khong tin vao chi view/role cookie.
            bool laNhanVienHoatDong = await (
                from u in _db.Users.AsNoTracking()
                join ur in _db.UserRoles.AsNoTracking() on u.Id equals ur.UserId
                join r in _db.Roles.AsNoTracking() on ur.RoleId equals r.Id
                where u.Id == actorId && u.TrangThai == TrangThaiTaiKhoan.Active &&
                      r.Name == "staff"
                select u.Id).AnyAsync();
            if (!laNhanVienHoatDong)
                return Uc5KetQuaXuLyCanhBao.Loi("Tài khoản không còn quyền xử lý cảnh báo.");

            var canhBao = await _db.CanhBaos.SingleOrDefaultAsync(x => x.Id == canhBaoId);
            if (canhBao == null)
                return Uc5KetQuaXuLyCanhBao.Loi("Không tìm thấy cảnh báo.");
            if (canhBao.TrangThai != TrangThaiCanhBao.Open)
                return Uc5KetQuaXuLyCanhBao.Loi("Cảnh báo đã được xử lý hoặc tự đóng. Không ghi đè lịch sử.");

            var now = LucNayVN();
            canhBao.TrangThai = TrangThaiCanhBao.Handled;
            canhBao.NguoiXuLyId = actorId;
            canhBao.ThoiDiemXuLy = now;
            canhBao.UpdatedAt = now;
            _db.NhatKyThaoTacs.Add(new NhatKyThaoTac
            {
                NguoiThucHienId = actorId,
                HanhDong = "UC5 - Đánh dấu đã xử lý cảnh báo",
                DoiTuong = "canh_bao",
                MaDoiTuong = canhBao.Id.ToString(),
                ThoiDiem = now,
                ChiTiet = JsonSerializer.Serialize(new
                {
                    canhBao.HocVienId, canhBao.BuoiHocId, canhBao.Loai,
                    Truoc = TrangThaiCanhBao.Open,
                    Sau = TrangThaiCanhBao.Handled,
                    canhBao.NguoiXuLyId, canhBao.ThoiDiemXuLy
                })
            });
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return Uc5KetQuaXuLyCanhBao.Dat("Đã đánh dấu cảnh báo là Đã xử lý và ghi nhật ký.");
        }
        catch (Exception ex) when (ex is DbUpdateException or InvalidOperationException or System.Data.Common.DbException)
        {
            return Uc5KetQuaXuLyCanhBao.Loi(
                "Không thể cập nhật cảnh báo. Dữ liệu có thể đã thay đổi; hãy tải lại danh sách.");
        }
    }
}
