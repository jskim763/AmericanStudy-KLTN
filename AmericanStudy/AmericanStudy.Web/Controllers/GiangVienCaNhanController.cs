using AmericanStudy.Web.Data;
using AmericanStudy.Web.Models.Entities;
using AmericanStudy.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace AmericanStudy.Web.Controllers;

// G5 / UC8: teachers and assistants may only read their own teaching profile.
[Authorize(Roles = "teacher")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class GiangVienCaNhanController : Controller
{
    private readonly UserManager<NguoiDung> _users;
    private readonly G5GiangVienCaNhanQueryService _query;
    private readonly TrainingTestClock _clock;

    public GiangVienCaNhanController(AmericanStudyDbContext db,
        UserManager<NguoiDung> users, TrainingTestClock clock)
    {
        _users = users;
        _query = new G5GiangVienCaNhanQueryService(db);
        _clock = clock;
    }

    // Exact routes: no profile ID, route ID or update action.
    [HttpGet("/GiangVienCaNhan", Order = 0)]
    [HttpGet("/GiangVienCaNhan/Index", Order = 1)]
    public async Task<IActionResult> Index()
    {
        var actor = await _users.GetUserAsync(User);
        if (actor == null || actor.TrangThai != TrangThaiTaiKhoan.Active ||
            await _users.IsLockedOutAsync(actor))
            return Forbid();

        // Recheck the database role on every request; FR02 requires exactly one.
        var roles = await _users.GetRolesAsync(actor);
        if (roles.Count != 1 || roles[0] != "teacher")
            return Forbid();

        // No query parameters are part of this read-only endpoint's contract.
        if (Request.Query.Count != 0)
            return BadRequest();

        var vm = await _query.LayHoSoAsync(actor.Id, _clock.BusinessTodayVn,
            HttpContext.RequestAborted);
        return View(vm);
    }
}
