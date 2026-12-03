using AmericanStudy.Web.Data;
using AmericanStudy.Web.Models.Entities;
using AmericanStudy.Web.Services;
using AmericanStudy.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AmericanStudy.Web.Controllers;

// UC2 dot 2: FR08, FR09, FR10, BR11. Chi NV Dao Tao dang hoat dong.
[Authorize(Roles = "staff")]
public sealed class SoBuoiController : Controller
{
    private readonly AmericanStudyDbContext _db;
    private readonly UserManager<NguoiDung> _users;
    private readonly Uc2SoBuoiService _service;

    public SoBuoiController(AmericanStudyDbContext db,
        UserManager<NguoiDung> users, ILogger<Uc2SoBuoiService> logger,
        TrainingTestClock testClock)
    {
        _db = db;
        _users = users;
        _service = new Uc2SoBuoiService(db, logger, testClock);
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
        string key = (tuKhoa ?? "").Trim();
        var query = _db.HocViens.AsNoTracking();
        if (key.Length > 0)
            query = query.Where(x => x.MaHocVien.Contains(key) ||
                                     x.HoTen.Contains(key) ||
                                     x.SoDienThoai.Contains(key));
        var model = new Uc2SoBuoiIndexVm
        {
            TuKhoa = key,
            HocViens = await query.OrderBy(x => x.MaHocVien).Take(100)
                .Select(x => new Uc2HocVienSoBuoiItemVm
                {
                    Id = x.Id,
                    MaHocVien = x.MaHocVien,
                    HoTen = x.HoTen,
                    TrangThai = x.TrangThai,
                    SoHopDong = _db.HopDongs.Count(h => h.HocVienId == x.Id)
                }).ToListAsync()
        };
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> ChiTiet(long id)
    {
        if (await ActorAsync() == null) return Forbid();
        if (id <= 0) return BadRequest();
        var model = await _service.ChiTietAsync(id);
        return model == null ? NotFound() : View(model);
    }

    private async Task NapDanhMucAsync()
    {
        ViewBag.ChuongTrinhs = await _db.ChuongTrinhs.AsNoTracking()
            .OrderBy(x => x.MaChuongTrinh).ToListAsync();
        ViewBag.HinhThucLoaiLops = await _db.HinhThucLoaiLops.AsNoTracking()
            .OrderBy(x => x.HinhThuc).ThenBy(x => x.Loai).ToListAsync();
    }

    private async Task<bool> NapHocVienAsync(long id)
    {
        var hv = await _db.HocViens.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id);
        ViewBag.HocVien = hv;
        return hv != null;
    }

    private async Task<bool> NapHopDongAsync(long id)
    {
        var hd = await _db.HopDongs.AsNoTracking()
            .Include(x => x.HocVien).Include(x => x.ChuongTrinh)
            .SingleOrDefaultAsync(x => x.Id == id);
        ViewBag.HopDong = hd;
        return hd != null;
    }

    [HttpGet]
    public async Task<IActionResult> DangKy(long hocVienId)
    {
        if (await ActorAsync() == null) return Forbid();
        if (!await NapHocVienAsync(hocVienId)) return NotFound();
        await NapDanhMucAsync();
        return View(new Uc2DangKySoBuoiVm
        {
            HocVienId = hocVienId,
            NgayBatDau = _service.HomNayVietNam(),
            SoBuoiDangKy = 15
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DangKy(Uc2DangKySoBuoiVm vm)
    {
        var actor = await ActorAsync();
        if (actor == null) return Forbid();
        if (ModelState.IsValid)
        {
            var result = await _service.DangKyAsync(vm, actor.Value);
            if (result.ThanhCong)
            {
                TempData["Uc2SoBuoiOk"] = result.ThongBao;
                return RedirectToAction(nameof(ChiTiet), new { id = vm.HocVienId });
            }
            ModelState.AddModelError("", result.ThongBao);
        }
        if (!await NapHocVienAsync(vm.HocVienId)) return NotFound();
        await NapDanhMucAsync();
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> GiaHan(long hopDongId)
    {
        if (await ActorAsync() == null) return Forbid();
        if (!await NapHopDongAsync(hopDongId)) return NotFound();
        return View(new Uc2GiaHanSoBuoiVm { HopDongId = hopDongId, SoBuoiGiaHan = 15 });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> GiaHan(Uc2GiaHanSoBuoiVm vm)
    {
        var actor = await ActorAsync();
        if (actor == null) return Forbid();
        if (ModelState.IsValid)
        {
            var result = await _service.GiaHanAsync(vm, actor.Value);
            if (result.ThanhCong)
            {
                TempData["Uc2SoBuoiOk"] = result.ThongBao;
                return RedirectToAction(nameof(ChiTiet), new { id = await LayHocVienIdAsync(vm.HopDongId) });
            }
            ModelState.AddModelError("", result.ThongBao);
        }
        if (!await NapHopDongAsync(vm.HopDongId)) return NotFound();
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> DieuChinh(long hopDongId)
    {
        if (await ActorAsync() == null) return Forbid();
        if (!await NapHopDongAsync(hopDongId)) return NotFound();
        return View(new Uc2DieuChinhSoBuoiVm { HopDongId = hopDongId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DieuChinh(Uc2DieuChinhSoBuoiVm vm)
    {
        var actor = await ActorAsync();
        if (actor == null) return Forbid();
        if (ModelState.IsValid)
        {
            var result = await _service.DieuChinhAsync(vm, actor.Value);
            if (result.ThanhCong)
            {
                TempData["Uc2SoBuoiOk"] = result.ThongBao;
                return RedirectToAction(nameof(ChiTiet), new { id = await LayHocVienIdAsync(vm.HopDongId) });
            }
            ModelState.AddModelError("", result.ThongBao);
        }
        if (!await NapHopDongAsync(vm.HopDongId)) return NotFound();
        return View(vm);
    }

    private async Task<long> LayHocVienIdAsync(long hopDongId) =>
        await _db.HopDongs.AsNoTracking()
            .Where(x => x.Id == hopDongId).Select(x => x.HocVienId).SingleAsync();
}
