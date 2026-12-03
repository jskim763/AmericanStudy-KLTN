using AmericanStudy.Web.Data;
using AmericanStudy.Web.Models.Entities;
using AmericanStudy.Web.Services;
using AmericanStudy.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace AmericanStudy.Web.Controllers;

// P5 / UC3 - chuyen lop, de xuat va xac nhan dong lop (dot 2).
[Authorize(Roles = "staff")]
public sealed class P5Controller : Controller
{
    private readonly P5ChuyenLopService _service;
    private readonly P5DongLopService _dongLop;
    private readonly UserManager<NguoiDung> _users;

    public P5Controller(AmericanStudyDbContext db, TrainingTestClock clock,
        ILogger<P5ChuyenLopService> logger,
        ILogger<P5DongLopService> dongLopLogger, UserManager<NguoiDung> users)
    {
        _service = new P5ChuyenLopService(db, clock, logger);
        _dongLop = new P5DongLopService(db, clock, dongLopLogger);
        _users = users;
    }

    private async Task<long?> ActorAsync()
    {
        var u = await _users.GetUserAsync(User);
        return u != null && u.TrangThai == TrangThaiTaiKhoan.Active &&
            await _users.IsInRoleAsync(u, "staff") ? u.Id : null;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? tuKhoa)
    {
        if (await ActorAsync() == null) return Forbid();
        return View(await _service.LayDanhSachAsync(tuKhoa));
    }

    [HttpGet]
    public async Task<IActionResult> ChuyenLop(long hocVienId, DateOnly? ngayVao)
    {
        if (await ActorAsync() == null) return Forbid();
        if (hocVienId <= 0) return BadRequest();
        var vm = await _service.LayChuyenLopAsync(hocVienId, ngayVao);
        if (vm == null) return NotFound();
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> XacNhanChuyenLop(P5ChuyenLopNhapVm vm)
    {
        var actor = await ActorAsync();
        if (actor == null) return Forbid();
        if (!ModelState.IsValid)
            TempData["P5Loi"] = "Thông tin ngày chuyển/lớp đích không hợp lệ.";
        else
        {
            var result = await _service.ChuyenAsync(vm, actor.Value);
            TempData[result.ThanhCong ? "P5Ok" : "P5Loi"] = result.ThongBao;
            if (result.ThanhCong) return RedirectToAction(nameof(Index));
        }
        return RedirectToAction(nameof(ChuyenLop), new { hocVienId = vm.HocVienId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> XacNhanChuaCoLop(P5RoiLopNhapVm vm)
    {
        var actor = await ActorAsync();
        if (actor == null) return Forbid();
        if (!ModelState.IsValid)
            TempData["P5Loi"] = "Phải có lý do ít nhất 10 ký tự và xác nhận ngày ra lớp.";
        else
        {
            var result = await _service.RoiLopAsync(vm, actor.Value);
            TempData[result.ThanhCong ? "P5Ok" : "P5Loi"] = result.ThongBao;
            if (result.ThanhCong) return RedirectToAction(nameof(Index));
        }
        return RedirectToAction(nameof(ChuyenLop), new { hocVienId = vm.HocVienId });
    }

    // Tim lop theo ma, chi dieu huong den trang doi chieu; khong dong bang GET.
    [HttpGet]
    public async Task<IActionResult> TimLopDong(string? maLop)
    {
        if (await ActorAsync() == null) return Forbid();
        var ma = maLop?.Trim();
        if (string.IsNullOrWhiteSpace(ma) || ma.Length > 50)
        {
            TempData["P5Loi"] = "Nhập mã lớp hợp lệ (tối đa 50 ký tự).";
            return RedirectToAction(nameof(Index));
        }
        var lopId = await _dongLop.TimLopIdTheoMaAsync(ma);
        if (!lopId.HasValue)
        {
            TempData["P5Loi"] = $"Không tìm thấy lớp có mã '{ma}'.";
            return RedirectToAction(nameof(Index));
        }
        return RedirectToAction(nameof(DongLop), new { lopHocId = lopId.Value });
    }

    // BR19: trang doi chieu truoc khi ghi, khong dong lop bang GET.
    [HttpGet]
    public async Task<IActionResult> DongLop(long lopHocId)
    {
        if (await ActorAsync() == null) return Forbid();
        if (lopHocId <= 0) return BadRequest();
        var vm = await _dongLop.LayDongLopAsync(lopHocId);
        return vm == null ? NotFound() : View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> XacNhanDongLop(P5DongLopNhapVm vm)
    {
        var actor = await ActorAsync();
        if (actor == null) return Forbid();
        if (!ModelState.IsValid)
            TempData["P5Loi"] = "Dữ liệu đối chiếu hoặc các xác nhận chưa hợp lệ.";
        else
        {
            var result = await _dongLop.XacNhanDongAsync(vm, actor.Value);
            TempData[result.ThanhCong ? "P5Ok" : "P5Loi"] = result.ThongBao;
            if (result.ThanhCong) return RedirectToAction(nameof(DongLop), new { lopHocId = vm.LopHocId });
        }
        return RedirectToAction(nameof(DongLop), new { lopHocId = vm.LopHocId });
    }

}
