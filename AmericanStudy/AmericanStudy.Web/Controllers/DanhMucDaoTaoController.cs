using AmericanStudy.Web.Data;
using AmericanStudy.Web.Models.Entities;
using AmericanStudy.Web.Services;
using AmericanStudy.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AmericanStudy.Web.Controllers;

// UC2 / FR07. Moi POST co antiforgery, kiem tra quyen va user ACTIVE.
[Authorize(Roles = "staff")]
public class DanhMucDaoTaoController : Controller
{
    private readonly AmericanStudyDbContext _db;
    private readonly UserManager<NguoiDung> _users;
    private readonly Uc2DanhMucService _service;

    public DanhMucDaoTaoController(AmericanStudyDbContext db,
        UserManager<NguoiDung> users, ILogger<Uc2DanhMucService> serviceLogger,
        TrainingTestClock testClock)
    {
        _db = db;
        _users = users;
        _service = new Uc2DanhMucService(db, serviceLogger, testClock);
    }

    private async Task<long?> ActorAsync()
    {
        var u = await _users.GetUserAsync(User);
        if (u == null || u.TrangThai != "active" || !await _users.IsInRoleAsync(u, "staff"))
            return null;
        return u.Id;
    }

    private void ThongBao(Uc2KetQua ketQua)
    {
        TempData[ketQua.ThanhCong ? "Uc2ThongBao" : "Uc2Loi"] = ketQua.ThongBao;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        if (await ActorAsync() == null) return Forbid();
        var danhSach = await _db.ChuongTrinhs.AsNoTracking()
            .OrderBy(x => x.MaChuongTrinh).ToListAsync();
        return View(danhSach);
    }

    [HttpGet]
    public async Task<IActionResult> TaoChuongTrinh()
    {
        if (await ActorAsync() == null) return Forbid();
        return View(new Uc2TaoChuongTrinhVm());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> TaoChuongTrinh(Uc2TaoChuongTrinhVm vm)
    {
        var actor = await ActorAsync();
        if (actor == null) return Forbid();
        if (!ModelState.IsValid) return View(vm);
        var ketQua = await _service.TaoChuongTrinhAsync(vm, actor.Value);
        if (!ketQua.ThanhCong)
        {
            ModelState.AddModelError("", ketQua.ThongBao);
            return View(vm);
        }
        ThongBao(ketQua);
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> ChiTiet(long id)
    {
        if (await ActorAsync() == null) return Forbid();
        var chuongTrinh = await _db.ChuongTrinhs.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == id);
        if (chuongTrinh == null) return NotFound();
        return View(new Uc2ChiTietChuongTrinhVm
        {
            ChuongTrinh = chuongTrinh,
            KyNangs = await _db.KyNangs.AsNoTracking()
                .Where(x => x.ChuongTrinhId == id)
                .OrderBy(x => x.ThuTu).ThenBy(x => x.MaKyNang).ToListAsync(),
            TrinhDos = await _db.TrinhDos.AsNoTracking()
                .Where(x => x.ChuongTrinhId == id).OrderBy(x => x.ThuTu).ToListAsync(),
            ThanhPhans = await _db.ThanhPhanDanhGias.AsNoTracking()
                .Where(x => x.ChuongTrinhId == id).OrderBy(x => x.ThuTu).ToListAsync(),
            DaCoLop = await _db.LopHocs.IgnoreQueryFilters()
                .AnyAsync(x => x.TrinhDo.ChuongTrinhId == id)
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SuaChuongTrinh(Uc2SuaChuongTrinhVm vm)
    {
        var actor = await ActorAsync();
        if (actor == null) return Forbid();
        if (!ModelState.IsValid)
        {
            TempData["Uc2Loi"] = "Mã hoặc tên chương trình không hợp lệ.";
            return RedirectToAction(nameof(ChiTiet), new { id = vm.Id });
        }
        ThongBao(await _service.SuaChuongTrinhAsync(vm, actor.Value));
        return RedirectToAction(nameof(ChiTiet), new { id = vm.Id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ThemKyNang(Uc2ThemKyNangVm vm)
    {
        var actor = await ActorAsync();
        if (actor == null) return Forbid();
        ThongBao(ModelState.IsValid
            ? await _service.ThemKyNangAsync(vm, actor.Value)
            : Uc2KetQua.Loi("Thông tin kỹ năng không hợp lệ."));
        return RedirectToAction(nameof(ChiTiet), new { id = vm.ChuongTrinhId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SuaTenKyNang(Uc2SuaTenKyNangVm vm)
    {
        var actor = await ActorAsync();
        if (actor == null) return Forbid();
        ThongBao(ModelState.IsValid
            ? await _service.SuaTenKyNangAsync(vm, actor.Value)
            : Uc2KetQua.Loi("Tên kỹ năng không hợp lệ."));
        return RedirectToAction(nameof(ChiTiet), new { id = vm.ChuongTrinhId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> XoaKyNang(long id, long chuongTrinhId)
    {
        var actor = await ActorAsync();
        if (actor == null) return Forbid();
        ThongBao(await _service.XoaKyNangAsync(id, actor.Value));
        return RedirectToAction(nameof(ChiTiet), new { id = chuongTrinhId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ThemTrinhDo(Uc2ThemTrinhDoVm vm)
    {
        var actor = await ActorAsync();
        if (actor == null) return Forbid();
        ThongBao(ModelState.IsValid
            ? await _service.ThemTrinhDoAsync(vm, actor.Value)
            : Uc2KetQua.Loi("Thông tin trình độ không hợp lệ."));
        return RedirectToAction(nameof(ChiTiet), new { id = vm.ChuongTrinhId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SuaTrinhDo(Uc2SuaTrinhDoVm vm)
    {
        var actor = await ActorAsync();
        if (actor == null) return Forbid();
        ThongBao(ModelState.IsValid
            ? await _service.SuaTrinhDoAsync(vm, actor.Value)
            : Uc2KetQua.Loi("Thông tin trình độ không hợp lệ."));
        return RedirectToAction(nameof(ChiTiet), new { id = vm.ChuongTrinhId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DatTrinhDoCuoi(long id, long chuongTrinhId)
    {
        var actor = await ActorAsync();
        if (actor == null) return Forbid();
        ThongBao(await _service.DatTrinhDoCuoiAsync(id, actor.Value));
        return RedirectToAction(nameof(ChiTiet), new { id = chuongTrinhId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ThemThanhPhan(Uc2ThemThanhPhanVm vm)
    {
        var actor = await ActorAsync();
        if (actor == null) return Forbid();
        ThongBao(ModelState.IsValid
            ? await _service.ThemThanhPhanAsync(vm, actor.Value)
            : Uc2KetQua.Loi("Thông tin thành phần đánh giá không hợp lệ."));
        return RedirectToAction(nameof(ChiTiet), new { id = vm.ChuongTrinhId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SuaThanhPhan(Uc2SuaThanhPhanVm vm)
    {
        var actor = await ActorAsync();
        if (actor == null) return Forbid();
        ThongBao(ModelState.IsValid
            ? await _service.SuaThanhPhanAsync(vm, actor.Value)
            : Uc2KetQua.Loi("Thông tin thành phần đánh giá không hợp lệ."));
        return RedirectToAction(nameof(ChiTiet), new { id = vm.ChuongTrinhId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> XoaThanhPhan(long id, long chuongTrinhId)
    {
        var actor = await ActorAsync();
        if (actor == null) return Forbid();
        ThongBao(await _service.XoaThanhPhanAsync(id, actor.Value));
        return RedirectToAction(nameof(ChiTiet), new { id = chuongTrinhId });
    }
}
