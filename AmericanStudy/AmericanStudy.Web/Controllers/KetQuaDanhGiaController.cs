using AmericanStudy.Web.Data;
using AmericanStudy.Web.Models.Entities;
using AmericanStudy.Web.Services;
using AmericanStudy.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AmericanStudy.Web.Controllers;

// UC5: NVĐT ghi cuoi khoa va tra cuu phieu diem. GV/TA, HV, TP, Le tan khong vao route nay.
[Authorize(Roles = "staff")]
public sealed class KetQuaDanhGiaController : Controller
{
    private readonly AmericanStudyDbContext _db;
    private readonly UserManager<NguoiDung> _users;
    private readonly Uc5DanhGiaService _service;

    public KetQuaDanhGiaController(AmericanStudyDbContext db,
        UserManager<NguoiDung> users, TrainingTestClock testClock,
        ILogger<Uc5DanhGiaService> logger)
    {
        _db = db;
        _users = users;
        _service = new Uc5DanhGiaService(db, testClock.BusinessProvider, logger);
    }

    private async Task<long?> ActorAsync()
    {
        var user = await _users.GetUserAsync(User);
        return user != null && user.TrangThai == TrangThaiTaiKhoan.Active &&
            await _users.IsInRoleAsync(user, "staff") ? user.Id : null;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? tuKhoa)
    {
        if (await ActorAsync() == null) return Forbid();
        var key = (tuKhoa ?? "").Trim();
        if (key.Length > 120) key = key[..120];
        var query = _db.HocViens.AsNoTracking();
        if (key.Length > 0)
            query = query.Where(x => x.MaHocVien.Contains(key) ||
                x.HoTen.Contains(key) || x.SoDienThoai.Contains(key));
        var vm = new Uc5DanhSachVm
        {
            TuKhoa = key,
            HocViens = await query.OrderBy(x => x.MaHocVien).Take(100)
                .Select(x => new Uc5HocVienDongVm
                {
                    Id = x.Id, MaHocVien = x.MaHocVien, HoTen = x.HoTen,
                    TrangThai = x.TrangThai,
                    SoLanDanhGia = _db.KetQuaDanhGias.Count(k => k.HocVienId == x.Id)
                }).ToListAsync()
        };
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> ChiTiet(long hocVienId)
    {
        if (await ActorAsync() == null) return Forbid();
        if (hocVienId <= 0) return BadRequest();
        var vm = await _service.LayBangDiemAsync(hocVienId);
        if (vm == null) return NotFound();
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> GhiCuoiKhoa(long hocVienId)
    {
        if (await ActorAsync() == null) return Forbid();
        if (hocVienId <= 0) return BadRequest();
        if (!await _db.HocViens.AnyAsync(x => x.Id == hocVienId)) return NotFound();
        var vm = new Uc5GhiCuoiKhoaVm
        {
            HocVienId = hocVienId,
            NgayDanhGia = _service.HomNay()
        };
        await _service.NapFormAsync(vm);
        vm.TrinhDoId = vm.TrinhDos.FirstOrDefault()?.Id ?? 0;
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> GhiCuoiKhoa(Uc5GhiCuoiKhoaVm vm)
    {
        var actorId = await ActorAsync();
        if (actorId == null) return Forbid();
        if (vm.HocVienId <= 0) return BadRequest();
        if (!await _db.HocViens.AnyAsync(x => x.Id == vm.HocVienId)) return NotFound();

        if (ModelState.IsValid)
        {
            var result = await _service.GhiCuoiKhoaAsync(vm, actorId.Value);
            if (result.ThanhCong)
            {
                TempData["Uc5Ok"] = result.ThongBao;
                return RedirectToAction(nameof(ChiTiet), new { hocVienId = vm.HocVienId });
            }
            ModelState.AddModelError("", result.ThongBao);
        }
        await _service.NapFormAsync(vm);
        return View(vm);
    }
}
