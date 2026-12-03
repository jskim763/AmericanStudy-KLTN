using AmericanStudy.Web.Data;
using AmericanStudy.Web.Models.Entities;
using AmericanStudy.Web.Services;
using AmericanStudy.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace AmericanStudy.Web.Controllers;

// UC9 - Receptionist manages room inventory/bookings; staff may read room schedule and exercise FR60.
[Authorize(Roles="receptionist,staff")]
public sealed class PhongHocController : Controller
{
    private readonly UserManager<NguoiDung> _users;
    private readonly Uc9PhongHocService _rooms;
    public PhongHocController(UserManager<NguoiDung> users,Uc9PhongHocService rooms)
    {
        _users=users;_rooms=rooms;
    }

    private async Task<NguoiDung?> TaiKhoanHoatDongAsync()
    {
        var user=await _users.GetUserAsync(User);
        return user?.TrangThai==TrangThaiTaiKhoan.Active ? user : null;
    }

    [HttpGet]
    public async Task<IActionResult> Index(long? id)
    {
        if(await TaiKhoanHoatDongAsync()==null) return Forbid();
        if (!User.IsInRole("receptionist")) return RedirectToAction(nameof(LichNgay));
        var vm=await _rooms.DanhMucAsync();
        if(id.HasValue)
        {
            var item=await _rooms.TimPhongAsync(id.Value);
            if(item==null) return NotFound();
            vm.Form=item;
        }
        return View(vm);
    }

    [Authorize(Roles="receptionist")]
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> Luu(Uc9PhongFormVm form)
    {
        var actor=await TaiKhoanHoatDongAsync();
        if(actor==null) return Forbid();
        if(!ModelState.IsValid)
        {
            var list=await _rooms.DanhMucAsync();list.Form=form;
            return View("Index",list);
        }
        var result=await _rooms.LuuPhongAsync(form,actor.Id);
        TempData[result.ThanhCong?"UC9_OK":"UC9_LOI"]=result.ThongBao;
        return RedirectToAction(nameof(Index),result.ThanhCong?null:new { id=form.Id==0?(long?)null:form.Id });
    }

    [HttpGet]
    public async Task<IActionResult> LichNgay(DateOnly? ngay, string? kieu)
    {
        if(await TaiKhoanHoatDongAsync()==null) return Forbid();
        var day=ngay??_rooms.HomNayVn;
        ViewData["Uc9KieuXem"] = kieu == "phong" ? "phong" : "buoi";
        return View(await _rooms.LichNgayAsync(day));
    }

    [Authorize(Roles="receptionist")]
    [HttpGet]
    public async Task<IActionResult> Xep(long id)
    {
        if(await TaiKhoanHoatDongAsync()==null) return Forbid();
        var vm=await _rooms.XemXepPhongAsync(id);
        return vm==null?NotFound():View(vm);
    }

    [Authorize(Roles="receptionist")]
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> Xep(long id,long phongHocId)
    {
        var actor=await TaiKhoanHoatDongAsync();
        if(actor==null) return Forbid();
        var result=await _rooms.XepPhongAsync(id,phongHocId,actor.Id);
        TempData[result.ThanhCong?"UC9_OK":"UC9_LOI"]=result.ThongBao;
        if(result.ThanhCong)
        {
            var vm=await _rooms.XemXepPhongAsync(id);
            return RedirectToAction(nameof(LichNgay),new { ngay=vm?.Buoi.Ngay });
        }
        return RedirectToAction(nameof(Xep),new { id });
    }

    [Authorize(Roles="staff")]
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> ChuyenOnline(long id,DateOnly ngay,
        string? lyDo,bool leTanDaRaSoat)
    {
        var actor=await TaiKhoanHoatDongAsync();
        if(actor==null) return Forbid();
        var result=await _rooms.ChuyenOnlineAsync(id,lyDo,leTanDaRaSoat,actor.Id);
        TempData[result.ThanhCong?"UC9_OK":"UC9_LOI"]=result.ThongBao;
        return RedirectToAction(nameof(LichNgay),new { ngay });
    }

    [HttpGet]
    public async Task<IActionResult> InLich(DateOnly? ngay)
    {
        if(await TaiKhoanHoatDongAsync()==null) return Forbid();
        var day=ngay??_rooms.HomNayVn;
        return View(await _rooms.LichNgayAsync(day));
    }
}
