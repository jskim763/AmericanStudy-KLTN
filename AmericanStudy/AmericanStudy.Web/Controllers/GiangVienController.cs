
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
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace AmericanStudy.Web.Controllers;

// ==========================================
// UC8 - QUAN LY GIANG VIEN
// FR49 - BR26
// ==========================================

[Authorize(Roles = "staff")]
public class GiangVienController : Controller
{
    private readonly AmericanStudyDbContext _db;
    private readonly UserManager<NguoiDung> _userManager;
    private readonly ILogger<GiangVienController> _logger;
    private readonly TrainingTestClock _testClock;

    public GiangVienController(
        AmericanStudyDbContext db,
        UserManager<NguoiDung> userManager,
        ILogger<GiangVienController> logger, TrainingTestClock testClock)
    {
        _db = db;
        _userManager = userManager;
        _logger = logger;
        _testClock = testClock;
    }

    // ======================================
    // 1. KIEM TRA NHAN VIEN DAO TAO
    // ======================================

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

    // Lay danh muc ky nang tu CSDL (khong hard-code IELTS/SAT/Debate).
    private async Task NapDanhSachKyNangAsync()
    {
        var kyNangs = await _db.KyNangs
            .AsNoTracking()
            .OrderBy(k => k.ChuongTrinhId)
            .ThenBy(k => k.ThuTu)
            .Select(k => new
            {
                k.Id,
                k.TenKyNang,
                TenChuongTrinh = k.ChuongTrinh.TenChuongTrinh
            })
            .ToListAsync();

        ViewData["DanhSachKyNang"] = kyNangs
            .Select(k => new SelectListItem
            {
                Value = k.Id.ToString(),
                Text = k.TenChuongTrinh + " - " + k.TenKyNang
            })
            .ToList();
    }

    // Lich su teacher duoc giu ca khi da het han/da huy mem lop.
    // Neu doi chuyen mon sau khi co lich su se lam sai D14.
    private async Task<bool> DaCoLichSuGvAsync(long giangVienId)
    {
        bool coPhanCong = await _db.PhanCongGiangDays
            .IgnoreQueryFilters()
            .AsNoTracking()
            .AnyAsync(p => p.GiangVienId == giangVienId &&
                           p.VaiTro == LoaiGiangVien.Teacher);

        if (coPhanCong) return true;

        return await _db.BuoiHocs
            .IgnoreQueryFilters()
            .AsNoTracking()
            .AnyAsync(b => b.GvDayThayId == giangVienId);
    }

    // Kiem tra trung thong tin lien he tren ho so chua xoa mem.
    // Cap nhat: chi kiem tra truong thuc su thay doi, bo qua chinh ho so.
    // Email duoc so sanh khong phan biet chu hoa/chu thuong.
    private async Task KiemTraTrungLienHeAsync(
        string? emailCanKiemTra,
        string? soDienThoaiCanKiemTra,
        long? giangVienIdBoQua = null)
    {
        IQueryable<GiangVien> hoSo = _db.GiangViens.AsNoTracking();

        if (giangVienIdBoQua.HasValue)
        {
            long idBoQua = giangVienIdBoQua.Value;
            hoSo = hoSo.Where(g => g.Id != idBoQua);
        }

        if (!string.IsNullOrWhiteSpace(emailCanKiemTra))
        {
            string emailChuan = emailCanKiemTra.ToUpperInvariant();

            bool emailDaTonTai = await hoSo
                .AnyAsync(g => g.Email.ToUpper() == emailChuan);

            if (emailDaTonTai)
            {
                ModelState.AddModelError(
                    nameof(TaoGiangVienViewModel.Email),
                    "Email đã được sử dụng bởi hồ sơ giảng viên khác.");
            }
        }

        if (!string.IsNullOrWhiteSpace(soDienThoaiCanKiemTra))
        {
            bool soDienThoaiDaTonTai = await hoSo
                .AnyAsync(g => g.SoDienThoai == soDienThoaiCanKiemTra);

            if (soDienThoaiDaTonTai)
            {
                ModelState.AddModelError(
                    nameof(TaoGiangVienViewModel.SoDienThoai),
                    "Số điện thoại đã được sử dụng bởi hồ sơ giảng viên khác.");
            }
        }
    }

