
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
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
// UC8 - QUAN LY LICH RANH GIANG VIEN
// FR49 - BR26
//
// GET  /GiangVien/LichRanh/1
// POST /GiangVien/LichRanh/1
// ==========================================

[Authorize(Roles = "staff")]
public class LichRanhGiangVienController : Controller
{
    private readonly AmericanStudyDbContext _db;
    private readonly UserManager<NguoiDung> _userManager;
    private readonly ILogger<LichRanhGiangVienController> _logger;
    private readonly TrainingTestClock _testClock;

    public LichRanhGiangVienController(
        AmericanStudyDbContext db,
        UserManager<NguoiDung> userManager,
        ILogger<LichRanhGiangVienController> logger, TrainingTestClock testClock)
    {
        _db = db;
        _userManager = userManager;
        _logger = logger;
        _testClock = testClock;
    }

    // Mot khung gio da kiem tra hop le.
    private sealed record KhungHopLe(
        int ViTri,
        byte Thu,
        TimeOnly GioBatDau,
        TimeOnly GioKetThuc);

    // ==========================================
    // 1. KIEM TRA QUYEN NHAN VIEN DAO TAO
    // ==========================================

    private async Task<NguoiDung?> LayNhanVienHopLeAsync()
    {
        var nguoiDung = await _userManager.GetUserAsync(User);

        if (nguoiDung == null ||
            nguoiDung.TrangThai != "active")
        {
            return null;
        }

        bool coQuyen = await _userManager.IsInRoleAsync(
            nguoiDung,
            "staff");

        return coQuyen ? nguoiDung : null;
    }

    // ==========================================
    // 2. HIEN THI LICH RANH - GET
    // ==========================================

    [HttpGet("/GiangVien/LichRanh/{id:long}")]
    public async Task<IActionResult> CapNhat(long id)
    {
        if (id <= 0)
        {
            return BadRequest();
        }

        var nguoiDung = await LayNhanVienHopLeAsync();

        if (nguoiDung == null)
        {
            return Forbid();
        }

        var giangVien = await _db.GiangViens
            .AsNoTracking()
            .Where(g => g.Id == id)
            .Select(g => new
            {
                g.Id,
                g.HoTen,
                g.Loai
            })
            .FirstOrDefaultAsync();

        if (giangVien == null)
        {
            return NotFound();
        }

        // Lay lich ranh that tu SQL Server.
        var danhSach = await _db.LichRanhGiangViens
            .AsNoTracking()
            .Where(l => l.GiangVienId == id)
            .OrderBy(l => l.Thu)
            .ThenBy(l => l.GioBatDau)
            .Select(l => new KhungGioRanhGiangVienViewModel
            {
                Thu = l.Thu,
                GioBatDau = l.GioBatDau,
                GioKetThuc = l.GioKetThuc
            })
            .ToListAsync();

        var model = new CapNhatLichRanhGiangVienViewModel
        {
            GiangVienId = giangVien.Id,
            HoTen = giangVien.HoTen,
            Loai = giangVien.Loai,
            DanhSachKhungGio = danhSach
        };

        return View(model);
    }

    // ==========================================
    // 3. CAP NHAT LICH RANH - POST
    // ==========================================

