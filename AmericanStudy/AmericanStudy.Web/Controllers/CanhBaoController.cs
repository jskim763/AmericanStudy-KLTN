using System.Threading.Tasks;
using AmericanStudy.Web.Data;
using AmericanStudy.Web.Models.Entities;
using AmericanStudy.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace AmericanStudy.Web.Controllers;

// UC5 - FR29: chi NVĐT xem va danh dau xu ly canh bao.
[Authorize(Roles = "staff")]
public sealed class CanhBaoController : Controller
{
    private readonly UserManager<NguoiDung> _users;
    private readonly Uc5CanhBaoService _service;

    public CanhBaoController(AmericanStudyDbContext db, UserManager<NguoiDung> users,
        TrainingTestClock testClock)
    {
        _users = users;
        _service = new Uc5CanhBaoService(db, testClock.Provider);
    }

    private async Task<long?> ActorAsync()
    {
        var user = await _users.GetUserAsync(User);
        return user != null && user.TrangThai == TrangThaiTaiKhoan.Active &&
            await _users.IsInRoleAsync(user, "staff") ? user.Id : null;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? tuKhoa, string? loai, string? trangThai)
    {
        if (await ActorAsync() == null) return Forbid();
        return View(await _service.DanhSachAsync(tuKhoa, loai, trangThai));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> XuLy(long id, string? tuKhoa, string? loai, string? trangThai)
    {
        var actorId = await ActorAsync();
        if (!actorId.HasValue) return Forbid();
        var result = await _service.DanhDauDaXuLyAsync(id, actorId.Value);
        TempData[result.ThanhCong ? "Uc5CanhBaoOk" : "Uc5CanhBaoLoi"] = result.ThongBao;
        return RedirectToAction(nameof(Index), new { tuKhoa, loai, trangThai });
    }
}