    private async Task<string?> LayTenKyNangAsync(long? kyNangId)
    {
        if (!kyNangId.HasValue) return null;

        return await _db.KyNangs
            .AsNoTracking()
            .Where(k => k.Id == kyNangId.Value)
            .Select(k => k.TenKyNang)
            .FirstOrDefaultAsync();
    }

    private async Task KiemTraKyNangAsync(
        string loai, long? kyNangId)
    {
        if (loai == LoaiGiangVien.Teacher)
        {
            if (!kyNangId.HasValue || kyNangId.Value <= 0)
            {
                ModelState.AddModelError(
                    "KyNangId",
                    "Giáo viên phải chọn đúng một chuyên môn.");
            }
            else if (!await _db.KyNangs.AsNoTracking()
                .AnyAsync(k => k.Id == kyNangId.Value))
            {
                ModelState.AddModelError(
                    "KyNangId",
                    "Chuyên môn được chọn không còn tồn tại.");
            }
        }
        else if (loai == LoaiGiangVien.Assistant && kyNangId.HasValue)
        {
            ModelState.AddModelError(
                "KyNangId",
                "Trợ giảng không có chuyên môn cố định.");
        }
    }

    // ======================================
    // 2. DANH SACH GIANG VIEN
    // GET /GiangVien
    // ======================================

    [HttpGet]
    public async Task<IActionResult> Index(
        string? tuKhoa,
        string? loai,
        bool chiDangDay = false)
    {
        var nguoiDung =
            await LayNhanVienHopLeAsync();

        if (nguoiDung == null)
        {
            return Forbid();
        }

        tuKhoa = (tuKhoa ?? "").Trim();

        loai = (loai ?? "")
            .Trim()
            .ToLowerInvariant();

        if (loai != "" &&
            loai != "teacher" &&
            loai != "assistant")
        {
            return BadRequest(
                "Loại giảng viên không hợp lệ.");
        }

        IQueryable<GiangVien> truyVan =
            _db.GiangViens.AsNoTracking()
            .Include(g => g.KyNang)
            .ThenInclude(k => k!.ChuongTrinh);
 
        if (!string.IsNullOrWhiteSpace(tuKhoa))
        {
            string tuKhoaTim = tuKhoa;

            truyVan = truyVan.Where(g =>
                g.HoTen.Contains(tuKhoaTim) ||
                g.SoDienThoai.Contains(tuKhoaTim) ||
                g.Email.Contains(tuKhoaTim));
        }

        if (!string.IsNullOrWhiteSpace(loai))
        {
            string loaiLoc = loai;

            truyVan = truyVan.Where(
                g => g.Loai == loaiLoc);
        }

        if (chiDangDay)
        {
            DateOnly homNay =
                DateOnly.FromDateTime(
                    _testClock.BusinessNowVn);

            truyVan = truyVan.Where(g =>
                !g.NgayNgungDay.HasValue ||
                g.NgayNgungDay.Value > homNay);
        }

        var danhSach = await truyVan
            .OrderBy(g => g.HoTen)
            .ThenBy(g => g.Id)
            .ToListAsync();

        ViewData["TuKhoa"] = tuKhoa;
        ViewData["Loai"] = loai;
        ViewData["ChiDangDay"] = chiDangDay;

        return View(danhSach);
    }

    // ======================================
    // 3. HIEN THI FORM TAO HO SO
    // GET /GiangVien/TaoMoi
    // ======================================

    [HttpGet]
    public async Task<IActionResult> TaoMoi()
    {
        var nguoiDung =
            await LayNhanVienHopLeAsync();

        if (nguoiDung == null)
        {
            return Forbid();
        }

        await NapDanhSachKyNangAsync();
        return View(new TaoGiangVienViewModel());
    }

