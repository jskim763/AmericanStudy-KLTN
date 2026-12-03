using AmericanStudy.Web.Data;
using AmericanStudy.Web.Models.Entities;
using AmericanStudy.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace AmericanStudy.Web.Controllers;

[Authorize(Roles = "admin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class NhatKyThaoTacController : Controller
{
    private readonly UserManager<NguoiDung> _users;
    private readonly G4NhatKyThaoTacQueryService _query;

    public NhatKyThaoTacController(AmericanStudyDbContext db, UserManager<NguoiDung> users)
    {
        _users = users;
        _query = new G4NhatKyThaoTacQueryService(db);
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? tuNgay, string? denNgay,
        string? nguoiThucHien, string? hanhDong, long page = 1)
    {
        var actor = await _users.GetUserAsync(User);
        if (actor == null || actor.TrangThai != TrangThaiTaiKhoan.Active ||
            !await _users.IsInRoleAsync(actor, "admin"))
            return Forbid();

        var vm = await _query.TraCuuAsync(tuNgay, denNgay, nguoiThucHien,
            hanhDong, page, HttpContext.RequestAborted);
        return View(vm);
    }
}
