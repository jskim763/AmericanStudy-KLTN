using System.Globalization;
using AmericanStudy.Web.Data;
using AmericanStudy.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace AmericanStudy.Web.Services;

// Read-only query; never materialize the audit entity or its detail payload.
public sealed class G4NhatKyThaoTacQueryService
{
    private readonly AmericanStudyDbContext _db;
    private const int PageSize = 50;

    public G4NhatKyThaoTacQueryService(AmericanStudyDbContext db) => _db = db;

    public async Task<G4NhatKyThaoTacVm> TraCuuAsync(string? tuNgay, string? denNgay,
        string? nguoiThucHien, string? hanhDong, long page, CancellationToken ct)
    {
        var vm = new G4NhatKyThaoTacVm();
        var tu = (tuNgay ?? "").Trim();
        var den = (denNgay ?? "").Trim();
        var nguoi = (nguoiThucHien ?? "").Trim();
        var action = (hanhDong ?? "").Trim();
        // Do not reflect oversized values back into the form or execute their queries.
        vm.TuNgay = tu.Length <= 10 ? tu : "";
        vm.DenNgay = den.Length <= 10 ? den : "";
        vm.NguoiThucHien = nguoi.Length <= 50 ? nguoi : "";
        vm.HanhDong = action.Length <= 100 ? action : "";
        if (tu.Length > 10 || den.Length > 10 || nguoi.Length > 50 || action.Length > 100)
        {
            vm.Loi = "Bộ lọc vượt quá độ dài cho phép.";
            return vm;
        }
        if (!TryNgay(tu, out var start) || !TryNgay(den, out var end))
        {
            vm.Loi = "Ngày không hợp lệ. Vui lòng chọn lại ngày.";
            return vm;
        }
        if (start.HasValue && end.HasValue && start.Value > end.Value)
        {
            vm.Loi = "Từ ngày không được sau Đến ngày.";
            return vm;
        }

        var q = _db.NhatKyThaoTacs.AsNoTracking();
        if (start.HasValue)
        {
            var min = start.Value.ToDateTime(TimeOnly.MinValue);
            q = q.Where(x => x.ThoiDiem >= min);
        }
        // The day after DateOnly.MaxValue is outside datetime2; all stored values
        // are already strictly below that conceptual exclusive boundary.
        if (end.HasValue && end.Value < DateOnly.MaxValue)
        {
            var maxExclusive = end.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            q = q.Where(x => x.ThoiDiem < maxExclusive);
        }
        if (nguoi.Length > 0)
            q = q.Where(x => x.NguoiThucHien.UserName != null &&
                x.NguoiThucHien.UserName.StartsWith(nguoi));
        if (action.Length > 0)
            q = q.Where(x => x.HanhDong.Contains(action));

        vm.TongDong = await q.CountAsync(ct);
        vm.TongTrang = vm.TongDong == 0 ? 1 : (vm.TongDong - 1) / PageSize + 1;
        vm.Trang = (int)Math.Clamp(page, 1L, (long)vm.TongTrang);
        vm.Dong = await q.OrderByDescending(x => x.ThoiDiem).ThenByDescending(x => x.Id)
            .Skip((vm.Trang - 1) * PageSize).Take(PageSize)
            .Select(x => new G4NhatKyThaoTacDongVm
            {
                ThoiDiem = x.ThoiDiem,
                NguoiThucHien = x.NguoiThucHien.UserName ?? "",
                HanhDong = x.HanhDong,
                DoiTuong = x.DoiTuong,
                MaDoiTuong = x.MaDoiTuong
            }).ToListAsync(ct);
        return vm;
    }

    private static bool TryNgay(string input, out DateOnly? result)
    {
        result = null;
        if (input.Length == 0) return true;
        if (!DateOnly.TryParseExact(input, "yyyy-MM-dd", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var date)) return false;
        result = date;
        return true;
    }
}
