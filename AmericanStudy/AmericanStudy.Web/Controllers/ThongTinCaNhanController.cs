using AmericanStudy.Web.Data;
using AmericanStudy.Web.Models.Entities;
using AmericanStudy.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AmericanStudy.Web.Controllers;

// UC1 - FR40: hoc vien chi duoc xem ho so lien ket voi tai khoan dang nhap.
[Authorize(Roles = "student")]
public sealed class ThongTinCaNhanController : Controller
{
    private readonly AmericanStudyDbContext _db;
    private readonly UserManager<NguoiDung> _users;

    public ThongTinCaNhanController(AmericanStudyDbContext db,
        UserManager<NguoiDung> users)
    {
        _db = db;
        _users = users;
    }

    // Khong nhan hocVienId: KHONG cho chon ID hoc vien tren URL.
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var actor = await _users.GetUserAsync(User);
        if (actor == null || actor.TrangThai != TrangThaiTaiKhoan.Active ||
            !await _users.IsInRoleAsync(actor, "student"))
            return Forbid();

        var vm = new Uc1TuXemHoSoVm();
        vm.HocVien = await _db.HocViens.AsNoTracking()
            .Where(x => x.TaiKhoanId == actor.Id)
            .Select(x => new ChiTietHocVienViewModel
            {
                Id = x.Id,
                MaHocVien = x.MaHocVien,
                HoTen = x.HoTen,
                SoDienThoai = x.SoDienThoai,
                Email = x.Email,
                NgaySinh = x.NgaySinh,
                GioiTinh = x.GioiTinh,
                HoTenPhuHuynh = x.HoTenPhuHuynh,
                SdtPhuHuynh = x.SdtPhuHuynh,
                TrangThai = x.TrangThai,
                TenTrinhDo = x.TrinhDo != null ? x.TrinhDo.TenTrinhDo : "",
                NguoiPhuTrachId = x.NguoiPhuTrachId,
                NguoiPhuTrach = x.NguoiPhuTrach.UserName ?? ""
            }).SingleOrDefaultAsync();

        // Tai khoan student co the chua duoc gan ho so: khong lo thong tin ai khac.
        if (vm.HocVien != null)
        {
            vm.LichRanh = await _db.LichRanhHocViens.AsNoTracking()
                .Where(x => x.HocVienId == vm.HocVien.Id)
                .OrderBy(x => x.Thu).ThenBy(x => x.GioBatDau)
                .Select(x => new Uc1LichRanhCaNhanVm
                {
                    Thu = x.Thu,
                    GioBatDau = x.GioBatDau,
                    GioKetThuc = x.GioKetThuc
                }).ToListAsync();
        }
        return View(vm);
    }
}
