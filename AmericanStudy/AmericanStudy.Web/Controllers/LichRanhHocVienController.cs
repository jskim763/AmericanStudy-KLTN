
using System;
using System.Collections.Generic;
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

// UC1 - Cap nhat lich ranh trong ho so hoc vien
// FR04, BR18 - Nghiep vu v2.2
[Authorize(Roles = "staff")]
public class LichRanhHocVienController : Controller
{
    private readonly AmericanStudyDbContext _db;
    private readonly UserManager<NguoiDung> _userManager;
    private readonly ILogger<LichRanhHocVienController> _logger;
    private readonly TrainingTestClock _testClock;

    public LichRanhHocVienController(
        AmericanStudyDbContext db,
        UserManager<NguoiDung> userManager,
        ILogger<LichRanhHocVienController> logger, TrainingTestClock testClock)
    {
        _db = db;
        _userManager = userManager;
        _logger = logger;
        _testClock = testClock;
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
                nguoiDung, "staff");

        return laNhanVienDaoTao ? nguoiDung : null;
    }

    // ==========================================
    // 2. XEM VA CAP NHAT LICH RANH - GET
    // GET /HocVien/LichRanh/1
    // ==========================================

    [HttpGet("/HocVien/LichRanh/{id:long}")]
    public async Task<IActionResult> CapNhat(long id)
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

        // Lay hoc vien, tu dong ap dung xoa mem.
        var hocVien = await _db.HocViens
            .AsNoTracking()
            .Where(h => h.Id == id)
            .Select(h => new
            {
                h.Id,
                h.MaHocVien,
                h.HoTen
            })
            .FirstOrDefaultAsync();

        if (hocVien == null)
        {
            return NotFound();
        }

        // Lay cac khung gio da luu.
        var danhSach = await _db.LichRanhHocViens
            .AsNoTracking()
            .Where(l => l.HocVienId == id)
            .OrderBy(l => l.Thu)
            .ThenBy(l => l.GioBatDau)
            .Select(l => new KhungLichRanhHocVienViewModel
            {
                Thu = l.Thu,
                GioBatDau = l.GioBatDau,
                GioKetThuc = l.GioKetThuc
            })
            .ToListAsync();

        var model = new CapNhatLichRanhHocVienViewModel
        {
            HocVienId = hocVien.Id,
            MaHocVien = hocVien.MaHocVien,
            HoTen = hocVien.HoTen,
            DanhSachKhungGio = danhSach,
            DaXacNhan = false
        };

        return View(model);
    }

    // ==========================================
    // 3. CAP NHAT LICH RANH - POST
    // POST /HocVien/LichRanh/1
    // ==========================================

    [HttpPost("/HocVien/LichRanh/{id:long}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CapNhat(
        long id,
        CapNhatLichRanhHocVienViewModel model)
    {
        // 3.1. Kiem tra ID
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

        // 3.3. Lay ho so that tu database
        var hocVien = await _db.HocViens
            .FirstOrDefaultAsync(h => h.Id == id);

        if (hocVien == null)
        {
            return NotFound();
        }

        // Thong tin chi doc phai lay tu database.
        model.MaHocVien = hocVien.MaHocVien;
        model.HoTen = hocVien.HoTen;

        ModelState.Remove(nameof(model.MaHocVien));
        ModelState.Remove(nameof(model.HoTen));

        model.DanhSachKhungGio ??=
            new List<KhungLichRanhHocVienViewModel>();

        // ======================================
        // 4. KIEM TRA XAC NHAN
        // ======================================

        if (!model.DaXacNhan)
        {
            ModelState.AddModelError(
                nameof(model.DaXacNhan),
                "Vui lòng xác nhận đã kiểm tra lịch rảnh với học viên.");
        }

        // ======================================
        // 5. KIEM TRA TUNG KHUNG GIO
        // ======================================

        for (int i = 0;
             i < model.DanhSachKhungGio.Count;
             i++)
        {
            var khung = model.DanhSachKhungGio[i];

            // Cac gia tri thieu duoc kiem tra
            // boi Required va Range trong ViewModel.
            if (!khung.Thu.HasValue ||
                !khung.GioBatDau.HasValue ||
                !khung.GioKetThuc.HasValue)
            {
                continue;
            }

            if (khung.Thu.Value < 2 ||
                khung.Thu.Value > 8)
            {
                ModelState.AddModelError(
                    $"DanhSachKhungGio[{i}].Thu",
                    "Thứ phải từ 2 đến 8.");
            }

            if (khung.GioKetThuc.Value <=
                khung.GioBatDau.Value)
            {
                ModelState.AddModelError(
                    $"DanhSachKhungGio[{i}].GioKetThuc",
                    "Giờ kết thúc phải sau giờ bắt đầu.");
            }
        }

        // ======================================
        // 6. KIEM TRA CHONG LAN TRONG CUNG THU
        // ======================================

        var cacKhungHopLe = model.DanhSachKhungGio
            .Select((khung, i) => new
            {
                Khung = khung,
                ViTri = i
            })
            .Where(x =>
                x.Khung.Thu.HasValue &&
                x.Khung.Thu.Value >= 2 &&
                x.Khung.Thu.Value <= 8 &&
                x.Khung.GioBatDau.HasValue &&
                x.Khung.GioKetThuc.HasValue &&
                x.Khung.GioKetThuc.Value >
                    x.Khung.GioBatDau.Value)
            .ToList();

        foreach (var nhom in cacKhungHopLe
            .GroupBy(x => x.Khung.Thu!.Value))
        {
            TimeOnly? mocKetThuc = null;

            foreach (var dong in nhom
                .OrderBy(x => x.Khung.GioBatDau!.Value)
                .ThenBy(x => x.Khung.GioKetThuc!.Value))
            {
                TimeOnly batDau =
                    dong.Khung.GioBatDau!.Value;

                TimeOnly ketThuc =
                    dong.Khung.GioKetThuc!.Value;

                if (mocKetThuc.HasValue &&
                    batDau < mocKetThuc.Value)
                {
                    ModelState.AddModelError(
                        $"DanhSachKhungGio[{dong.ViTri}].GioBatDau",
                        "Khung giờ bị chồng lấn với khung khác cùng thứ.");
                }

                if (!mocKetThuc.HasValue ||
                    ketThuc > mocKetThuc.Value)
                {
                    mocKetThuc = ketThuc;
                }
            }
        }

        // ======================================
        // 7. NEU KHONG HOP LE, HIEN LAI FORM
        // ======================================

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Chuan hoa de so sanh va luu.
        var lichMoi = model.DanhSachKhungGio
            .Select(k => (
                Thu: k.Thu!.Value,
                BatDau: k.GioBatDau!.Value,
                KetThuc: k.GioKetThuc!.Value
            ))
            .OrderBy(k => k.Thu)
            .ThenBy(k => k.BatDau)
            .ThenBy(k => k.KetThuc)
            .ToList();

        // ======================================
        // 8. GIAO DICH CAP NHAT VA NHAT KY
        // ======================================

        try
        {
            await using var giaoDich =
                await _db.Database.BeginTransactionAsync();

            var lichCu = await _db.LichRanhHocViens
                .Where(l => l.HocVienId == id)
                .OrderBy(l => l.Thu)
                .ThenBy(l => l.GioBatDau)
                .ToListAsync();

            var tapLichCu = lichCu
                .Select(l => (
                    l.Thu,
                    BatDau: l.GioBatDau,
                    KetThuc: l.GioKetThuc
                ))
                .ToHashSet();

            var tapLichMoi = lichMoi.ToHashSet();

            bool coThayDoi =
                !tapLichCu.SetEquals(tapLichMoi);

            if (coThayDoi)
            {
                // Xoa cac khung khong con trong
                // danh sach moi.
                var canXoa = lichCu
                    .Where(l => !tapLichMoi.Contains((
                        l.Thu,
                        l.GioBatDau,
                        l.GioKetThuc
                    )))
                    .ToList();

                _db.LichRanhHocViens.RemoveRange(canXoa);

                // Luu xoa truoc de tranh xung dot
                // unique index (HV, Thu, GioBatDau).
                await _db.SaveChangesAsync();

                // Them cac khung moi.
                DateTime hienTai = _testClock.BusinessNowUtc;

                var canThem = lichMoi
                    .Where(l => !tapLichCu.Contains(l))
                    .Select(l => new LichRanhHocVien
                    {
                        HocVienId = id,
                        Thu = l.Thu,
                        GioBatDau = l.BatDau,
                        GioKetThuc = l.KetThuc,
                        CreatedAt = hienTai,
                        UpdatedAt = hienTai
                    })
                    .ToList();

                _db.LichRanhHocViens.AddRange(canThem);

                // Lich ranh thuoc ho so hoc vien.
                hocVien.UpdatedAt = hienTai;

                await _db.SaveChangesAsync();
            }

            // ==================================
            // 9. GHI NHAT KY
            // ==================================

            // Neu lich khong doi, viec xac nhan
            // van la mot thao tac nghiep vu.
            string hanhDong = coThayDoi
                ? "cap_nhat_lich_ranh_hoc_vien"
                : "xac_nhan_lich_ranh_hoc_vien";

            string chiTiet = JsonSerializer.Serialize(
                new
                {
                    hocVienId = id,
                    nguoiThucHienId = nguoiThucHien.Id,
                    daXacNhan = true,
                    coThayDoi,

                    lichTruoc = lichCu.Select(l => new
                    {
                        thu = l.Thu,
                        batDau = l.GioBatDau.ToString("HH:mm"),
                        ketThuc = l.GioKetThuc.ToString("HH:mm")
                    }).ToArray(),

                    lichSau = lichMoi.Select(l => new
                    {
                        thu = l.Thu,
                        batDau = l.BatDau.ToString("HH:mm"),
                        ketThuc = l.KetThuc.ToString("HH:mm")
                    }).ToArray()
                });

            string doiTuong = "hoc_vien";
            string maDoiTuong = id.ToString();

            await TimeTestDirectSqlAudit.GhiAsync(
                _db,
                _testClock,
                nguoiThucHien.Id,
                hanhDong,
                doiTuong,
                maDoiTuong,
                chiTiet);

            await giaoDich.CommitAsync();

            TempData["ThongBao"] = coThayDoi
                ? "Đã cập nhật và xác nhận lịch rảnh học viên thành công."
                : "Đã xác nhận lịch rảnh. Không có khung giờ nào thay đổi.";

            return RedirectToAction(
                "ChiTiet",
                "HocVien",
                new { id });
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(
                ex,
                "Loi luu lich ranh hoc vien {HocVienId}",
                id);

            ModelState.AddModelError(
                string.Empty,
                "Không thể lưu lịch rảnh. Vui lòng kiểm tra dữ liệu.");
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Loi cap nhat lich ranh hoc vien {HocVienId}",
                id);

            ModelState.AddModelError(
                string.Empty,
                "Có lỗi xảy ra. Lịch rảnh chưa được lưu.");
        }

        return View(model);
    }
}
