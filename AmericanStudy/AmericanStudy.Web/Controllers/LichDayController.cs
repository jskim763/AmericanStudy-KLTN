using AmericanStudy.Web.Data;
using AmericanStudy.Web.Models.Entities;
using AmericanStudy.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AmericanStudy.Web.Controllers;

[Authorize(Roles = "teacher,staff")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class LichDayController : Controller
{
    private readonly AmericanStudyDbContext _db;
    private readonly UserManager<NguoiDung> _users;
    private readonly G2LichDayService _lich;
    private readonly TrainingTestClock _clock;

    public LichDayController(AmericanStudyDbContext db, UserManager<NguoiDung> users,
        G2LichDayService lich, TrainingTestClock clock)
    {
        _db = db;
        _users = users;
        _lich = lich;
        _clock = clock;
    }

    [HttpGet]
    public async Task<IActionResult> Index(DateOnly? tuan, long? giangVienId, long? lopHocId)
    {
        var actor = await _users.GetUserAsync(User);
        if (actor == null || actor.TrangThai != TrangThaiTaiKhoan.Active) return Forbid();
        bool laStaff = await _users.IsInRoleAsync(actor, "staff");
        bool laTeacher = await _users.IsInRoleAsync(actor, "teacher");
        if (!laStaff && !laTeacher) return Forbid();
        long? ownGvId = null;
        if (!laStaff)
        {
            // Never authorize by a client-supplied giangVienId. A teacher's
            // identity is resolved exclusively from the active user session.
            ownGvId = await _db.GiangViens.AsNoTracking()
                .Where(g => g.TaiKhoanId == actor.Id)
                .Select(g => (long?)g.Id).SingleOrDefaultAsync();
            giangVienId = null;
            lopHocId = null;
        }
        else
        {
            if (giangVienId.HasValue && !await _db.GiangViens.AsNoTracking()
                .AnyAsync(g => g.Id == giangVienId.Value))
                return BadRequest("Giảng viên lọc không tồn tại.");
            if (lopHocId.HasValue && !await _db.LopHocs.AsNoTracking()
                .AnyAsync(l => l.Id == lopHocId.Value))
                return BadRequest("Lớp lọc không tồn tại.");
        }
        var ngay = tuan ?? _clock.BusinessTodayVn;
        // DateOnly can contain dates too near the boundary for AddDays(6).
        if (ngay < new DateOnly(1900, 1, 8) ||
            ngay > new DateOnly(9998, 12, 20))
            return BadRequest("Tuần xem không hợp lệ.");
        var vm = await _lich.LayTuanAsync(ngay, laStaff, ownGvId,
            giangVienId, lopHocId);
        ViewData["G2BusinessNow"] = _clock.BusinessNowVn;
        return View(vm);
    }
}
