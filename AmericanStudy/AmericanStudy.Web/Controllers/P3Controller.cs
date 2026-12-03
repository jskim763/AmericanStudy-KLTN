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

// P3 - BR23, UC2/UC5/UC1. Mot form doi hop dong, khong thay the UC2 gia han.
[Authorize(Roles = "staff")]
public sealed class P3Controller : Controller
{
    private readonly AmericanStudyDbContext _db;
    private readonly UserManager<NguoiDung> _users;
    private readonly TrainingTestClock _testClock;
    private readonly P3DoiHopDongService _service;
    private readonly IDataProtector _snapshotProtector;

    public P3Controller(AmericanStudyDbContext db, UserManager<NguoiDung> users,
        TrainingTestClock testClock, ILogger<P3DoiHopDongService> logger,
        IDataProtectionProvider dataProtection)
    {
        _db = db;
        _users = users;
        _testClock = testClock;
        _service = new P3DoiHopDongService(db, testClock, logger);
        _snapshotProtector = dataProtection.CreateProtector("AmericanStudy.P3.SoDuSnapshot.v1");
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
        var key = (tuKhoa ?? "").Trim();
        if (key.Length > 100) key = key[..100];
        var query = _db.HocViens.AsNoTracking().AsQueryable();
        if (key.Length > 0)
            query = query.Where(x => x.MaHocVien.Contains(key) || x.HoTen.Contains(key) ||
                x.SoDienThoai.Contains(key));
        var vm = new P3DanhSachVm
        {
            TuKhoa = key,
            DanhSach = await query.OrderBy(x => x.MaHocVien).Take(100)
                .Select(x => new P3HocVienDongVm
                {
                    HocVienId = x.Id, MaHocVien = x.MaHocVien, HoTen = x.HoTen,
                    TrangThai = x.TrangThai,
                    MaHopDongMo = _db.HopDongs.Where(h => h.HocVienId == x.Id &&
                        !h.NgayKetThuc.HasValue).Select(h => h.MaHopDong).FirstOrDefault()
                }).ToListAsync()
        };
        return View(vm);
    }

    private async Task NapDanhMucAsync(P3DoiHopDongVm vm)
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
        vm.ThanhPhan = thanhPhan.Select(tp => new P3DiemThanhPhanVm
        {
            ThanhPhanDanhGiaId = tp.Id, ChuongTrinhId = tp.ChuongTrinhId,
            TenThanhPhan = tp.TenThanhPhan, ThuTu = tp.ThuTu,
            Diem = daNhap.TryGetValue(tp.Id, out var score) ? score.Diem : null,
            DiemToiDa = daNhap.TryGetValue(tp.Id, out var max) ? max.DiemToiDa : null
        }).ToList();
        ViewBag.TimeTestOn = _testClock.IsLegacyTestMode;
    }

    [HttpGet]
    public async Task<IActionResult> DoiHopDong(long hocVienId)
    {
        if (await ActorAsync() == null) return Forbid();
        if (hocVienId <= 0) return BadRequest();
        var vm = await _service.LayFormAsync(hocVienId);
        if (vm == null)
        {
            TempData["P3Loi"] = "Không tìm thấy học viên với hợp đồng đang mở. Hãy kiểm tra P1/UC2.";
            return RedirectToAction(nameof(Index));
        }
        vm.ChuKyDoiChieu = _snapshotProtector.Protect(
            $"{vm.HocVienId}|{vm.HopDongCuId}|{vm.SoDuCuXacNhan}|{vm.NgayDoiXacNhan:yyyyMMdd}");
        await NapDanhMucAsync(vm);
        return View(vm);
    }

    private bool SnapshotHopLe(P3DoiHopDongVm vm)
    {
        try
        {
            var plain = _snapshotProtector.Unprotect(vm.ChuKyDoiChieu ?? "");
            return string.Equals(plain,
                $"{vm.HocVienId}|{vm.HopDongCuId}|{vm.SoDuCuXacNhan}|{vm.NgayDoiXacNhan:yyyyMMdd}",
                StringComparison.Ordinal);
        }
        catch (System.Security.Cryptography.CryptographicException)
        {
            return false;
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DoiHopDong(P3DoiHopDongVm vm)
    {
        var actor = await ActorAsync();
        if (actor == null) return Forbid();
        if (!SnapshotHopLe(vm))
        {
            TempData["P3Loi"] = "Form xác nhận số dư không còn hợp lệ. Hãy tải lại trang P3.";
            return RedirectToAction(nameof(DoiHopDong), new { hocVienId = vm.HocVienId });
        }
        // Explicit server-side consent validation; never trust browser-only checks.
        if (!vm.XacNhan)
            ModelState.AddModelError(nameof(vm.XacNhan),
                "Cần xác nhận đã đối chiếu số dư, ngày đổi và số buổi quy đổi.");
        if (ModelState.IsValid)
        {
            var result = await _service.DoiHopDongAsync(vm, actor.Value);
            if (result.ThanhCong)
            {
                TempData["Uc2SoBuoiOk"] = result.ThongBao;
                return RedirectToAction("ChiTiet", "SoBuoi", new { id = vm.HocVienId });
            }
            ModelState.AddModelError("", result.ThongBao);
        }
        // Chi thong tin HIEN THI lay lai tu DB; giu nguyen snapshot cu da POST
        // de mot request da cu KHONG duoc am tham cap nhat va cho ghi tiep.
        var moiNhat = await _service.LayFormAsync(vm.HocVienId);
        if (moiNhat == null) return NotFound();
        if (moiNhat.HopDongCuId != vm.HopDongCuId)
        {
            TempData["P3Loi"] = "Hợp đồng đã thay đổi; tải lại trang P3 trước khi nhập tiếp.";
            return RedirectToAction(nameof(Index));
        }
        vm.MaHocVien = moiNhat.MaHocVien;
        vm.HoTen = moiNhat.HoTen;
        vm.TrangThai = moiNhat.TrangThai;
        vm.MaHopDongCu = moiNhat.MaHopDongCu;
        vm.TenChuongTrinhCu = moiNhat.TenChuongTrinhCu;
        vm.TenHinhThucCu = moiNhat.TenHinhThucCu;
        vm.TenTrinhDoCu = moiNhat.TenTrinhDoCu;
        vm.ChuongTrinhCuId = moiNhat.ChuongTrinhCuId;
        vm.HinhThucLoaiLopCuId = moiNhat.HinhThucLoaiLopCuId;
        vm.NgayDoiDuKien = moiNhat.NgayDoiDuKien;
        vm.SoDuCuHienThi = moiNhat.SoDuCuHienThi;
        vm.TongSoCaiCu = moiNhat.TongSoCaiCu;
        vm.DaHocCu = moiNhat.DaHocCu;
        vm.MaLopHienTai = moiNhat.MaLopHienTai;
        vm.NgayVaoLopHienTai = moiNhat.NgayVaoLopHienTai;
        await NapDanhMucAsync(vm);
        return View(vm);
    }
}
