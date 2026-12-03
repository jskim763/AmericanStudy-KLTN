using AmericanStudy.Web.Data;
using AmericanStudy.Web.Models.Entities;
using AmericanStudy.Web.Services;
using AmericanStudy.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AmericanStudy.Web.Controllers;

// P1 - Tiep nhan, xac dinh trinh do va tim/xep lop. KHONG thay P3/P5/P6.
[Authorize(Roles = "staff")]
public sealed class P1Controller : Controller
{
    private readonly AmericanStudyDbContext _db;
    private readonly UserManager<NguoiDung> _users;
    private readonly P1TiepNhanService _tiepNhan;
    private readonly P1XepLopService _xepLop;
    private readonly TimeProvider _clock;

    public P1Controller(AmericanStudyDbContext db, UserManager<NguoiDung> users,
        TrainingTestClock testClock, ILogger<P1TiepNhanService> tiepNhanLogger,
        ILogger<P1XepLopService> xepLopLogger)
    {
        _db = db;
        _users = users;
        _clock = testClock.BusinessProvider;
        _tiepNhan = new P1TiepNhanService(db, _clock, tiepNhanLogger);
        _xepLop = new P1XepLopService(db, _clock, xepLopLogger);
    }

    private DateOnly HomNay() => DateOnly.FromDateTime(
        _clock.GetUtcNow().ToOffset(TimeSpan.FromHours(7)).DateTime);

