using System;
using System.Threading.Tasks;
using AmericanStudy.Web.Data;
using AmericanStudy.Web.Models.Entities;
using AmericanStudy.Web.Services;
using AmericanStudy.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AmericanStudy.Web.Controllers;

// UC4 dot 1: GV/TA chi duoc diem danh buoi thuc te; NV Dao Tao doc va chot.
[Authorize(Roles = "staff,teacher")]
public sealed class BuoiHocController : Controller
{
    private readonly AmericanStudyDbContext _db;
    private readonly UserManager<NguoiDung> _users;
    private readonly Uc4BuoiHocService _service;

    public BuoiHocController(AmericanStudyDbContext db,
        UserManager<NguoiDung> users, Uc4BuoiHocService service)
    {
        _db = db;
        _users = users;
        _service = service;
    }

    private async Task<(NguoiDung? User, bool LaStaff, long? GiangVienId)> XacThucAsync()
    {
        var user = await _users.GetUserAsync(User);
        if (user == null || user.TrangThai != TrangThaiTaiKhoan.Active)
            return (null, false, null);
        bool staff = await _users.IsInRoleAsync(user, "staff");
        bool teacher = await _users.IsInRoleAsync(user, "teacher");
        if (!staff && !teacher) return (null, false, null);
        long? gvId = teacher
            ? await _db.GiangViens.AsNoTracking()
                .Where(g => g.TaiKhoanId == user.Id)
                .Select(g => (long?)g.Id).SingleOrDefaultAsync()
            : null;
        return (user, staff, gvId);
    }

