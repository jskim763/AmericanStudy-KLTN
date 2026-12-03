using AmericanStudy.Web.Data;
using AmericanStudy.Web.Models.Entities;
using AmericanStudy.Web.Services;
using AmericanStudy.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AmericanStudy.Web.Controllers;

[Authorize(Roles = "staff")]
public class BaiHocController : Controller
{
    private readonly AmericanStudyDbContext _db;
    private readonly UserManager<NguoiDung> _users;
    private readonly Uc2DanhMucService _service;
    private readonly Uc2NhapNhanhBaiHocService _nhapNhanh;

    public BaiHocController(AmericanStudyDbContext db,
        UserManager<NguoiDung> users, ILogger<Uc2DanhMucService> serviceLogger,
        ILogger<Uc2NhapNhanhBaiHocService> nhapNhanhLogger,
        IDataProtectionProvider protection, TrainingTestClock testClock)
    {
        _db = db;
        _users = users;
        _service = new Uc2DanhMucService(db, serviceLogger, testClock);
        _nhapNhanh = new Uc2NhapNhanhBaiHocService(db, nhapNhanhLogger, protection, testClock);
    }

    private async Task<long?> ActorAsync()
    {
        var u = await _users.GetUserAsync(User);
        if (u == null || u.TrangThai != "active" || !await _users.IsInRoleAsync(u, "staff"))
            return null;
        return u.Id;
    }

    [HttpGet]
    public async Task<IActionResult> Index(long? chuongTrinhId, long? trinhDoId, long? kyNangId)
    {
        if (await ActorAsync() == null) return Forbid();
        var query = _db.BaiHocs.AsNoTracking()
            .Include(x => x.TrinhDo).ThenInclude(x => x.ChuongTrinh)
            .Include(x => x.KyNang).AsQueryable();
        if (chuongTrinhId.HasValue)
            query = query.Where(x => x.TrinhDo.ChuongTrinhId == chuongTrinhId.Value);
        if (trinhDoId.HasValue)
            query = query.Where(x => x.TrinhDoId == trinhDoId.Value);
        if (kyNangId.HasValue)
            query = query.Where(x => x.KyNangId == kyNangId.Value);

        return View(new Uc2DanhSachBaiHocVm
        {
            ChuongTrinhId = chuongTrinhId,
            TrinhDoId = trinhDoId,
            KyNangId = kyNangId,
            ChuongTrinhs = await _db.ChuongTrinhs.AsNoTracking()
                .OrderBy(x => x.MaChuongTrinh).ToListAsync(),
            TrinhDos = await _db.TrinhDos.AsNoTracking()
                .Include(x => x.ChuongTrinh)
                .OrderBy(x => x.ChuongTrinhId).ThenBy(x => x.ThuTu).ToListAsync(),
            KyNangs = await _db.KyNangs.AsNoTracking()
                .Include(x => x.ChuongTrinh)
                .OrderBy(x => x.ChuongTrinhId).ThenBy(x => x.ThuTu).ToListAsync(),
            BaiHocs = await query.OrderBy(x => x.TrinhDo.ChuongTrinhId)
                .ThenBy(x => x.TrinhDo.ThuTu).ThenBy(x => x.KyNang.ThuTu)
                .ThenBy(x => x.SoThuTu).ToListAsync(),
            D17 = await _service.D17Async(chuongTrinhId)
        });
    }

    private async Task NapDanhMucAsync()
    {
        ViewBag.TrinhDos = await _db.TrinhDos.AsNoTracking()
            .Include(x => x.ChuongTrinh)
            .OrderBy(x => x.ChuongTrinhId).ThenBy(x => x.ThuTu).ToListAsync();
        ViewBag.KyNangs = await _db.KyNangs.AsNoTracking()
            .Include(x => x.ChuongTrinh)
            .OrderBy(x => x.ChuongTrinhId).ThenBy(x => x.ThuTu).ToListAsync();
    }

