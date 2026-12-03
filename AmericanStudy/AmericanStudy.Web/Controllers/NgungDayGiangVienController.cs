
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using AmericanStudy.Web.Data;
using AmericanStudy.Web.Models.Entities;
using AmericanStudy.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AmericanStudy.Web.Controllers;

// UC8 - QUAN LY NGUNG DAY GIANG VIEN
// FR49 - BR26
//
// Cho phep cap nhat muon ngay ngung day.
// Khong tu sua hoac xoa lich su giang day.
//
// GET  /GiangVien/NgungDay/{id}
// POST /GiangVien/NgungDay/{id}

[Authorize(Roles = "staff")]
public class NgungDayGiangVienController : Controller
{
    private readonly AmericanStudyDbContext _db;
    private readonly UserManager<NguoiDung> _userManager;
    private readonly ILogger<NgungDayGiangVienController> _logger;
    private readonly TrainingTestClock _testClock;

    public NgungDayGiangVienController(
        AmericanStudyDbContext db,
        UserManager<NguoiDung> userManager,
        ILogger<NgungDayGiangVienController> logger, TrainingTestClock testClock)
    {
        _db = db;
        _userManager = userManager;
        _logger = logger;
        _testClock = testClock;
    }

    // =====================================
    // 1. LAY NGAY VIET NAM
    // =====================================

    private DateOnly HomNayVietNam()
    {
        return DateOnly.FromDateTime(
            _testClock.BusinessNowVn);
    }

    // =====================================
    // 2. KIEM TRA QUYEN
    // =====================================

    private async Task<NguoiDung?> LayNhanVienHopLeAsync()
    {
        var nguoiDung =
            await _userManager.GetUserAsync(User);

        if (nguoiDung == null ||
            nguoiDung.TrangThai != "active")
        {
            return null;
        }

        bool coQuyen =
            await _userManager.IsInRoleAsync(
                nguoiDung,
                "staff");

        return coQuyen ? nguoiDung : null;
    }

    // =====================================
    // 3. NAP DU LIEU CHO FORM
    // =====================================

    private async Task NapThongTinFormAsync(
        GiangVien giangVien,
        DateOnly ngayDuKien,
        string? lyDo = null)
    {
        ViewData["GiangVienId"] =
            giangVien.Id;

        ViewData["HoTen"] =
            giangVien.HoTen;

        ViewData["Loai"] =
            giangVien.Loai;

        ViewData["NgayNgungDayHienTai"] =
            giangVien.NgayNgungDay;

        ViewData["NgayDuKien"] =
            ngayDuKien.ToString("yyyy-MM-dd");

        ViewData["LyDo"] =
            lyDo ?? "";

        // Tim phan cong co hieu luc
        // tu ngay du kien ngung day.
        var phanCong = await _db.PhanCongGiangDays
            .AsNoTracking()
            .Where(pc =>
                pc.GiangVienId == giangVien.Id &&
                (!pc.NgayKetThuc.HasValue ||
                 pc.NgayKetThuc.Value >= ngayDuKien))
            .OrderBy(pc => pc.NgayBatDau)
            .Select(pc => new
            {
                pc.LopHocId,
                pc.VaiTro,
                pc.NgayBatDau,
                pc.NgayKetThuc
            })
            .ToListAsync();

        var danhSachLop = phanCong
            .Select(pc =>
                $"Lớp ID {pc.LopHocId} - " +
                $"Vai trò {pc.VaiTro} - " +
                $"Từ {pc.NgayBatDau:dd/MM/yyyy} - " +
                $"Đến {(pc.NgayKetThuc.HasValue
                    ? pc.NgayKetThuc.Value.ToString("dd/MM/yyyy")
                    : "chưa kết thúc")}")
            .ToList();

        ViewData["DanhSachLop"] =
            danhSachLop;

        // Tim buoi day thay tu ngay nghi.
        // Khong tinh cac buoi da huy.
        var buoiDayThay = await _db.BuoiHocs
            .AsNoTracking()
            .Where(b =>
                (b.GvDayThayId == giangVien.Id ||
                 b.TaDayThayId == giangVien.Id) &&
                b.Ngay >= ngayDuKien &&
                b.TrangThai != "cancelled")
            .OrderBy(b => b.Ngay)
            .ThenBy(b => b.GioBatDau)
            .Select(b => new
            {
                b.Id,
                LopHocId = b.CaGoc.LopHocId,
                b.Ngay,
                b.GioBatDau
            })
            .ToListAsync();

