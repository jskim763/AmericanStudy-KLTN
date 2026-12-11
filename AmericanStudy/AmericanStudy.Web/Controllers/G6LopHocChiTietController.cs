using AmericanStudy.Web.Data;
using AmericanStudy.Web.Models.Entities;
using AmericanStudy.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace AmericanStudy.Web.Controllers;

// UC3: independent, staff-only read view. No business write actions.
[Authorize(Roles = "staff")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class G6LopHocChiTietController : Controller
{
    private readonly UserManager<NguoiDung> _users;
    private readonly G6LopHocChiTietQueryService _query;

    public G6LopHocChiTietController(AmericanStudyDbContext db,
        TrainingTestClock clock, ILogger<P4LenTrinhDoService> logger,
        Uc4BuoiHocService uc4, UserManager<NguoiDung> users)
    {
        _users = users;
        // Match the existing P4Controller construction; no DI registration change.
        _query = new G6LopHocChiTietQueryService(db,
            new P4LenTrinhDoService(db, clock, logger), uc4);
    }

    [HttpGet("/LopHoc/ChiTiet/{id:long}", Name = "G6LopHocChiTiet")]
    public async Task<IActionResult> Index([FromRoute] long id,
        [FromQuery] string tab = "tong-quan", [FromQuery] int page = 1)
    {
        var user = await _users.GetUserAsync(User);
        if (user == null || user.TrangThai != TrangThaiTaiKhoan.Active ||
            await _users.IsLockedOutAsync(user)) return Forbid();
        var roles = await _users.GetRolesAsync(user);
        if (roles.Count != 1 || roles[0] != "staff") return Forbid();

        if (!ModelState.IsValid || page < 1 ||
            (tab != "tong-quan" && tab != "hoc-vien" && tab != "buoi-hoc"))
            return BadRequest();
        if (id <= 0) return NotFound();
        var vm = await _query.LayAsync(id, tab, page);
        return vm == null ? NotFound() : View(vm);
    }
}
