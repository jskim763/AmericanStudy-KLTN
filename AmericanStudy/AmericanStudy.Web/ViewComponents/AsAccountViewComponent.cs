using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using AmericanStudy.Web.Data;
using AmericanStudy.Web.Models.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AmericanStudy.Web.ViewComponents;

public sealed class AsAccountDisplayVm
{
    public string DisplayName { get; init; } = string.Empty;
    public string RoleName { get; init; } = string.Empty;
    public bool GreetingOnly { get; init; }
}

// E4: SELECT only, strictly bound to the current authenticated account ID.
public sealed class AsAccountViewComponent : ViewComponent
{
    private readonly AmericanStudyDbContext _db;

    public AsAccountViewComponent(AmericanStudyDbContext db) => _db = db;

    public async Task<IViewComponentResult> InvokeAsync(bool greetingOnly = false)
    {
        var principal = HttpContext.User;
        string username = principal.Identity?.Name ?? "Người dùng";
        string display = username;
        string role = "Người dùng";

        if (long.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var accountId)
            && accountId > 0 && principal.Identity?.IsAuthenticated == true)
        {
            if (principal.IsInRole("teacher"))
            {
                var teacher = await _db.GiangViens.AsNoTracking()
                    .Where(x => x.TaiKhoanId == accountId && x.DeletedAt == null)
                    .OrderBy(x => x.Id)
                    .Select(x => new { x.HoTen, x.Loai })
                    .FirstOrDefaultAsync();
                if (!string.IsNullOrWhiteSpace(teacher?.HoTen)) display = teacher.HoTen.Trim();
                role = teacher?.Loai == LoaiGiangVien.Assistant ? "Trợ giảng" : "Giáo viên";
            }
            else if (principal.IsInRole("student"))
            {
                var name = await _db.HocViens.AsNoTracking()
                    .Where(x => x.TaiKhoanId == accountId && x.DeletedAt == null)
                    .OrderBy(x => x.Id)
                    .Select(x => x.HoTen)
                    .FirstOrDefaultAsync();
                if (!string.IsNullOrWhiteSpace(name)) display = name.Trim();
                role = "Học viên";
            }
            else if (principal.IsInRole("staff")) role = "Nhân viên đào tạo";
            else if (principal.IsInRole("receptionist")) role = "Lễ tân";
            else if (principal.IsInRole("head")) role = "Trưởng phòng";
            else if (principal.IsInRole("admin")) role = "Quản trị viên";
        }
        else
        {
            if (principal.IsInRole("staff")) role = "Nhân viên đào tạo";
            else if (principal.IsInRole("receptionist")) role = "Lễ tân";
            else if (principal.IsInRole("head")) role = "Trưởng phòng";
            else if (principal.IsInRole("admin")) role = "Quản trị viên";
            else if (principal.IsInRole("student")) role = "Học viên";
            else if (principal.IsInRole("teacher")) role = "Giảng dạy";
        }

        return View(new AsAccountDisplayVm
        {
            DisplayName = display,
            RoleName = role,
            GreetingOnly = greetingOnly
        });
    }
}
