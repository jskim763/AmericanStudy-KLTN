using AmericanStudy.Web.Data;
using AmericanStudy.Web.Models.Entities;
using AmericanStudy.Web.Services;
using AmericanStudy.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace AmericanStudy.Web.Controllers;

// P4: BR08 lop; BR07 tien do; BR16 xu ly tung hoc vien;
// BR20 mo khoa Advanced trong cung lop (ban va rieng can review).
[Authorize(Roles = "staff")]
public sealed class P4Controller : Controller
{
    private readonly P4LenTrinhDoService _service;
    private readonly P4TienDoHocVienService _tienDo;
    private readonly P4XuLyHocVienService _xuLy;
    private readonly P4MoKhoaAdvancedService _advanced;
    private readonly UserManager<NguoiDung> _users;

    public P4Controller(AmericanStudyDbContext db, TrainingTestClock testClock,
        ILogger<P4LenTrinhDoService> logger, UserManager<NguoiDung> users,
        ILogger<P4XuLyHocVienService> xuLyLogger,
        ILogger<P4MoKhoaAdvancedService> advancedLogger)
    {
        _service = new P4LenTrinhDoService(db, testClock, logger);
        _tienDo = new P4TienDoHocVienService(db, testClock);
        _xuLy = new P4XuLyHocVienService(db, testClock, xuLyLogger, logger);
        _advanced = new P4MoKhoaAdvancedService(db, testClock, advancedLogger);
        _users = users;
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
        return View(await _service.LayDanhSachAsync(tuKhoa));
    }

    [HttpGet]
    public async Task<IActionResult> ChiTiet(long lopHocId)
    {
        if (await ActorAsync() == null) return Forbid();
        if (lopHocId <= 0) return BadRequest();
        var vm = await _service.LayChiTietAsync(lopHocId);
        return vm == null ? NotFound() : View(vm);
    }

    // Staff-only read-only view; never updates a student/contract/class.
    [HttpGet]
    public async Task<IActionResult> TienDoHocVien(long lopHocId, long hocVienId)
    {
        if (await ActorAsync() == null) return Forbid();
        if (lopHocId <= 0 || hocVienId <= 0) return BadRequest();
        var vm = await _tienDo.LayTienDoAsync(lopHocId, hocVienId);
        return vm == null ? NotFound() : View(vm);
    }

    // P4/BR16: staff chooses per-student branch after BR08 and P6 class creation.
    [HttpGet]
    public async Task<IActionResult> XuLyHocVien(long lopHocId, long hocVienId)
    {
        if (await ActorAsync() == null) return Forbid();
        if (lopHocId <= 0 || hocVienId <= 0) return BadRequest();
        var vm = await _xuLy.LayFormAsync(lopHocId, hocVienId);
        return vm == null ? NotFound() : View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> XacNhanXuLyHocVien(P4QuyetDinhHocVienVm input)
    {
        var actorId = await ActorAsync();
        if (actorId == null) return Forbid();
        if (input.LopCuId <= 0 || input.HocVienId <= 0) return BadRequest();
        var result = !ModelState.IsValid
            ? P4KetQua.Loi("Thông tin xác nhận BR16 không hợp lệ; tải lại trang.")
            : await _xuLy.XuLyAsync(input, actorId.Value);
        TempData[result.ThanhCong ? "P4Ok" : "P4Loi"] = result.ThongBao;
        return result.ThanhCong
            ? RedirectToAction(nameof(ChiTiet), new { lopHocId = input.LopCuId })
            : RedirectToAction(nameof(XuLyHocVien), new
                { lopHocId = input.LopCuId, hocVienId = input.HocVienId });
    }

    // Advanced BR20: nhac va mo khoa trong cung lop, khong qua P6 tao lop moi.
    [HttpGet]
    public async Task<IActionResult> MoKhoaAdvanced(long lopHocId)
    {
        if (await ActorAsync() == null) return Forbid();
        if (lopHocId <= 0) return BadRequest();
        var vm = await _advanced.LayFormAsync(lopHocId);
        return vm == null ? NotFound() : View(vm);
    }

    // Read-only POST: xem truoc ca/GV/ngay va canh bao, khong ghi DB.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> XemTruocMoKhoaAdvanced(P4MoKhoaAdvancedVm input)
    {
        if (await ActorAsync() == null) return Forbid();
        if (input.LopHocId <= 0) return BadRequest();
        if (!ModelState.IsValid)
        {
            TempData["P4Loi"] = "Ngày/ca/giờ/giảng viên chưa hợp lệ; kiểm tra rồi xem trước lại.";
            return RedirectToAction(nameof(MoKhoaAdvanced), new { lopHocId = input.LopHocId });
        }
        var (form, err) = await _advanced.XemTruocAsync(input);
        if (form == null)
        {
            TempData["P4Loi"] = err ?? "Không thể đối chiếu; tải lại trang.";
            return RedirectToAction(nameof(MoKhoaAdvanced), new { lopHocId = input.LopHocId });
        }
        return View("MoKhoaAdvanced", form);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> XacNhanMoKhoaAdvanced(P4MoKhoaAdvancedVm input)
    {
        var actorId = await ActorAsync();
        if (actorId == null) return Forbid();
        if (input.LopHocId <= 0) return BadRequest();
        var result = !ModelState.IsValid
            ? P4KetQua.Loi("Thông tin mở khóa Advanced không hợp lệ. Tải lại trang.")
            : await _advanced.MoKhoaAsync(input, actorId.Value);
        TempData[result.ThanhCong ? "P4Ok" : "P4Loi"] = result.ThongBao;
        return result.ThanhCong
            ? RedirectToAction(nameof(ChiTiet), new { lopHocId = input.LopHocId })
            : RedirectToAction(nameof(MoKhoaAdvanced), new { lopHocId = input.LopHocId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> XacNhanLenTrinhDo(P4XacNhanLopVm input)
    {
        var actorId = await ActorAsync();
        if (actorId == null) return Forbid();
        if (input.LopHocId <= 0) return BadRequest();
        var result = !ModelState.IsValid
            ? P4KetQua.Loi("Thông tin đối chiếu P4 không hợp lệ; vui lòng tải lại trang.")
            : await _service.XacNhanLenTrinhDoAsync(input, actorId.Value);
        TempData[result.ThanhCong ? "P4Ok" : "P4Loi"] = result.ThongBao;
        return RedirectToAction(nameof(ChiTiet), new { lopHocId = input.LopHocId });
    }
}
