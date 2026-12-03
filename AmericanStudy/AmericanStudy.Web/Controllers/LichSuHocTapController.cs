using AmericanStudy.Web.Data;
using AmericanStudy.Web.Models.Entities;
using AmericanStudy.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AmericanStudy.Web.Controllers;

// UC1 - FR06: Tra cuu lich su hoc tap xuyen lop/trinh do, chi doc.
[Authorize(Roles = "staff")]
public sealed class LichSuHocTapController : Controller
{
    private readonly AmericanStudyDbContext _db;
    private readonly UserManager<NguoiDung> _users;

    public LichSuHocTapController(AmericanStudyDbContext db,
        UserManager<NguoiDung> users)
    {
        _db = db;
        _users = users;
    }

    [HttpGet]
    public async Task<IActionResult> ChiTiet(long id)
    {
        var actor = await _users.GetUserAsync(User);
        if (actor == null || actor.TrangThai != TrangThaiTaiKhoan.Active ||
            !await _users.IsInRoleAsync(actor, "staff"))
            return Forbid();

        if (id <= 0) return BadRequest();

        var vm = await _db.HocViens.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new Uc1LichSuHocTapVm
            {
                HocVienId = x.Id,
                MaHocVien = x.MaHocVien,
                HoTen = x.HoTen,
                TrangThai = x.TrangThai
            }).SingleOrDefaultAsync();
        if (vm == null) return NotFound();

        // Giai doan tham gia: giu tung giai doan, khong gop lai theo lop.
        vm.GiaiDoanLop = await _db.ThanhVienLops.AsNoTracking()
            .Where(x => x.HocVienId == id)
            .OrderByDescending(x => x.NgayVao).ThenByDescending(x => x.Id)
            .Select(x => new Uc1GiaiDoanLopVm
            {
                MaLop = x.LopHoc.MaLop,
                ChuongTrinh = x.LopHoc.TrinhDo.ChuongTrinh.TenChuongTrinh,
                TrinhDo = x.LopHoc.TrinhDo.TenTrinhDo,
                NgayVao = x.NgayVao,
                NgayRa = x.NgayRa,
                TrangThaiLop = x.LopHoc.TrangThai
            }).ToListAsync();

        // Giu lich su ca luot hoc bu da huy mem / buoi da huy;
        // hien nhan ro, khong tinh chung thanh Co Mat hop le.
        vm.LuotHoc = await _db.LuotThamDus.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.HocVienId == id)
            .OrderByDescending(x => x.BuoiHoc.Ngay)
            .ThenByDescending(x => x.Id)
            .Select(x => new Uc1LuotHocVm
            {
                MaLop = x.BuoiHoc.CaGoc.LopHoc.MaLop,
                ChuongTrinh = x.BuoiHoc.CaGoc.LopHoc.TrinhDo.ChuongTrinh.TenChuongTrinh,
                TrinhDo = x.BuoiHoc.CaGoc.LopHoc.TrinhDo.TenTrinhDo,
                KyNang = x.BuoiHoc.CaGoc.KyNang.TenKyNang,
                Ngay = x.BuoiHoc.Ngay,
                LoaiLuot = x.Loai,
                TrangThaiBuoi = x.BuoiHoc.TrangThai,
                CoMat = x.CoMat,
                DaHuyLuot = x.DeletedAt != null,
                BaiHoc = x.BaiHocMucTieu != null
                    ? x.BaiHocMucTieu.TenBai
                    : (x.BuoiHoc.BaiHoc != null ? x.BuoiHoc.BaiHoc.TenBai : "")
            }).ToListAsync();

        vm.DanhGia = await _db.KetQuaDanhGias.AsNoTracking()
            .Where(x => x.HocVienId == id)
            .OrderByDescending(x => x.NgayDanhGia).ThenByDescending(x => x.Id)
            .Select(x => new Uc1DanhGiaVm
            {
                Ngay = x.NgayDanhGia,
                Loai = x.Loai,
                ChuongTrinh = x.TrinhDo.ChuongTrinh.TenChuongTrinh,
                TrinhDo = x.TrinhDo.TenTrinhDo,
                Diem = x.Diem,
                DiemToiDa = x.DiemToiDa,
                NhanXet = x.NhanXet
            }).ToListAsync();

        vm.HopDong = await _db.HopDongs.AsNoTracking()
            .Where(x => x.HocVienId == id)
            .OrderByDescending(x => x.NgayBatDau).ThenByDescending(x => x.Id)
            .Select(x => new Uc1HopDongLichSuVm
            {
                MaHopDong = x.MaHopDong,
                ChuongTrinh = x.ChuongTrinh.TenChuongTrinh,
                HinhThuc = x.HinhThucLoaiLop.HinhThuc,
                LoaiLop = x.HinhThucLoaiLop.Loai,
                NgayBatDau = x.NgayBatDau,
                NgayKetThuc = x.NgayKetThuc
            }).ToListAsync();

        return View(vm);
    }
}
