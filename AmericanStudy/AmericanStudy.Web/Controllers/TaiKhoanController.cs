
using AmericanStudy.Web.Models.Entities;
using AmericanStudy.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace AmericanStudy.Web.Controllers;

public class TaiKhoanController : Controller
{
    private readonly SignInManager<NguoiDung> _signInManager;

    public TaiKhoanController(
        SignInManager<NguoiDung> signInManager)
    {
        _signInManager = signInManager;
    }

    // ==========================================
    // 1. HIEN THI MAN HINH DANG NHAP
    // ==========================================

    [HttpGet]
    [AllowAnonymous]
    public IActionResult DangNhap(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        ViewData["ReturnUrl"] =
            !string.IsNullOrWhiteSpace(returnUrl)
            && Url.IsLocalUrl(returnUrl)
                ? returnUrl
                : null;

        return View(new DangNhapViewModel());
    }

    // ==========================================
    // 2. XU LY DANG NHAP
    // ==========================================

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DangNhap(
        DangNhapViewModel model,
        string? returnUrl = null)
    {
        ViewData["ReturnUrl"] =
            !string.IsNullOrWhiteSpace(returnUrl)
            && Url.IsLocalUrl(returnUrl)
                ? returnUrl
                : null;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var tenDangNhap = model.TenDangNhap.Trim();

        // Identity kiem tra mat khau, trang thai
        // tai khoan va so lan dang nhap sai.
        var result = await _signInManager.PasswordSignInAsync(
            tenDangNhap,
            model.MatKhau,
            model.GhiNhoDangNhap,
            lockoutOnFailure: true);

        if (result.Succeeded)
        {
            // Chi cho chuyen huong trong website
            if (!string.IsNullOrWhiteSpace(returnUrl)
                && Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }

            return RedirectToAction("Index", "Home");
        }

        if (result.IsLockedOut)
        {
            ModelState.AddModelError(
                string.Empty,
                "Tài khoản đang bị khóa đăng nhập tạm thời.");
        }
        else
        {
            ModelState.AddModelError(
                string.Empty,
                "Đăng nhập không thành công. Vui lòng kiểm tra thông tin hoặc trạng thái tài khoản.");
        }

        return View(model);
    }

    // ==========================================
    // 3. DANG XUAT
    // ==========================================

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DangXuat()
    {
        await _signInManager.SignOutAsync();

        return RedirectToAction(nameof(DangNhap));
    }

    // ==========================================
    // 4. KHONG CO QUYEN TRUY CAP
    // ==========================================

    [HttpGet]
    [AllowAnonymous]
    public IActionResult KhongCoQuyen()
    {
        return View();
    }
}