    [HttpPost("/GiangVien/LichRanh/{id:long}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CapNhat(
        long id,
        CapNhatLichRanhGiangVienViewModel model)
    {
        // 3.1. Kiem tra ID.
        if (id <= 0 || id != model.GiangVienId)
        {
            return BadRequest();
        }

        // 3.2. Kiem tra quyen.
        var nguoiThucHien = await LayNhanVienHopLeAsync();

        if (nguoiThucHien == null)
        {
            return Forbid();
        }

        // 3.3. Lay lai thong tin giang vien.
        // Khong tin HoTen, Loai tu trinh duyet.
        var giangVien = await _db.GiangViens
            .AsNoTracking()
            .Where(g => g.Id == id)
            .Select(g => new
            {
                g.Id,
                g.HoTen,
                g.Loai
            })
            .FirstOrDefaultAsync();

        if (giangVien == null)
        {
            return NotFound();
        }

        model.HoTen = giangVien.HoTen;
        model.Loai = giangVien.Loai;

        model.DanhSachKhungGio ??=
            new List<KhungGioRanhGiangVienViewModel>();

        // ======================================
        // 4. KIEM TRA TUNG KHUNG GIO
        // ======================================

        var khungHopLe = new List<KhungHopLe>();

        for (int i = 0; i < model.DanhSachKhungGio.Count; i++)
        {
            var khung = model.DanhSachKhungGio[i];

            if (khung == null)
            {
                ModelState.AddModelError(
                    $"DanhSachKhungGio[{i}]",
                    "Dòng lịch rảnh không hợp lệ.");

                continue;
            }

            bool hopLe = true;

            // Thu: 2 den 8.
            if (!khung.Thu.HasValue ||
                khung.Thu.Value < 2 ||
                khung.Thu.Value > 8)
            {
                ModelState.AddModelError(
                    $"DanhSachKhungGio[{i}].Thu",
                    "Vui lòng chọn thứ hợp lệ từ 2 đến 8.");

                hopLe = false;
            }

            if (!khung.GioBatDau.HasValue)
            {
                ModelState.AddModelError(
                    $"DanhSachKhungGio[{i}].GioBatDau",
                    "Vui lòng nhập giờ bắt đầu.");

                hopLe = false;
            }

            if (!khung.GioKetThuc.HasValue)
            {
                ModelState.AddModelError(
                    $"DanhSachKhungGio[{i}].GioKetThuc",
                    "Vui lòng nhập giờ kết thúc.");

                hopLe = false;
            }

            if (!hopLe)
            {
                continue;
            }

            // Gio ket thuc phai sau gio bat dau.
            if (khung.GioKetThuc!.Value <=
                khung.GioBatDau!.Value)
            {
                ModelState.AddModelError(
                    $"DanhSachKhungGio[{i}].GioKetThuc",
                    "Giờ kết thúc phải sau giờ bắt đầu.");

                continue;
            }

            khungHopLe.Add(new KhungHopLe(
                i,
                khung.Thu!.Value,
                khung.GioBatDau.Value,
                khung.GioKetThuc.Value));
        }

        // ======================================
        // 5. KIEM TRA CAC KHUNG CHONG LAN
        // ======================================

        foreach (var nhom in khungHopLe.GroupBy(k => k.Thu))
        {
            var cacKhung = nhom
                .OrderBy(k => k.GioBatDau)
                .ThenBy(k => k.GioKetThuc)
                .ToList();

            if (cacKhung.Count < 2)
            {
                continue;
            }

            TimeOnly ketThucLonNhat =
                cacKhung[0].GioKetThuc;

            for (int i = 1; i < cacKhung.Count; i++)
            {
                var khung = cacKhung[i];

                // Hai khung cham nhau tai mot diem
                // thi van hop le:
                // 08:00-10:00 va 10:00-12:00.
                if (khung.GioBatDau < ketThucLonNhat)
                {
                    ModelState.AddModelError(
                        $"DanhSachKhungGio[{khung.ViTri}].GioBatDau",
                        "Khung giờ bị chồng lấn với khung khác cùng thứ.");
                }

                if (khung.GioKetThuc > ketThucLonNhat)
                {
                    ketThucLonNhat = khung.GioKetThuc;
                }
            }
        }

        // Du lieu sai: khong thay doi database.
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // ======================================
        // 6. LUU TRONG MOT TRANSACTION
        // ======================================

        try
        {
            await using var giaoDich =
                await _db.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            // Kiem tra ho so van ton tai
            // trong transaction.
            bool giangVienConTonTai =
                await _db.GiangViens
                    .AnyAsync(g => g.Id == id);

            if (!giangVienConTonTai)
            {
                return NotFound();
            }

            // Lay cac ban ghi cu co tracking.
            var lichCu = await _db.LichRanhGiangViens
                .Where(l => l.GiangVienId == id)
                .ToListAsync();

            // Ghi lai thong tin truoc thay doi.
            var truocThayDoi = lichCu
                .OrderBy(l => l.Thu)
                .ThenBy(l => l.GioBatDau)
                .Select(l => new
                {
                    l.Id,
                    l.Thu,
                    GioBatDau = l.GioBatDau.ToString("HH:mm"),
                    GioKetThuc = l.GioKetThuc.ToString("HH:mm")
                })
                .ToList();

            // Mot khung duoc nhan dien bang:
            // (Thu, GioBatDau).
            //
            // Neu chi thay doi gio ket thuc,
            // giu nguyen ID ban ghi.
            var lichCuTheoKhoa = lichCu.ToDictionary(
                l => (l.Thu, l.GioBatDau));

            var khoaMoi = khungHopLe
                .Select(k => (k.Thu, k.GioBatDau))
                .ToHashSet();

            int soThem = 0;
            int soSua = 0;
            int soXoa = 0;

            DateTime thoiDiemUtc = _testClock.BusinessNowUtc;

            // ==================================
            // 7. XOA CAC KHUNG KHONG CON TRONG FORM
            // ==================================

            foreach (var lich in lichCu)
            {
                if (!khoaMoi.Contains(
                    (lich.Thu, lich.GioBatDau)))
                {
                    _db.LichRanhGiangViens.Remove(lich);
                    soXoa++;
                }
            }

            // ==================================
            // 8. THEM HOAC SUA KHUNG GIO
            // ==================================

            foreach (var khung in khungHopLe)
            {
                var khoa = (khung.Thu, khung.GioBatDau);

                if (lichCuTheoKhoa.TryGetValue(
                    khoa,
                    out var lichHienTai))
                {
                    // Khung cung Thu va GioBatDau.
                    // Chi sua neu GioKetThuc khac.
                    if (lichHienTai.GioKetThuc !=
                        khung.GioKetThuc)
                    {
                        lichHienTai.GioKetThuc =
                            khung.GioKetThuc;

                        lichHienTai.UpdatedAt =
                            thoiDiemUtc;

                        soSua++;
                    }
                }
                else
                {
                    // Khung moi.
                    var lichMoi = new LichRanhGiangVien
                    {
                        GiangVienId = id,
                        Thu = khung.Thu,
                        GioBatDau = khung.GioBatDau,
                        GioKetThuc = khung.GioKetThuc,
                        CreatedAt = thoiDiemUtc,
                        UpdatedAt = thoiDiemUtc
                    };

                    _db.LichRanhGiangViens.Add(lichMoi);

                    soThem++;
                }
            }

            // ==================================
            // 9. KHONG CO THAY DOI THUC SU
            // ==================================

            if (soThem == 0 &&
                soSua == 0 &&
                soXoa == 0)
            {
                await giaoDich.CommitAsync();

                TempData["ThongBao"] =
                    "Lịch rảnh không có thay đổi.";

                return RedirectToAction(
                    nameof(CapNhat),
                    new { id });
            }

            // ==================================
            // 10. LUU LICH RANH
            // ==================================

            await _db.SaveChangesAsync();

            // ==================================
            // 11. GHI NHAT KY TRONG TRANSACTION
            // ==================================

            var sauThayDoi = khungHopLe
                .OrderBy(k => k.Thu)
                .ThenBy(k => k.GioBatDau)
                .Select(k => new
                {
                    k.Thu,
                    GioBatDau = k.GioBatDau.ToString("HH:mm"),
                    GioKetThuc = k.GioKetThuc.ToString("HH:mm")
                })
                .ToList();

            string chiTiet = JsonSerializer.Serialize(
                new
                {
                    giangVienId = id,
                    nguoiThucHienId = nguoiThucHien.Id,
                    soThem,
                    soSua,
                    soXoa,
                    truocThayDoi,
                    sauThayDoi
                });

            string hanhDong =
                "cap_nhat_lich_ranh_giang_vien";

            string doiTuong = "giang_vien";

            string maDoiTuong = id.ToString();

            await TimeTestDirectSqlAudit.GhiAsync(
                _db,
                _testClock,
                nguoiThucHien.Id,
                hanhDong,
                doiTuong,
                maDoiTuong,
                chiTiet);

            // Chi commit khi ca lich va nhat ky
            // deu luu thanh cong.
            await giaoDich.CommitAsync();

            TempData["ThongBao"] =
                $"Đã cập nhật lịch rảnh thành công. " +
                $"Thêm {soThem}, sửa {soSua}, xóa {soXoa} khung giờ.";

            return RedirectToAction(
                nameof(CapNhat),
                new { id });
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(
                ex,
                "Loi luu lich ranh giang vien {GiangVienId}",
                id);

            ModelState.AddModelError(
                string.Empty,
                "Không thể lưu lịch rảnh. " +
                "Vui lòng kiểm tra dữ liệu và thử lại.");
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Loi xu ly lich ranh giang vien {GiangVienId}",
                id);

            ModelState.AddModelError(
                string.Empty,
                "Có lỗi xảy ra khi cập nhật lịch rảnh. " +
                "Dữ liệu chưa được xác nhận lưu thành công.");
        }

        return View(model);
    }
}