    private async Task<long?> ActorAsync()
    {
        var nguoi = await _users.GetUserAsync(User);
        return nguoi != null && nguoi.TrangThai == TrangThaiTaiKhoan.Active &&
            await _users.IsInRoleAsync(nguoi, "staff") ? nguoi.Id : null;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? tuKhoa)
    {
        if (await ActorAsync() == null) return Forbid();
        var key = (tuKhoa ?? "").Trim();
        var query = _db.HocViens.AsNoTracking();
        if (key.Length > 0)
            query = query.Where(x => x.MaHocVien.Contains(key) ||
                x.HoTen.Contains(key) || x.SoDienThoai.Contains(key));
        var vm = new P1IndexVm
        {
            TuKhoa = key,
            DanhSach = await query.OrderBy(x => x.MaHocVien).Take(100)
                .Select(x => new P1HocVienItemVm
                {
                    Id = x.Id, MaHocVien = x.MaHocVien, HoTen = x.HoTen,
                    TrangThai = x.TrangThai,
                    CoHopDongMo = _db.HopDongs.Any(h =>
                        h.HocVienId == x.Id && h.NgayKetThuc == null),
                    CoLopChinh = _db.ThanhVienLops.Any(t =>
                        t.HocVienId == x.Id && !t.NgayRa.HasValue)
                }).ToListAsync()
        };
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> QuyTrinh(long hocVienId)
    {
        if (await ActorAsync() == null) return Forbid();
        if (!await _db.HocViens.AnyAsync(x => x.Id == hocVienId)) return NotFound();
        bool coHopDong = await _db.HopDongs.AnyAsync(x =>
            x.HocVienId == hocVienId && x.NgayKetThuc == null);
        return coHopDong
            ? RedirectToAction(nameof(TimLop), new { hocVienId })
            : RedirectToAction(nameof(TiepNhan), new { hocVienId });
    }

    private async Task NapDanhMucAsync(P1TiepNhanVm vm)
    {
        ViewBag.ChuongTrinhs = await _db.ChuongTrinhs.AsNoTracking()
            .OrderBy(x => x.MaChuongTrinh).ToListAsync();
        ViewBag.TrinhDos = await _db.TrinhDos.AsNoTracking()
            .OrderBy(x => x.ChuongTrinhId).ThenBy(x => x.ThuTu).ToListAsync();
        ViewBag.HinhThucLoaiLops = await _db.HinhThucLoaiLops.AsNoTracking()
            .OrderBy(x => x.HinhThuc).ThenBy(x => x.Loai).ToListAsync();
        var thanhPhan = await _db.ThanhPhanDanhGias.AsNoTracking()
            .OrderBy(x => x.ChuongTrinhId).ThenBy(x => x.ThuTu).ToListAsync();
        var daNhap = vm.ThanhPhan.GroupBy(x => x.ThanhPhanDanhGiaId)
            .ToDictionary(g => g.Key, g => g.First());
        vm.ThanhPhan = thanhPhan.Select(x => new P1DiemThanhPhanVm
        {
            ThanhPhanDanhGiaId = x.Id, ChuongTrinhId = x.ChuongTrinhId,
            TenThanhPhan = x.TenThanhPhan, ThuTu = x.ThuTu,
            Diem = daNhap.TryGetValue(x.Id, out var cu) ? cu.Diem : null,
            DiemToiDa = daNhap.TryGetValue(x.Id, out var cuMax) ? cuMax.DiemToiDa : null
        }).ToList();
    }

    [HttpGet]
    public async Task<IActionResult> TiepNhan(long hocVienId)
    {
        if (await ActorAsync() == null) return Forbid();
        var hv = await _db.HocViens.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == hocVienId);
        if (hv == null) return NotFound();
        if (await _db.HopDongs.AnyAsync(x => x.HocVienId == hv.Id && !x.NgayKetThuc.HasValue))
            return RedirectToAction(nameof(TimLop), new { hocVienId });
        var vm = new P1TiepNhanVm
        {
            HocVienId = hv.Id, MaHocVien = hv.MaHocVien, TenHocVien = hv.HoTen,
            NgayBatDau = HomNay(), SoBuoiDangKy = 30
        };
        await NapDanhMucAsync(vm);
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> TiepNhan(P1TiepNhanVm vm)
    {
        var actorId = await ActorAsync();
        if (actorId == null) return Forbid();
        var hv = await _db.HocViens.AsNoTracking().SingleOrDefaultAsync(x => x.Id == vm.HocVienId);
        if (hv == null) return NotFound();
        vm.MaHocVien = hv.MaHocVien;
        vm.TenHocVien = hv.HoTen;
        if (ModelState.IsValid)
        {
            var result = await _tiepNhan.DangKyVaXacDinhTrinhDoAsync(vm, actorId.Value);
            if (result.ThanhCong)
            {
                TempData["P1Ok"] = result.ThongBao;
                return RedirectToAction(nameof(TimLop), new { hocVienId = vm.HocVienId });
            }
            ModelState.AddModelError("", result.ThongBao);
        }
        await NapDanhMucAsync(vm);
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> TimLop(long hocVienId, DateOnly? ngayVao)
    {
        if (await ActorAsync() == null) return Forbid();
        if (hocVienId <= 0) return BadRequest();
        var vm = await _xepLop.TimLopAsync(hocVienId, ngayVao);
        if (vm == null) return NotFound();
        if (vm.TrinhDoId == null && vm.MaHopDong.Length > 0)
        {
            var chuongTrinhId = await _db.HopDongs.AsNoTracking()
                .Where(h => h.HocVienId == hocVienId && h.NgayKetThuc == null)
                .Select(h => h.ChuongTrinhId).SingleAsync();
            ViewBag.TrinhDos = await _db.TrinhDos.AsNoTracking()
                .Where(x => x.ChuongTrinhId == chuongTrinhId)
                .OrderBy(x => x.ThuTu).ToListAsync();
        }
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> XacNhanTrinhDo(P1XacNhanTrinhDoVm vm)
    {
        var actorId = await ActorAsync();
        if (actorId == null) return Forbid();
        if (!ModelState.IsValid)
            TempData["P1Loi"] = "Trình độ bắt đầu không hợp lệ.";
        else
        {
            var result = await _tiepNhan.XacNhanTrinhDoThieuAsync(vm, actorId.Value);
            TempData[result.ThanhCong ? "P1Ok" : "P1Loi"] = result.ThongBao;
        }
        return RedirectToAction(nameof(TimLop), new { hocVienId = vm.HocVienId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> XepLop(P1XepLopVm vm)
    {
        var actorId = await ActorAsync();
        if (actorId == null) return Forbid();
        if (!ModelState.IsValid)
            TempData["P1Loi"] = "Ngày vào hoặc mã lớp không hợp lệ.";
        else
        {
            var result = await _xepLop.XepLopAsync(vm, actorId.Value);
            TempData[result.ThanhCong ? "P1Ok" : "P1Loi"] = result.ThongBao;
        }
        return RedirectToAction(nameof(TimLop), new { hocVienId = vm.HocVienId });
    }
}