    [HttpGet]
    public async Task<IActionResult> TaoMoi(long? trinhDoId, long? kyNangId)
    {
        if (await ActorAsync() == null) return Forbid();
        await NapDanhMucAsync();
        return View(new Uc2BaiHocVm { TrinhDoId = trinhDoId ?? 0,
            KyNangId = kyNangId ?? 0 });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> TaoMoi(Uc2BaiHocVm vm)
    {
        var actor = await ActorAsync();
        if (actor == null) return Forbid();
        if (ModelState.IsValid)
        {
            var r = await _service.TaoBaiHocAsync(vm, actor.Value);
            if (r.ThanhCong)
            {
                TempData["Uc2ThongBao"] = r.ThongBao;
                return RedirectToAction(nameof(Index), new { trinhDoId = vm.TrinhDoId, kyNangId = vm.KyNangId });
            }
            ModelState.AddModelError("", r.ThongBao);
        }
        await NapDanhMucAsync();
        return View(vm);
    }

    // A1 - 15 lesson names in one program / level / skill. Read-only preview first.
    [HttpGet]
    public async Task<IActionResult> NhapNhanh(long? trinhDoId, long? kyNangId)
    {
        if (await ActorAsync() == null) return Forbid();
        var vm = new Uc2NhapNhanhBaiHocVm
        {
            TrinhDoId = trinhDoId ?? 0,
            KyNangId = kyNangId ?? 0
        };
        if (trinhDoId.HasValue)
            vm.ChuongTrinhId = await _db.TrinhDos.AsNoTracking()
                .Where(t => t.Id == trinhDoId.Value)
                .Select(t => t.ChuongTrinhId).FirstOrDefaultAsync();
        await NapDanhMucAsync();
        ViewBag.ChuongTrinhs = await _db.ChuongTrinhs.AsNoTracking()
            .OrderBy(x => x.MaChuongTrinh).ToListAsync();
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> XemTruocNhapNhanh(Uc2NhapNhanhBaiHocVm vm)
    {
        var actor = await ActorAsync();
        if (actor == null) return Forbid();
        vm.TokenXemTruoc = null;
        vm.CacDong.Clear();
        if (ModelState.IsValid)
        {
            var loi = await _nhapNhanh.XemTruocAsync(vm, actor.Value);
            if (loi != null) ModelState.AddModelError("", loi);
        }
        await NapDanhMucAsync();
        ViewBag.ChuongTrinhs = await _db.ChuongTrinhs.AsNoTracking()
            .OrderBy(x => x.MaChuongTrinh).ToListAsync();
        return View("NhapNhanh", vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> XacNhanNhapNhanh(Uc2NhapNhanhBaiHocVm vm)
    {
        var actor = await ActorAsync();
        if (actor == null) return Forbid();
        if (ModelState.IsValid)
        {
            var ketQua = await _nhapNhanh.XacNhanAsync(vm, actor.Value);
            if (ketQua.ThanhCong)
            {
                TempData["Uc2ThongBao"] = ketQua.ThongBao;
                return RedirectToAction(nameof(Index), new
                {
                    chuongTrinhId = vm.ChuongTrinhId,
                    trinhDoId = vm.TrinhDoId, kyNangId = vm.KyNangId
                });
            }
            ModelState.AddModelError("", ketQua.ThongBao);
        }
        // A failed confirmation must never retain a reusable preview token.
        vm.TokenXemTruoc = null;
        vm.CacDong.Clear();
        await NapDanhMucAsync();
        ViewBag.ChuongTrinhs = await _db.ChuongTrinhs.AsNoTracking()
            .OrderBy(x => x.MaChuongTrinh).ToListAsync();
        return View("NhapNhanh", vm);
    }

    [HttpGet]
    public async Task<IActionResult> CapNhat(long id)
    {
        if (await ActorAsync() == null) return Forbid();
        var b = await _db.BaiHocs.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id);
        if (b == null) return NotFound();
        await NapDanhMucAsync();
        return View(new Uc2BaiHocVm { Id = b.Id, TrinhDoId = b.TrinhDoId,
            KyNangId = b.KyNangId, SoThuTu = b.SoThuTu,
            TenBai = b.TenBai, NoiDungChuan = b.NoiDungChuan });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CapNhat(Uc2BaiHocVm vm)
    {
        var actor = await ActorAsync();
        if (actor == null) return Forbid();
        if (vm.Id <= 0) return BadRequest();
        if (ModelState.IsValid)
        {
            var r = await _service.SuaBaiHocAsync(vm, actor.Value);
            if (r.ThanhCong)
            {
                TempData["Uc2ThongBao"] = r.ThongBao;
                return RedirectToAction(nameof(Index), new { trinhDoId = vm.TrinhDoId, kyNangId = vm.KyNangId });
            }
            ModelState.AddModelError("", r.ThongBao);
        }
        await NapDanhMucAsync();
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Xoa(long id)
    {
        var actor = await ActorAsync();
        if (actor == null) return Forbid();
        var r = await _service.XoaMemBaiHocAsync(id, actor.Value);
        TempData[r.ThanhCong ? "Uc2ThongBao" : "Uc2Loi"] = r.ThongBao;
        return RedirectToAction(nameof(Index));
    }
}
