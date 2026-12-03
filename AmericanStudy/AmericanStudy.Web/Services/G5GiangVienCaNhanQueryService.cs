using AmericanStudy.Web.Data;
using AmericanStudy.Web.Models.Entities;
using AmericanStudy.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace AmericanStudy.Web.Services;

// Read-only projection. The caller must supply the authenticated account ID,
// never a teaching profile ID or any client-supplied identifier.
public sealed class G5GiangVienCaNhanQueryService
{
    private readonly AmericanStudyDbContext _db;

    public G5GiangVienCaNhanQueryService(AmericanStudyDbContext db) => _db = db;

    public async Task<G5GiangVienCaNhanVm> LayHoSoAsync(long taiKhoanId,
        DateOnly homNay, CancellationToken cancellationToken)
    {
        if (taiKhoanId <= 0)
            return new G5GiangVienCaNhanVm();

        // Limit profiles, not availability rows. A second profile is treated
        // as an invalid association instead of selecting one arbitrarily.
        var profiles = _db.GiangViens.AsNoTracking()
            .Where(g => g.TaiKhoanId == taiKhoanId && g.DeletedAt == null)
            .OrderBy(g => g.Id).Take(2);

        // One SELECT with a left join keeps profiles with zero availability.
        // A null slot is represented by nullable scalar columns, not an entity.
        var rows = await (
            from g in profiles
            join slot in _db.LichRanhGiangViens.AsNoTracking()
                on g.Id equals slot.GiangVienId into slots
            from slot in slots.DefaultIfEmpty()
            orderby g.Id, slot.Thu, slot.GioBatDau, slot.GioKetThuc, slot.Id
            select new
            {
                g.Id,
                g.HoTen,
                g.SoDienThoai,
                g.Email,
                g.Loai,
                TenKyNang = g.KyNang == null ? null : g.KyNang.TenKyNang,
                TenChuongTrinh = g.KyNang == null ? null : g.KyNang.ChuongTrinh.TenChuongTrinh,
                g.LinkOnline,
                g.NgayNgungDay,
                Thu = (byte?)slot.Thu,
                GioBatDau = (TimeOnly?)slot.GioBatDau,
                GioKetThuc = (TimeOnly?)slot.GioKetThuc
            }).ToListAsync(cancellationToken);

        if (rows.Count == 0)
            return new G5GiangVienCaNhanVm();

        var profile = rows[0];
        if (rows.Any(r => r.Id != profile.Id) ||
            (profile.Loai != LoaiGiangVien.Teacher && profile.Loai != LoaiGiangVien.Assistant))
            return new G5GiangVienCaNhanVm();

        return new G5GiangVienCaNhanVm
        {
            HoSo = new G5HoSoGiangVienVm
            {
                HoTen = profile.HoTen,
                SoDienThoai = profile.SoDienThoai,
                Email = profile.Email,
                Loai = profile.Loai,
                TenKyNang = profile.Loai == LoaiGiangVien.Teacher ? profile.TenKyNang : null,
                TenChuongTrinh = profile.Loai == LoaiGiangVien.Teacher ? profile.TenChuongTrinh : null,
                LinkOnline = profile.LinkOnline,
                NgayNgungDay = profile.NgayNgungDay,
                // BR26: the stop date itself is no longer a teaching day.
                DangGiangDay = !profile.NgayNgungDay.HasValue || homNay < profile.NgayNgungDay.Value
            },
            LichRanh = rows.Where(r => r.Thu.HasValue && r.GioBatDau.HasValue && r.GioKetThuc.HasValue)
                .Select(r => new G5LichRanhGiangVienVm
                {
                    Thu = r.Thu!.Value,
                    GioBatDau = r.GioBatDau!.Value,
                    GioKetThuc = r.GioKetThuc!.Value
                }).ToList()
        };
    }
}
