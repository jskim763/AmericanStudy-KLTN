using AmericanStudy.Web.Data;
using AmericanStudy.Web.Models.Entities;
using AmericanStudy.Web.Services;
using AmericanStudy.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AmericanStudy.Web.Controllers;

// UC5 / FR45: hoc vien chi xem danh gia cua chinh ho so gan tai khoan.
// KHONG nhan ID cua hoc vien tu URL hay query/body.
[Authorize(Roles = "student")]
public sealed class KetQuaCuaToiController : Controller
{
    private readonly AmericanStudyDbContext _db;
    private readonly UserManager<NguoiDung> _users;
    private readonly Uc5DanhGiaService _service;

    public KetQuaCuaToiController(AmericanStudyDbContext db,
        UserManager<NguoiDung> users, TrainingTestClock testClock,
        ILogger<Uc5DanhGiaService> logger)
    {
        _db = db;
        _users = users;
        _service = new Uc5DanhGiaService(db, testClock.BusinessProvider, logger);
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var actor = await _users.GetUserAsync(User);
        if (actor == null || actor.TrangThai != TrangThaiTaiKhoan.Active ||
            !await _users.IsInRoleAsync(actor, "student"))
            return Forbid();

        var hocVienId = await _db.HocViens.AsNoTracking()
            .Where(x => x.TaiKhoanId == actor.Id)
            .Select(x => (long?)x.Id).SingleOrDefaultAsync();
        if (!hocVienId.HasValue) return View((Uc5BangDiemVm?)null);
        return View(await _service.LayBangDiemAsync(hocVienId.Value));
    }
}