    [HttpGet]
    public async Task<IActionResult> Index(DateOnly? tuNgay, DateOnly? denNgay)
    {
        var actor = await XacThucAsync();
        if (actor.User == null) return Forbid();
        var today = _service.HomNayVN();
        var tu = tuNgay ?? today.AddDays(-7);
        var den = denNgay ?? today.AddDays(45);
        if (den < tu || den.DayNumber - tu.DayNumber > 180)
        {
            ModelState.AddModelError("", "Khoảng ngày phải từ 0 đến 180 ngày.");
            tu = today.AddDays(-7); den = today.AddDays(45);
        }
        var vm = await _service.DanhSachAsync(actor.LaStaff, actor.GiangVienId, tu, den);
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> ChiTiet(long id)
    {
        var actor = await XacThucAsync();
        if (actor.User == null) return Forbid();
        var vm = await _service.ChiTietAsync(id, actor.LaStaff, actor.GiangVienId);
        return vm == null ? NotFound() : View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> DiemDanh(long id)
    {
        var actor = await XacThucAsync();
        if (actor.User == null || actor.LaStaff || !actor.GiangVienId.HasValue)
            return Forbid();
        var vm = await _service.ChiTietAsync(id, false, actor.GiangVienId);
        if (vm == null) return NotFound();
        // GV co TA thuc te duoc xem noi dung, nhung khong co POST ghi nhan.
        ViewBag.NhapThay = false;
        ViewBag.ThongTin = vm;
        return View(vm.DiemDanh);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DiemDanh(Uc4DiemDanhVm vm)
    {
        var actor = await XacThucAsync();
        if (actor.User == null || actor.LaStaff || !actor.GiangVienId.HasValue)
            return Forbid();
        var result = await _service.LuuTatCaAsync(vm, actor.User.Id, actor.GiangVienId.Value);
        if (result.ThanhCong)
        {
            TempData["UC4_OK"] = result.ThongBao;
            return RedirectToAction(nameof(ChiTiet), new { id = vm.BuoiHocId });
        }
        ModelState.AddModelError("", result.ThongBao);
        var context = await _service.ChiTietAsync(vm.BuoiHocId, false, actor.GiangVienId);
        if (context == null) return NotFound();
        if (!context.Quyen.DuocGhiNhan) return Forbid();
        // Giu thong tin nguoi dung vua nhap trong VM khi server tu choi.
        ViewBag.NhapThay = false;
        ViewBag.ThongTin = context;
        return View(vm);
    }

    [Authorize(Roles = "staff")]
    [HttpGet]
    public async Task<IActionResult> NhapThay(long id)
    {
        var actor = await XacThucAsync();
        if (actor.User == null || !actor.LaStaff) return Forbid();
        var context = await _service.ChiTietAsync(id, true, null);
        if (context == null) return NotFound();
        if (!context.Quyen.DuocNhapThay)
            return BadRequest("Chỉ nhập thay khi buổi đang chờ chốt và đã bắt đầu.");
        ViewBag.NhapThay = true;
        ViewBag.ThongTin = context;
        return View("DiemDanh", context.DiemDanh);
    }

    [Authorize(Roles = "staff")]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> NhapThay(Uc4DiemDanhVm vm)
    {
        var actor = await XacThucAsync();
        if (actor.User == null || !actor.LaStaff) return Forbid();
        var result = await _service.NhapThayAsync(vm, actor.User.Id);
        if (result.ThanhCong)
        {
            TempData["UC4_OK"] = result.ThongBao;
            return RedirectToAction(nameof(ChiTiet), new { id = vm.BuoiHocId });
        }
        var context = await _service.ChiTietAsync(vm.BuoiHocId, true, null);
        if (context == null) return NotFound();
        if (!context.Quyen.DuocNhapThay)
            return BadRequest(result.ThongBao);
        ModelState.AddModelError("", result.ThongBao);
        ViewBag.NhapThay = true;
        ViewBag.ThongTin = context;
        return View("DiemDanh", vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Chot(long id)
    {
        var actor = await XacThucAsync();
        if (actor.User == null || !actor.LaStaff) return Forbid();
        var result = await _service.ChotBuoiAsync(id, actor.User.Id);
        TempData[result.ThanhCong ? "UC4_OK" : "UC4_ERROR"] = result.ThongBao;
        return RedirectToAction(nameof(ChiTiet), new { id });
    }


    // UC4 dot 2: Dieu hanh buoi, hoc bu, GV/TA day thay.
    [HttpGet]
    public async Task<IActionResult> DieuHanh(long id)
    {
        var actor = await XacThucAsync();
        if (actor.User == null) return Forbid();
        var vm = await _service.DieuHanhAsync(id, actor.LaStaff, actor.GiangVienId);
        return vm == null ? NotFound() : View(vm);
    }

    // FR54 - huy va lui buoi theo ky nang (chi NVDT).
    [Authorize(Roles = "staff")]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> HuyVaLui(long id, string? lyDo)
    {
        var actor = await XacThucAsync();
        if (actor.User == null || !actor.LaStaff) return Forbid();
        var result = await _service.HuyVaLuiAsync(id, lyDo, actor.User.Id);
        TempData[result.ThanhCong ? "UC4_OK" : "UC4_ERROR"] = result.ThongBao;
        return RedirectToAction(nameof(DieuHanh), new { id });
    }

    // FR52 - day thay khong thay phan cong thuong xuyen.
    [Authorize(Roles = "staff")]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DayThay(long id, long? gvDayThayId, long? taDayThayId)
    {
        var actor = await XacThucAsync();
        if (actor.User == null || !actor.LaStaff) return Forbid();
        var result = await _service.ThayNguoiMotBuoiAsync(id, gvDayThayId, taDayThayId, actor.User.Id);
        TempData[result.ThanhCong ? "UC4_OK" : "UC4_ERROR"] = result.ThongBao;
        return RedirectToAction(nameof(DieuHanh), new { id });
    }

    // FR23 - buoi bo sung lop 1-1, phai kiem tra nguoi day thuc te tai ngay MOI.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ThemBuoi(long id, DateOnly ngay, TimeOnly gioBatDau,
        TimeOnly gioKetThuc, long? baiHocId, string? ghiChu)
    {
        var actor = await XacThucAsync();
        if (actor.User == null || (!actor.LaStaff && !actor.GiangVienId.HasValue)) return Forbid();
        var result = await _service.ThemBuoiBoSungAsync(id, ngay, gioBatDau,
            gioKetThuc, baiHocId, ghiChu, actor.User.Id, actor.LaStaff, actor.GiangVienId);
        TempData[result.ThanhCong ? "UC4_OK" : "UC4_ERROR"] = result.ThongBao;
        return RedirectToAction(nameof(DieuHanh), new { id });
    }

    // FR24 - NV Dao Tao xep truoc buoi.
    [Authorize(Roles = "staff")]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> XepHocBu(long id, string? maHocVien)
    {
        var actor = await XacThucAsync();
        if (actor.User == null || !actor.LaStaff) return Forbid();
        var result = await _service.XepHocBuAsync(id, maHocVien, actor.User.Id);
        TempData[result.ThanhCong ? "UC4_OK" : "UC4_ERROR"] = result.ThongBao;
        return RedirectToAction(nameof(DieuHanh), new { id });
    }

    // FR24 - GV/TA thuc te them hoc vien du them tai buoi dang dien ra.
    [Authorize(Roles = "teacher")]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DuThem(long id, string? maHocVien)
    {
        var actor = await XacThucAsync();
        if (actor.User == null || actor.LaStaff || !actor.GiangVienId.HasValue) return Forbid();
        var result = await _service.DuThemAsync(id, maHocVien, actor.User.Id, actor.GiangVienId.Value);
        TempData[result.ThanhCong ? "UC4_OK" : "UC4_ERROR"] = result.ThongBao;
        return RedirectToAction(nameof(DieuHanh), new { id });
    }

    // FR43 - huy mem luot hoc bu truoc buoi, audit ly do.
    [Authorize(Roles = "staff")]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> HuyLuotHocBu(long id, long luotId, string? lyDo)
    {
        var actor = await XacThucAsync();
        if (actor.User == null || !actor.LaStaff) return Forbid();
        var result = await _service.HuyLuotHocBuAsync(id, luotId, lyDo, actor.User.Id);
        TempData[result.ThanhCong ? "UC4_OK" : "UC4_ERROR"] = result.ThongBao;
        return RedirectToAction(nameof(DieuHanh), new { id });
    }

    // FR55: only 1-1 regular sessions; group POSTs must be rejected by the Service.
    [Authorize(Roles = "staff")]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DoiGioMotMot(long id, DateOnly ngayMoi,
        TimeOnly gioBatDauMoi, TimeOnly gioKetThucMoi)
    {
        var actor = await XacThucAsync();
        if (actor.User == null || !actor.LaStaff) return Forbid();
        var result = await _service.DoiGioMotMotAsync(id, ngayMoi,
            gioBatDauMoi, gioKetThucMoi, actor.User.Id);
        TempData[result.ThanhCong ? "UC4_OK" : "UC4_ERROR"] = result.ThongBao;
        return RedirectToAction(nameof(DieuHanh), new { id });
    }

    // FR42: staff may edit only non-attendance content after a session is locked.
    [Authorize(Roles = "staff")]
    [HttpGet]
    public async Task<IActionResult> SuaSauChot(long id)
    {
        var actor = await XacThucAsync();
        if (actor.User == null || !actor.LaStaff) return Forbid();
        var vm = await _service.XemSuaSauChotAsync(id);
        return vm == null ? NotFound() : View(vm);
    }

    [Authorize(Roles = "staff")]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SuaSauChot(Uc4SuaSauChotVm vm)
    {
        var actor = await XacThucAsync();
        if (actor.User == null || !actor.LaStaff) return Forbid();
        var result = await _service.SuaSauChotAsync(vm, actor.User.Id);
        TempData[result.ThanhCong ? "UC4_OK" : "UC4_ERROR"] = result.ThongBao;
        return RedirectToAction(result.ThanhCong ? nameof(ChiTiet) : nameof(SuaSauChot),
            new { id = vm.BuoiHocId });
    }

    // FR43 - hoc vien dong y hoc bai moi: sua bai muc tieu truoc buoi.
    [Authorize(Roles = "staff")]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SuaBaiMucTieu(long id, long luotId)
    {
        var actor = await XacThucAsync();
        if (actor.User == null || !actor.LaStaff) return Forbid();
        var result = await _service.SuaBaiMucTieuAsync(id, luotId, actor.User.Id);
        TempData[result.ThanhCong ? "UC4_OK" : "UC4_ERROR"] = result.ThongBao;
        return RedirectToAction(nameof(DieuHanh), new { id });
    }
}