        var danhSachBuoi = buoiDayThay
            .Select(b =>
                $"Buổi ID {b.Id} - " +
                $"Lớp ID {b.LopHocId} - " +
                $"{b.Ngay:dd/MM/yyyy}, " +
                $"{b.GioBatDau:HH:mm}")
            .ToList();

        ViewData["DanhSachBuoiDayThay"] =
            danhSachBuoi;

        ViewData["CoDuLieuAnhHuong"] =
            danhSachLop.Count > 0 ||
            danhSachBuoi.Count > 0;
    }

    // =====================================
    // 4. GET - HIEN THI FORM
    // =====================================

    [HttpGet("/GiangVien/NgungDay/{id:long}")]
    public async Task<IActionResult> NgungDay(
        long id,
        DateOnly? ngay)
    {
        if (id <= 0)
        {
            return BadRequest();
        }

        var nguoiDung =
            await LayNhanVienHopLeAsync();

        if (nguoiDung == null)
        {
            return Forbid();
        }

        var giangVien = await _db.GiangViens
            .AsNoTracking()
            .FirstOrDefaultAsync(g => g.Id == id);

        if (giangVien == null)
        {
            return NotFound();
        }

        // THAY DOI QUAN TRONG:
        //
        // Khong tu dua ngay qua khu
        // ve ngay hien tai nua.
        //
        // Cho phep nhan vien xem anh huong
        // tu ngay ngung day thuc te.

        DateOnly ngayDuKien =
            ngay ?? HomNayVietNam();

        await NapThongTinFormAsync(
            giangVien,
            ngayDuKien);

        return View();
    }

    // =====================================
    // 5. POST - GHI NHAN NGUNG DAY
    // =====================================

    [HttpPost("/GiangVien/NgungDay/{id:long}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> NgungDay(
        long id,
        DateOnly? ngayNgungDay,
        string? lyDo,
        bool daXacNhan)
    {
        if (id <= 0)
        {
            return BadRequest();
        }

        var nguoiThucHien =
            await LayNhanVienHopLeAsync();

        if (nguoiThucHien == null)
        {
            return Forbid();
        }

        var giangVienHienThi =
            await _db.GiangViens
                .AsNoTracking()
                .FirstOrDefaultAsync(g => g.Id == id);

        if (giangVienHienThi == null)
        {
            return NotFound();
        }

        lyDo = (lyDo ?? "").Trim();

        // =================================
        // 6. KIEM TRA DU LIEU DAU VAO
        // =================================

        if (!ngayNgungDay.HasValue)
        {
            ModelState.AddModelError(
                "ngayNgungDay",
                "Vui lòng chọn ngày ngừng dạy.");
        }

        // KHONG CON CAM NGAY QUA KHU.
        //
        // Vi du:
        // Thuc te nghi ngay 14/11.
        // Nhan vien ghi nhan ngay 15/11.
        //
        // Ngay hieu luc van la 14/11.

        if (lyDo.Length < 5 ||
            lyDo.Length > 500)
        {
            ModelState.AddModelError(
                "lyDo",
                "Lý do phải có từ 5 đến 500 ký tự.");
        }

        if (!daXacNhan)
        {
            ModelState.AddModelError(
                "daXacNhan",
                "Vui lòng xác nhận đã kiểm tra ảnh hưởng.");
        }

        if (giangVienHienThi.NgayNgungDay.HasValue)
        {
            ModelState.AddModelError(
                string.Empty,
                "Giảng viên đã được ghi nhận ngừng dạy.");
        }

        DateOnly ngayHienThi =
            ngayNgungDay ?? HomNayVietNam();

        if (!ModelState.IsValid)
        {
            await NapThongTinFormAsync(
                giangVienHienThi,
                ngayHienThi,
                lyDo);

            return View();
        }

        DateOnly ngayNghi =
            ngayNgungDay!.Value;

        // =================================
        // 7. TRANSACTION
        // =================================

        try
        {
            await using var giaoDich =
                await _db.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            // Lay lai ban ghi trong transaction.
            var giangVien =
                await _db.GiangViens
                    .FirstOrDefaultAsync(g => g.Id == id);

            if (giangVien == null)
            {
                return NotFound();
            }

            // Ngan hai lan ghi nhan.
            if (giangVien.NgayNgungDay.HasValue)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Hồ sơ đã có ngày ngừng dạy.");

                await NapThongTinFormAsync(
                    giangVien,
                    ngayNghi,
                    lyDo);

                return View();
            }

            // =================================
            // 8. KIEM TRA PHAN CONG LOP
            // =================================

            // Kiem tra theo NGAY NGHI THUC TE,
            // ke ca khi ngay do trong qua khu.
            bool conPhanCong =
                await _db.PhanCongGiangDays
                    .AnyAsync(pc =>
                        pc.GiangVienId == id &&
                        (!pc.NgayKetThuc.HasValue ||
                         pc.NgayKetThuc.Value >= ngayNghi));

            // =================================
            // 9. KIEM TRA BUOI DAY THAY
            // =================================

            bool conBuoiDayThay =
                await _db.BuoiHocs
                    .AnyAsync(b =>
                        (b.GvDayThayId == id ||
                         b.TaDayThayId == id) &&
                        b.Ngay >= ngayNghi &&
                        b.TrangThai != "cancelled");

            // Neu con du lieu anh huong,
            // tam chan de cho xu ly theo P6.
            if (conPhanCong || conBuoiDayThay)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Giảng viên còn phân công lớp hoặc " +
                    "buổi dạy thay từ ngày ngừng dạy thực tế. " +
                    "Cần xử lý thay người dạy theo P6 " +
                    "trước khi ghi nhận ngừng dạy.");

                await NapThongTinFormAsync(
                    giangVien,
                    ngayNghi,
                    lyDo);

                return View();
            }

            // =================================
            // 10. CAP NHAT HO SO
            // =================================

            DateTime thoiDiemUtc =
                _testClock.BusinessNowUtc;

            DateOnly ngayGhiNhan =
                HomNayVietNam();

            bool ghiNhanMuon =
                ngayNghi < ngayGhiNhan;

            giangVien.NgayNgungDay =
                ngayNghi;

            giangVien.UpdatedAt =
                thoiDiemUtc;

            // Khong xoa:
            // - Ho so
            // - Lich ranh
            // - Phan cong lich su
            // - Buoi hoc
            // - Du lieu diem danh

            await _db.SaveChangesAsync();

            // =================================
            // 11. GHI NHAT KY
            // =================================

            string chiTiet =
                JsonSerializer.Serialize(
                    new
                    {
                        giangVienId = giangVien.Id,
                        loai = giangVien.Loai,

                        ngayNgungDay =
                            ngayNghi.ToString("yyyy-MM-dd"),

                        ngayGhiNhanVietNam =
                            ngayGhiNhan.ToString("yyyy-MM-dd"),

                        ghiNhanMuon,

                        lyDo,

                        nguoiThucHienId =
                            nguoiThucHien.Id,

                        soPhanCongConLai = 0,
                        soBuoiDayThayConLai = 0
                    });

            string hanhDong =
                "ngung_day_giang_vien";

            string doiTuong =
                "giang_vien";

            string maDoiTuong =
                giangVien.Id.ToString();

            await TimeTestDirectSqlAudit.GhiAsync(
                _db,
                _testClock,
                nguoiThucHien.Id,
                hanhDong,
                doiTuong,
                maDoiTuong,
                chiTiet);

            // Chi commit khi ho so
            // va nhat ky deu thanh cong.
            await giaoDich.CommitAsync();

            TempData["ThongBao"] =
                ghiNhanMuon
                    ? "Đã ghi nhận bổ sung ngày ngừng dạy thực tế của " +
                      giangVien.HoTen + " thành công."
                    : "Đã ghi nhận ngày ngừng dạy của " +
                      giangVien.HoTen + " thành công.";

            return RedirectToAction(
                "Index",
                "GiangVien");
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Loi ngung day giang vien {GiangVienId}",
                id);

            ModelState.AddModelError(
                string.Empty,
                "Không thể ghi nhận ngừng dạy. " +
                "Vui lòng kiểm tra lỗi hệ thống.");
        }

        await NapThongTinFormAsync(
            giangVienHienThi,
            ngayNghi,
            lyDo);

        return View();
    }
}
