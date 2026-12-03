
using AmericanStudy.Web.Data;
using AmericanStudy.Web.Models.Entities;
using AmericanStudy.Web.Services;
using AmericanStudy.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AmericanStudy.Web.Controllers;

// ==========================================
// UC1 - CAP NHAT TRANG THAI HOC VIEN
// GET va POST /HocVien/TrangThai/{id}
// ==========================================

[Authorize(Roles = "staff")]
public class TrangThaiHocVienController : Controller
{
    private readonly AmericanStudyDbContext _db;

    private readonly UserManager<NguoiDung> _userManager;

    private readonly ChuyenTrangThaiHocVienService _service;

    public TrangThaiHocVienController(
        AmericanStudyDbContext db,
        UserManager<NguoiDung> userManager,
        ChuyenTrangThaiHocVienService service)
    {
        _db = db;
        _userManager = userManager;
        _service = service;
    }

    // ==========================================
    // 1. KIEM TRA NHAN VIEN DAO TAO
    // ==========================================

    private async Task<NguoiDung?> LayNhanVienHopLeAsync()
    {
        var nguoiDung =
            await _userManager.GetUserAsync(User);

        if (nguoiDung == null ||
            nguoiDung.TrangThai != "active")
        {
            return null;
        }

        bool laNhanVienDaoTao =
            await _userManager.IsInRoleAsync(
                nguoiDung,
                "staff");

        return laNhanVienDaoTao ? nguoiDung : null;
    }

    // ==========================================
    // 2. HIEN THI FORM - GET
    // GET /HocVien/TrangThai/1
    // ==========================================

    [HttpGet("/HocVien/TrangThai/{id:long}")]
    public async Task<IActionResult> CapNhat(long id)
    {
        if (id <= 0)
        {
            return BadRequest();
        }

        // Kiem tra quyen nguoi dang nhap
        var nguoiDung =
            await LayNhanVienHopLeAsync();

        if (nguoiDung == null)
        {
            return Forbid();
        }

        // Lay ho so that tu SQL Server
        // EF Core tu ap dung bo loc xoa mem
        var model = await _db.HocViens
            .AsNoTracking()
            .Where(h => h.Id == id)
            .Select(h => new CapNhatTrangThaiHocVienViewModel
            {
                HocVienId = h.Id,
                MaHocVien = h.MaHocVien,
                HoTen = h.HoTen,
                TrangThaiHienTai = h.TrangThai,

                TrangThaiMoi = null,
                GhiChu = null,
                DaXacNhanTacDong = false
            })
            .FirstOrDefaultAsync();

        if (model == null)
        {
            return NotFound();
        }

        return View(model);
    }

    // ==========================================
    // 3. XU LY CAP NHAT - POST
    // POST /HocVien/TrangThai/1
    // ==========================================

    [HttpPost("/HocVien/TrangThai/{id:long}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CapNhat(
        long id,
        CapNhatTrangThaiHocVienViewModel model)
    {
        // 3.1. Kiem tra ID duoc gui len
        if (id <= 0 || id != model.HocVienId)
        {
            return BadRequest();
        }

        // 3.2. Kiem tra quyen
        var nguoiThucHien =
            await LayNhanVienHopLeAsync();

        if (nguoiThucHien == null)
        {
            return Forbid();
        }

        // 3.3. Lay lai thong tin hoc vien tu DB.
        // Khong tin trang thai hien tai do
        // trinh duyet gui len.
        var hocVien = await _db.HocViens
            .AsNoTracking()
            .Where(h => h.Id == id)
            .Select(h => new
            {
                h.Id,
                h.MaHocVien,
                h.HoTen,
                h.TrangThai
            })
            .FirstOrDefaultAsync();

        if (hocVien == null)
        {
            return NotFound();
        }

        // Khoi phuc thong tin chi doc
        model.MaHocVien = hocVien.MaHocVien;
        model.HoTen = hocVien.HoTen;
        model.TrangThaiHienTai = hocVien.TrangThai;

        ModelState.Remove(nameof(model.MaHocVien));
        ModelState.Remove(nameof(model.HoTen));
        ModelState.Remove(nameof(model.TrangThaiHienTai));

        // 3.4. Chuan hoa trang thai duoc chon
        model.TrangThaiMoi =
            model.TrangThaiMoi?
                .Trim()
                .ToLowerInvariant();

        model.GhiChu =
            string.IsNullOrWhiteSpace(model.GhiChu)
                ? null
                : model.GhiChu.Trim();

        // 3.5. Kiem tra chuyen trang thai
        if (model.TrangThaiMoi ==
            model.TrangThaiHienTai)
        {
            ModelState.AddModelError(
                nameof(model.TrangThaiMoi),
                "Trạng thái mới phải khác trạng thái hiện tại.");
        }

        // 3.6. Yeu cau xac nhan tac dong
        if (!model.DaXacNhanTacDong)
        {
            ModelState.AddModelError(
                nameof(model.DaXacNhanTacDong),
                "Vui lòng xác nhận đã kiểm tra tác động của việc đổi trạng thái.");
        }

        // Neu du lieu khong hop le,
        // khong goi Service, khong thay doi CSDL.
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // ======================================
        // 4. GOI SERVICE XU LY NGHIEP VU
        // ======================================

        var ketQua = await _service.ThucHienAsync(
            hocVienId: id,
            trangThaiMoi: model.TrangThaiMoi,
            nguoiThucHienId: nguoiThucHien.Id,
            daXacNhan: model.DaXacNhanTacDong,
            ghiChu: model.GhiChu);

        // Service kiem tra lai cac dieu kien
        // va xu ly trong mot transaction.
        if (!ketQua.ThanhCong)
        {
            ModelState.AddModelError(
                string.Empty,
                ketQua.ThongBao);

            return View(model);
        }

        // ======================================
        // 5. THONG BAO KET QUA
        // ======================================

        TempData["ThongBao"] = ketQua.ThongBao;

        // Neu co lop can xem xet dong,
        // luu thong bao de hien thi cho NV dao tao.
        if (ketQua.DeXuatDongLop.Count > 0)
        {
            TempData["DeXuatDongLop"] =
                string.Join(
                    " | ",
                    ketQua.DeXuatDongLop);
        }

        // Quay ve chi tiet hoc vien
        return RedirectToAction(
            "ChiTiet",
            "HocVien",
            new { id });
    }
}
