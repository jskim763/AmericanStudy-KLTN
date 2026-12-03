using System;
using System.Linq;
using AmericanStudy.Web.Data;
using AmericanStudy.Web.Models.Entities;
using AmericanStudy.Web.Services;
using AmericanStudy.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AmericanStudy.Web.Controllers;

// FR44: locked attendance history for the signed-in student ONLY.
// The route has no student ID parameter. Never trust an ID in the URL/query.
[Authorize(Roles = "student")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class BuoiHocCuaToiController : Controller
{
    private readonly AmericanStudyDbContext _db;
    private readonly UserManager<NguoiDung> _users;
    private readonly TrainingTestClock _clock;

    public BuoiHocCuaToiController(AmericanStudyDbContext db,
        UserManager<NguoiDung> users, TrainingTestClock clock)
    {
        _db = db;
        _users = users;
        _clock = clock;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? cheDo, long? lopHocId, int trang = 1)
    {
        var user = await _users.GetUserAsync(User);
        if (user == null || user.TrangThai != TrangThaiTaiKhoan.Active ||
            !await _users.IsInRoleAsync(user, "student")) return Forbid();

        var vm = new G2BuoiHocCuaToiVm { HomNay = _clock.BusinessTodayVn };
        var hv = await _db.HocViens.AsNoTracking()
            .Where(x => x.TaiKhoanId == user.Id)
            .Select(x => new { x.Id, x.MaHocVien, x.HoTen })
            .SingleOrDefaultAsync();
        if (hv == null)
        {
            vm.ChuaLienKet = true;
            return View(vm);
        }
        vm.MaHocVien = hv.MaHocVien;
        vm.HoTen = hv.HoTen;
        vm.CheDo = cheDo is "all" or "lop" ? cheDo : "30";
        vm.Trang = Math.Clamp(trang, 1, 100000);

        // Query filters on soft-deleted entities must not suppress legitimate
        // historical attendance when a student transferred or a class closed.
        // Still restrict to non-deleted attendance, locked/non-cancelled lessons
        // and the verified student profile before building any result.
        var scope = _db.LuotThamDus.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.HocVienId == hv.Id && x.DeletedAt == null &&
                x.CoMat.HasValue &&
                x.BuoiHoc.TrangThai == TrangThaiBuoiHoc.Locked);

        vm.LopHocs = await scope
            .Select(x => new G2LichDayBoLocVm
            {
                Id = x.BuoiHoc.CaGoc.LopHocId,
                Ten = x.BuoiHoc.CaGoc.LopHoc.MaLop
            }).Distinct().OrderBy(x => x.Ten).ToListAsync();

        if (vm.CheDo == "30")
        {
            var tuNgay = vm.HomNay.AddDays(-29);
            scope = scope.Where(x => x.BuoiHoc.Ngay >= tuNgay &&
                x.BuoiHoc.Ngay <= vm.HomNay);
        }
        else if (vm.CheDo == "lop")
        {
            if (!lopHocId.HasValue ||
                !vm.LopHocs.Any(x => x.Id == lopHocId.Value))
                return BadRequest("Lớp không thuộc lịch sử buổi học của tài khoản này.");
            vm.LopHocId = lopHocId;
            scope = scope.Where(x => x.BuoiHoc.CaGoc.LopHocId == lopHocId.Value);
        }
        vm.TongDong = await scope.CountAsync();
        var skip = (vm.Trang - 1) * vm.SoDongMoiTrang;
        vm.DanhSach = await scope
            .OrderByDescending(x => x.BuoiHoc.Ngay)
            .ThenByDescending(x => x.BuoiHoc.GioBatDau)
            .ThenByDescending(x => x.Id)
            .Skip(skip).Take(vm.SoDongMoiTrang)
            .Select(x => new G2BuoiHocCuaToiDongVm
            {
                BuoiId = x.BuoiHocId,
                Ngay = x.BuoiHoc.Ngay,
                GioBatDau = x.BuoiHoc.GioBatDau,
                GioKetThuc = x.BuoiHoc.GioKetThuc,
                MaLop = x.BuoiHoc.CaGoc.LopHoc.MaLop,
                KyNang = x.BuoiHoc.CaGoc.KyNang.TenKyNang,
                BaiHoc = x.BuoiHoc.BaiHoc == null ? null : x.BuoiHoc.BaiHoc.TenBai,
                Loai = x.Loai,
                CoMat = x.CoMat!.Value,
                GhiChu = x.BuoiHoc.GhiChu,
                NhanXet = x.NhanXet,
                DiemLamBai = x.DiemLamBai
            }).ToListAsync();
        return View(vm);
    }
}