    // ======================================
    // 4. TAO HO SO GIANG VIEN - POST
    // POST /GiangVien/TaoMoi
    // ======================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TaoMoi(
        TaoGiangVienViewModel model)
    {
        var nguoiThucHien =
            await LayNhanVienHopLeAsync();

        if (nguoiThucHien == null)
        {
            return Forbid();
        }

        model.HoTen =
            (model.HoTen ?? "").Trim();

        model.SoDienThoai =
            (model.SoDienThoai ?? "").Trim();

        model.Email =
            (model.Email ?? "").Trim();

        model.Loai =
            (model.Loai ?? "")
                .Trim()
                .ToLowerInvariant();

        model.LinkOnline =
            string.IsNullOrWhiteSpace(model.LinkOnline)
                ? null
                : model.LinkOnline.Trim();

        ModelState.Clear();
        TryValidateModel(model);

        if (model.LinkOnline != null)
        {
            if (!LinkOnlineHopLe(model.LinkOnline))
            {
                ModelState.AddModelError(
                    nameof(model.LinkOnline),
                    "Link Online phải là URL http hoặc https hợp lệ.");
            }
        }

        if (model.Loai != "teacher" &&
            model.Loai != "assistant")
        {
            ModelState.AddModelError(
                nameof(model.Loai),
                "Chỉ được chọn Giáo viên hoặc Trợ giảng.");
        }

        await KiemTraKyNangAsync(model.Loai, model.KyNangId);
        await KiemTraTrungLienHeAsync(model.Email, model.SoDienThoai);

        if (!ModelState.IsValid)
        {
            await NapDanhSachKyNangAsync();
            return View(model);
        }

        DateTime thoiDiemUtc = _testClock.BusinessNowUtc;

        var giangVien = new GiangVien
        {
            HoTen = model.HoTen,
            SoDienThoai = model.SoDienThoai,
            Email = model.Email,
            Loai = model.Loai,
            KyNangId = model.Loai == LoaiGiangVien.Teacher
                ? model.KyNangId : null,
            LinkOnline = model.LinkOnline,

            NgayNgungDay = null,
            TaiKhoanId = null,
            DeletedAt = null,

            CreatedAt = thoiDiemUtc,
            UpdatedAt = thoiDiemUtc
        };

        try
        {
            await using var giaoDich =
                await _db.Database.BeginTransactionAsync();

            _db.GiangViens.Add(giangVien);

            await _db.SaveChangesAsync();

            string chiTiet = JsonSerializer.Serialize(
                new
                {
                    giangVienId = giangVien.Id,
                    loai = giangVien.Loai,
                    kyNangId = giangVien.KyNangId,
                    coLinkOnline =
                        giangVien.LinkOnline != null,
                    taiKhoanId = giangVien.TaiKhoanId,
                    nguoiThucHienId = nguoiThucHien.Id
                });

            await GhiNhatKyAsync(
                nguoiThucHien.Id,
                "tao_ho_so_giang_vien",
                giangVien.Id,
                chiTiet);

            await giaoDich.CommitAsync();

            TempData["ThongBao"] =
                "Đã tạo hồ sơ giảng viên " +
                giangVien.HoTen +
                " thành công.";

            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(
                ex,
                "Loi luu ho so giang vien.");

            ModelState.AddModelError(
                string.Empty,
                "Không thể tạo hồ sơ. Vui lòng kiểm tra dữ liệu.");
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Loi tao ho so giang vien.");

            ModelState.AddModelError(
                string.Empty,
                "Có lỗi xảy ra. Hồ sơ chưa được tạo.");
        }

        await NapDanhSachKyNangAsync();
        return View(model);
    }

    // ======================================
    // 5. FORM CAP NHAT GIANG VIEN - GET
    // GET /GiangVien/CapNhat/1
    // ======================================

    [HttpGet]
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

        // Chi lay ho so chua bi xoa mem.
        var model = await _db.GiangViens
            .AsNoTracking()
            .Where(g => g.Id == id)
            .Select(g => new CapNhatGiangVienViewModel
            {
                GiangVienId = g.Id,

                HoTen = g.HoTen,
                SoDienThoai = g.SoDienThoai,
                Email = g.Email,
                LinkOnline = g.LinkOnline,
                KyNangId = g.KyNangId,

                LoaiHienTai = g.Loai,
                NgayNgungDay = g.NgayNgungDay,
                TaiKhoanId = g.TaiKhoanId
            })
            .FirstOrDefaultAsync();

        if (model == null)
        {
            return NotFound();
        }

        model.TenKyNangHienTai =
            await LayTenKyNangAsync(model.KyNangId);
        model.KhoaChuyenMon = model.LoaiHienTai == LoaiGiangVien.Teacher
            && await DaCoLichSuGvAsync(model.GiangVienId);

        await NapDanhSachKyNangAsync();
        return View(model);
    }

    // ======================================
    // 6. CAP NHAT GIANG VIEN - POST
    // POST /GiangVien/CapNhat/1
    // ======================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CapNhat(
        long id,
        CapNhatGiangVienViewModel model)
    {
        // 6.1. Kiem tra ma ho so.
        if (id <= 0 || id != model.GiangVienId)
        {
            return BadRequest();
        }

        // 6.2. Kiem tra quyen.
        var nguoiThucHien =
            await LayNhanVienHopLeAsync();

        if (nguoiThucHien == null)
        {
            return Forbid();
        }

        // 6.3. Lay ban ghi tu database.
        // Khong tin cac truong chi doc
        // duoc gui tu trinh duyet.
        var giangVien = await _db.GiangViens
            .FirstOrDefaultAsync(g => g.Id == id);

        if (giangVien == null)
        {
            return NotFound();
        }

        model.LoaiHienTai = giangVien.Loai;
        model.NgayNgungDay = giangVien.NgayNgungDay;
        model.TaiKhoanId = giangVien.TaiKhoanId;
        model.TenKyNangHienTai =
            await LayTenKyNangAsync(giangVien.KyNangId);
        model.KhoaChuyenMon = giangVien.Loai == LoaiGiangVien.Teacher
            && await DaCoLichSuGvAsync(giangVien.Id);

        // 6.4. Chuan hoa du lieu.
        model.HoTen =
            (model.HoTen ?? "").Trim();

        model.SoDienThoai =
            (model.SoDienThoai ?? "").Trim();

        model.Email =
            (model.Email ?? "").Trim();

        model.LinkOnline =
            string.IsNullOrWhiteSpace(model.LinkOnline)
                ? null
                : model.LinkOnline.Trim();

        // Kiem tra lai du lieu da duoc chuan hoa.
        ModelState.Clear();
        TryValidateModel(model);

        // 6.5. Kiem tra link Online.
        if (model.LinkOnline != null &&
            !LinkOnlineHopLe(model.LinkOnline))
        {
            ModelState.AddModelError(
                nameof(model.LinkOnline),
                "Link Online phải là URL http hoặc https hợp lệ.");
        }

        await KiemTraKyNangAsync(giangVien.Loai, model.KyNangId);

        // Ho so Test co the dang trung email do loi truoc ban sua.
        // Chi chan khi nguoi dung MUON DOI sang lien he da duoc su dung;
        // van cho phep sua truong khac va sua lai email trung cho dung.
        await KiemTraTrungLienHeAsync(
            giangVien.Email == model.Email ? null : model.Email,
            giangVien.SoDienThoai == model.SoDienThoai
                ? null : model.SoDienThoai,
            giangVien.Id);

        if (giangVien.Loai == LoaiGiangVien.Teacher &&
            giangVien.KyNangId != model.KyNangId &&
            model.KhoaChuyenMon)
        {
            ModelState.AddModelError(
                nameof(model.KyNangId),
                "Không được đổi chuyên môn: giáo viên đã có lịch sử dạy/phân công.");
            ModelState.AddModelError(
                string.Empty,
                "Chuyên môn đã bị khóa vì có lịch sử giảng dạy.");
            model.KyNangId = giangVien.KyNangId;
        }

        if (!ModelState.IsValid)
        {
            await NapDanhSachKyNangAsync();
            return View(model);
        }

        // ==================================
        // 7. XAC DINH CAC TRUONG THAY DOI
        // ==================================

        var truongThayDoi = new List<string>();

        if (giangVien.HoTen != model.HoTen)
        {
            truongThayDoi.Add("ho_ten");
        }

        if (giangVien.SoDienThoai != model.SoDienThoai)
        {
            truongThayDoi.Add("so_dien_thoai");
        }

        if (giangVien.Email != model.Email)
        {
            truongThayDoi.Add("email");
        }

        if (giangVien.LinkOnline != model.LinkOnline)
        {
            truongThayDoi.Add("link_online");
        }

        bool thayDoiChuyenMon = giangVien.Loai == LoaiGiangVien.Teacher
            && giangVien.KyNangId != model.KyNangId;

        if (thayDoiChuyenMon)
        {
            truongThayDoi.Add("ky_nang_id");
        }

        // Neu khong co thay doi,
        // khong ghi nhat ky va khong cap nhat thoi gian.
        if (truongThayDoi.Count == 0)
        {
            TempData["ThongBao"] =
                "Hồ sơ giảng viên không có thông tin thay đổi.";

            return RedirectToAction(nameof(Index));
        }

        // ==================================
        // 8. LUU HO SO VA NHAT KY
        // ==================================

        try
        {
            await using var giaoDich =
                await _db.Database.BeginTransactionAsync();

            // Kiem tra lai ngay truoc luc ghi (khong thay the
            // khoa tai nguyen khi UC3 cung luc phan cong GV).
            if (thayDoiChuyenMon && await DaCoLichSuGvAsync(giangVien.Id))
            {
                model.KhoaChuyenMon = true;
                ModelState.AddModelError(
                    nameof(model.KyNangId),
                    "Chuyên môn đã bị khóa vì giáo viên có lịch sử dạy.");
                ModelState.AddModelError(
                    string.Empty,
                    "Chuyên môn vừa bị khóa do có lịch sử dạy mới.");
                model.KyNangId = giangVien.KyNangId;
                await NapDanhSachKyNangAsync();
                return View(model);
            }

            // Cap nhat cac truong duoc phep.
            giangVien.HoTen = model.HoTen;
            giangVien.SoDienThoai = model.SoDienThoai;
            giangVien.Email = model.Email;
            giangVien.LinkOnline = model.LinkOnline;
            if (thayDoiChuyenMon)
                giangVien.KyNangId = model.KyNangId;

            // KHONG thay doi:
            // Loai, NgayNgungDay, TaiKhoanId,
            // DeletedAt, CreatedAt.
            giangVien.UpdatedAt = _testClock.BusinessNowUtc;

            await _db.SaveChangesAsync();

            // Nhat ky ghi ten cac truong thay doi,
            // khong sao chep SDT/email vao JSON.
            string chiTiet = JsonSerializer.Serialize(
                new
                {
                    giangVienId = giangVien.Id,
                    loai = giangVien.Loai,
                    danhSachTruongThayDoi = truongThayDoi,
                    nguoiThucHienId = nguoiThucHien.Id
                });

            await GhiNhatKyAsync(
                nguoiThucHien.Id,
                "cap_nhat_ho_so_giang_vien",
                giangVien.Id,
                chiTiet);

            await giaoDich.CommitAsync();

            TempData["ThongBao"] =
                "Đã cập nhật hồ sơ giảng viên " +
                giangVien.HoTen +
                " thành công.";

            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(
                ex,
                "Loi cap nhat giang vien {GiangVienId}",
                id);

            ModelState.AddModelError(
                string.Empty,
                "Không thể cập nhật hồ sơ. Vui lòng kiểm tra dữ liệu.");
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Loi cap nhat ho so giang vien {GiangVienId}",
                id);

            ModelState.AddModelError(
                string.Empty,
                "Có lỗi xảy ra. Hồ sơ chưa được cập nhật.");
        }

        await NapDanhSachKyNangAsync();
        return View(model);
    }

    // ======================================
    // 9. KIEM TRA LINK ONLINE
    // ======================================

    private static bool LinkOnlineHopLe(string link)
    {
        if (!Uri.TryCreate(
                link,
                UriKind.Absolute,
                out var diaChi))
        {
            return false;
        }

        return diaChi.Scheme == Uri.UriSchemeHttp ||
               diaChi.Scheme == Uri.UriSchemeHttps;
    }

    // ======================================
    // 10. GHI NHAT KY TRONG TRANSACTION
    // ======================================

    private async Task GhiNhatKyAsync(
        long nguoiThucHienId,
        string hanhDong,
        long giangVienId,
        string chiTiet)
    {
        string doiTuong = "giang_vien";
        string maDoiTuong = giangVienId.ToString();

        // SQL duoc tham so hoa bang EF Core.
        await TimeTestDirectSqlAudit.GhiAsync(
            _db,
            _testClock,
            nguoiThucHienId,
            hanhDong,
            doiTuong,
            maDoiTuong,
            chiTiet);
    }
}
