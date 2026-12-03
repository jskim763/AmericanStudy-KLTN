
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AmericanStudy.Web.Controllers;

// Controller tam dung de kiem tra phan quyen
public class KiemTraQuyenController : Controller
{
    // Chi tai khoan admin duoc truy cap
    [HttpGet]
    [Authorize(Roles = "admin")]
    public IActionResult Admin()
    {
        return Content(
            "THANH CONG! Ban co quyen admin. " +
            "Tai khoan: " + User.Identity?.Name);
    }

    // Chi tai khoan teacher duoc truy cap
    [HttpGet]
    [Authorize(Roles = "teacher")]
    public IActionResult Teacher()
    {
        return Content(
            "THANH CONG! Ban co quyen teacher. " +
            "Tai khoan: " + User.Identity?.Name);
    }
}
