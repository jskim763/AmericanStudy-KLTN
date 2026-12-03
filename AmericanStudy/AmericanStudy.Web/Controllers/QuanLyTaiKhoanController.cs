
using System.Data;
using System.Text.Json;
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

[Authorize(Roles = "admin")]
public class QuanLyTaiKhoanController : Controller
{
    private readonly AmericanStudyDbContext _db;
    private readonly UserManager<NguoiDung> _userManager;
    private readonly RoleManager<IdentityRole<long>> _roleManager;
    private readonly ILogger<QuanLyTaiKhoanController> _logger;
    private readonly TrainingTestClock _testClock;

    // Chi cho phep 6 vai tro da thong nhat
    private static readonly HashSet<string> VaiTroHopLe =
        new(StringComparer.Ordinal)
        {
            "staff",
            "teacher",
            "receptionist",
            "student",
            "head",
            "admin"
        };

    public QuanLyTaiKhoanController(
        AmericanStudyDbContext db,
        UserManager<NguoiDung> userManager,
        RoleManager<IdentityRole<long>> roleManager,
        ILogger<QuanLyTaiKhoanController> logger,
        TrainingTestClock testClock)
    {
        _db = db;
        _userManager = userManager;
        _roleManager = roleManager;
        _logger = logger;
        _testClock = testClock;
    }

    // ==========================================
    // 1. DANH SACH TAI KHOAN
    // ==========================================
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var actor = await _userManager.GetUserAsync(User);
        if (actor == null || actor.TrangThai != TrangThaiTaiKhoan.Active ||
            !await _userManager.IsInRoleAsync(actor, "admin"))
            return Forbid();

        var danhSach = await (
            from u in _db.Users.AsNoTracking()

            join ur in _db.UserRoles.AsNoTracking()
                on u.Id equals ur.UserId
                into nhomPhanQuyen

            from ur in nhomPhanQuyen.DefaultIfEmpty()

            join r in _db.Roles.AsNoTracking()
                on ur.RoleId equals r.Id
                into nhomVaiTro

            from r in nhomVaiTro.DefaultIfEmpty()

            orderby u.Id descending

            select new TaiKhoanItemViewModel
            {
                Id = u.Id,

                TenDangNhap =
                    u.UserName ?? string.Empty,

                VaiTro = r == null
                    ? "Chua gan vai tro"
                    : (r.Name ?? "Chua gan vai tro"),

                TrangThai = u.TrangThai,

                CreatedAt = u.CreatedAt
            }
        ).ToListAsync();

        // Show existing profile links so admins can verify K22 in the UI.
        var hocViensDaGan = await _db.HocViens.AsNoTracking()
            .Where(x => x.TaiKhoanId.HasValue)
            .Select(x => new { TaiKhoanId = x.TaiKhoanId!.Value, x.MaHocVien, x.HoTen })
            .ToListAsync();
        var giangViensDaGan = await _db.GiangViens.AsNoTracking()
            .Where(x => x.TaiKhoanId.HasValue)
            .Select(x => new { TaiKhoanId = x.TaiKhoanId!.Value, x.Id, x.HoTen, x.Loai })
            .ToListAsync();

        var hocVienTheoTaiKhoan = hocViensDaGan
            .ToDictionary(x => x.TaiKhoanId, x => $"{x.MaHocVien} - {x.HoTen}");
        var giangVienTheoTaiKhoan = giangViensDaGan
            .ToDictionary(x => x.TaiKhoanId, x => $"#{x.Id} - {x.HoTen} ({x.Loai})");

        foreach (var tk in danhSach)
        {
            bool coHv = hocVienTheoTaiKhoan.TryGetValue(tk.Id, out var nhanHv);
            bool coGv = giangVienTheoTaiKhoan.TryGetValue(tk.Id, out var nhanGv);
            tk.HoSoLienKet = coHv && coGv ? "LỖI: liên kết cả HV và GV"
                : coHv ? nhanHv!
                : coGv ? nhanGv!
                : (tk.VaiTro is "teacher" or "student" ? "Chưa liên kết" : "Không áp dụng");
        }
        return View(danhSach);
    }

    // ==========================================
    // 2. HIEN THI FORM TAO TAI KHOAN
    // ==========================================
    [HttpGet]
    public async Task<IActionResult> TaoMoi()
    {
        var actor = await _userManager.GetUserAsync(User);
        if (actor == null || actor.TrangThai != TrangThaiTaiKhoan.Active ||
            !await _userManager.IsInRoleAsync(actor, "admin"))
            return Forbid();

        var vm = new TaoTaiKhoanViewModel();
        await NapDanhSachHoSoAsync(vm);
        return View(vm);
    }

    private async Task NapDanhSachHoSoAsync(TaoTaiKhoanViewModel vm)
    {
        // Profiles already linked to an account are not offered again.
        var hocViens = await _db.HocViens.AsNoTracking()
            .Where(x => x.TaiKhoanId == null)
            .OrderBy(x => x.MaHocVien)
            .Select(x => new { x.Id, x.MaHocVien, x.HoTen })
            .ToListAsync();
        vm.DanhSachHocVien = hocViens.Select(x => new SelectListItem
        {
            Value = x.Id.ToString(),
            Text = $"{x.MaHocVien} - {x.HoTen}"
        }).ToList();

        var giangViens = await _db.GiangViens.AsNoTracking()
            .Where(x => x.TaiKhoanId == null)
            .OrderBy(x => x.Id)
            .Select(x => new { x.Id, x.HoTen, x.Loai })
            .ToListAsync();
        vm.DanhSachGiangVien = giangViens.Select(x => new SelectListItem
        {
            Value = x.Id.ToString(),
            Text = $"#{x.Id} - {x.HoTen} ({(x.Loai == LoaiGiangVien.Teacher ? "Giáo viên" : "Trợ giảng")})"
        }).ToList();
    }

    private async Task<IActionResult> HienThiFormLoiAsync(TaoTaiKhoanViewModel vm)
    {
        await NapDanhSachHoSoAsync(vm);
        return View("TaoMoi", vm);
    }

    // ==========================================
    // 3. XU LY TAO TAI KHOAN
    // ==========================================
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TaoMoi(
        TaoTaiKhoanViewModel model)
    {
        // Kiem tra lai trang thai va quyen
        // cua nguoi dang thuc hien.
        var nguoiThucHien =
            await _userManager.GetUserAsync(User);

        if (nguoiThucHien == null)
        {
            return Forbid();
        }

        bool laAdmin =
            await _userManager.IsInRoleAsync(
                nguoiThucHien,
                "admin");

        if (!laAdmin ||
            !string.Equals(
                nguoiThucHien.TrangThai,
                "active",
                StringComparison.OrdinalIgnoreCase))
        {
            return Forbid();
        }

        string tenDangNhap =
            model.TenDangNhap?.Trim() ?? string.Empty;

        string vaiTro =
            model.VaiTro?.Trim() ?? string.Empty;

        // Kiem tra ten dang nhap
        if (string.IsNullOrWhiteSpace(tenDangNhap))
        {
            ModelState.AddModelError(
                nameof(model.TenDangNhap),
                "Vui lòng nhập tên đăng nhập hợp lệ.");
        }

        // Khong tin vao gia tri vai tro
        // do trinh duyet gui len.
        if (!VaiTroHopLe.Contains(vaiTro))
        {
            ModelState.AddModelError(
                nameof(model.VaiTro),
                "Vai trò được chọn không hợp lệ.");
        }

        // FR46/K22: do not accept a profile of the wrong type, even on forged POST.
        if (vaiTro == "student")
        {
            if (!model.HocVienId.HasValue || model.HocVienId.Value <= 0)
                ModelState.AddModelError(nameof(model.HocVienId),
                    "Phải chọn hồ sơ học viên chưa có tài khoản.");
            if (model.GiangVienId.HasValue)
                ModelState.AddModelError(string.Empty,
                    "Tài khoản học viên không thể liên kết hồ sơ giảng viên.");
        }
        else if (vaiTro == "teacher")
        {
            if (!model.GiangVienId.HasValue || model.GiangVienId.Value <= 0)
                ModelState.AddModelError(nameof(model.GiangVienId),
                    "Phải chọn hồ sơ giáo viên hoặc trợ giảng chưa có tài khoản.");
            if (model.HocVienId.HasValue)
                ModelState.AddModelError(string.Empty,
                    "Tài khoản giáo viên không thể liên kết hồ sơ học viên.");
        }
        else if (model.HocVienId.HasValue || model.GiangVienId.HasValue)
        {
            ModelState.AddModelError(string.Empty,
                "Vai trò được chọn không được liên kết hồ sơ học viên/giảng viên.");
        }

        if (!ModelState.IsValid)
            return await HienThiFormLoiAsync(model);

        // Kiem tra vai tro co trong database
        bool vaiTroTonTai =
            await _roleManager.RoleExistsAsync(vaiTro);

        if (!vaiTroTonTai)
        {
            ModelState.AddModelError(
                nameof(model.VaiTro),
                "Vai trò chưa tồn tại trong hệ thống.");

            return await HienThiFormLoiAsync(model);
        }

        // Kiem tra ten dang nhap trung
        var taiKhoanDaCo =
            await _userManager.FindByNameAsync(
                tenDangNhap);

        if (taiKhoanDaCo != null)
        {
            ModelState.AddModelError(
                nameof(model.TenDangNhap),
                "Tên đăng nhập đã được sử dụng.");

            return await HienThiFormLoiAsync(model);
        }

        // Tao doi tuong tai khoan
        // Khong gan PasswordHash truc tiep.
        var taiKhoan = new NguoiDung
        {
            UserName = tenDangNhap,

            TrangThai = "active",

            CreatedAt = DateTime.UtcNow,

            UpdatedAt = DateTime.UtcNow
        };

        // Populate selects before starting the transaction so error paths do
        // not query the database through a rolled-back transaction.
        await NapDanhSachHoSoAsync(model);

        try
        {
            // Tao tai khoan, gan vai tro va ghi nhat ky
            // trong cung mot transaction.
            await using var giaoDich =
                await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            // Recheck profile inside the transaction (do NOT trust the browser list).
            HocVien? hocVien = null;
            GiangVien? giangVien = null;
            if (vaiTro == "student")
            {
                hocVien = await _db.HocViens.SingleOrDefaultAsync(
                    x => x.Id == model.HocVienId!.Value);
                if (hocVien == null || hocVien.TaiKhoanId.HasValue)
                {
                    await giaoDich.RollbackAsync();
                    ModelState.AddModelError(nameof(model.HocVienId),
                        "Hồ sơ học viên không tồn tại hoặc đã liên kết tài khoản.");
                    return View("TaoMoi", model);
                }
            }
            else if (vaiTro == "teacher")
            {
                giangVien = await _db.GiangViens.SingleOrDefaultAsync(
                    x => x.Id == model.GiangVienId!.Value);
                if (giangVien == null || giangVien.TaiKhoanId.HasValue ||
                    (giangVien.Loai != LoaiGiangVien.Teacher &&
                     giangVien.Loai != LoaiGiangVien.Assistant))
                {
                    await giaoDich.RollbackAsync();
                    ModelState.AddModelError(nameof(model.GiangVienId),
                        "Hồ sơ GV/TA không tồn tại, sai loại hoặc đã liên kết tài khoản.");
                    return View("TaoMoi", model);
                }
            }

            // 3.1. Tao tai khoan bang Identity
            var ketQuaTao =
                await _userManager.CreateAsync(
                    taiKhoan,
                    model.MatKhau);

            if (!ketQuaTao.Succeeded)
            {
                await giaoDich.RollbackAsync();

                foreach (var loi in ketQuaTao.Errors)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        loi.Description);
                }

                return View("TaoMoi", model);
            }

            // 3.2. Gan dung mot vai tro
            var ketQuaGanVaiTro =
                await _userManager.AddToRoleAsync(
                    taiKhoan,
                    vaiTro);

            if (!ketQuaGanVaiTro.Succeeded)
            {
                await giaoDich.RollbackAsync();

                foreach (var loi in ketQuaGanVaiTro.Errors)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        loi.Description);
                }

                return View("TaoMoi", model);
            }

            // 3.3. Link the new account to the selected profile, in THIS transaction.
            // Partial unique indexes + Serializable protect against accidental reuse.
            if (hocVien != null)
            {
                hocVien.TaiKhoanId = taiKhoan.Id;
                hocVien.UpdatedAt = _testClock.BusinessNowUtc;
                await _db.SaveChangesAsync();
            }
            else if (giangVien != null)
            {
                giangVien.TaiKhoanId = taiKhoan.Id;
                giangVien.UpdatedAt = _testClock.BusinessNowUtc;
                await _db.SaveChangesAsync();
            }

            // 3.4. Tao du lieu nhat ky
            string chiTiet = JsonSerializer.Serialize(
                new
                {
                    taiKhoanId = taiKhoan.Id,
                    tenDangNhap = taiKhoan.UserName,
                    vaiTro = vaiTro,
                    loaiHoSo = hocVien != null ? "hoc_vien" : giangVien != null ? "giang_vien" : null,
                    hoSoId = hocVien?.Id ?? giangVien?.Id,
                    trangThai = taiKhoan.TrangThai,
                    nguoiThucHienId = nguoiThucHien.Id
                });

            // 3.5. Ghi nhat ky dung cau truc
            // bang dbo.nhat_ky_thao_tac.
            // Khong ghi mat khau vao nhat ky.
            await TimeTestDirectSqlAudit.GhiAsync(
                _db,
                _testClock,
                nguoiThucHien.Id,
                "tao_tai_khoan",
                "nguoi_dung",
                taiKhoan.Id.ToString(),
                chiTiet);

            // 3.6. Hoan tat transaction
            await giaoDich.CommitAsync();

            TempData["ThongBao"] =
                "Đã tạo tài khoản " +
                tenDangNhap +
                " thành công.";

            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Loi tao tai khoan {TenDangNhap}",
                tenDangNhap);

            ModelState.AddModelError(
                string.Empty,
                "Không thể tạo tài khoản. " +
                "Dữ liệu chưa được lưu thành công.");

            return View("TaoMoi", model);
        }
    }

    // ==========================================
    // 4. KHOA TAI KHOAN
    // ==========================================
    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Khoa(long id)
    {
        return CapNhatTrangThaiAsync(id, "locked");
    }

    // ==========================================
    // 5. MO KHOA TAI KHOAN
    // ==========================================
    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> MoKhoa(long id)
    {
        return CapNhatTrangThaiAsync(id, "active");
    }

    // ==========================================
    // 6. XU LY KHOA / MO KHOA
    // ==========================================
    private async Task<IActionResult> CapNhatTrangThaiAsync(
        long id,
        string trangThaiMoi)
    {
        if (id <= 0)
        {
            return BadRequest();
        }

        var nguoiThucHien =
            await _userManager.GetUserAsync(User);

        if (nguoiThucHien == null)
        {
            return Forbid();
        }

        bool laAdmin =
            await _userManager.IsInRoleAsync(
                nguoiThucHien,
                "admin");

        if (!laAdmin ||
            !string.Equals(
                nguoiThucHien.TrangThai,
                "active",
                StringComparison.OrdinalIgnoreCase))
        {
            return Forbid();
        }

        var taiKhoan =
            await _userManager.FindByIdAsync(
                id.ToString());

        if (taiKhoan == null)
        {
            return NotFound();
        }

        bool dangKhoa = trangThaiMoi == "locked";

        // Khong cho phep tu khoa tai khoan
        if (dangKhoa &&
            taiKhoan.Id == nguoiThucHien.Id)
        {
            TempData["Loi"] =
                "Không thể tự khóa tài khoản đang đăng nhập.";

            return RedirectToAction(nameof(Index));
        }

        // Bao ve tai khoan admin
        if (dangKhoa &&
            await _userManager.IsInRoleAsync(
                taiKhoan,
                "admin"))
        {
            TempData["Loi"] =
                "Không cho phép khóa tài khoản quản trị viên.";

            return RedirectToAction(nameof(Index));
        }

        // Trang thai da dung
        if (string.Equals(
            taiKhoan.TrangThai,
            trangThaiMoi,
            StringComparison.OrdinalIgnoreCase))
        {
            TempData["ThongBao"] =
                "Tài khoản đã ở trạng thái yêu cầu.";

            return RedirectToAction(nameof(Index));
        }

        string trangThaiCu = taiKhoan.TrangThai;

        await using var giaoDich =
            await _db.Database.BeginTransactionAsync();

        try
        {
            taiKhoan.TrangThai = trangThaiMoi;

            // Cap nhat Security Stamp
            var ketQua =
                await _userManager.UpdateSecurityStampAsync(
                    taiKhoan);

            if (!ketQua.Succeeded)
            {
                await giaoDich.RollbackAsync();

                TempData["Loi"] =
                    "Không thể cập nhật trạng thái tài khoản.";

                return RedirectToAction(nameof(Index));
            }

            string hanhDong = dangKhoa
                ? "khoa_tai_khoan"
                : "mo_khoa_tai_khoan";

            string chiTiet = JsonSerializer.Serialize(
                new
                {
                    taiKhoanId = taiKhoan.Id,
                    tenDangNhap = taiKhoan.UserName,
                    trangThaiCu = trangThaiCu,
                    trangThaiMoi = trangThaiMoi,
                    nguoiThucHienId = nguoiThucHien.Id
                });

            await TimeTestDirectSqlAudit.GhiAsync(
                _db,
                _testClock,
                nguoiThucHien.Id,
                hanhDong,
                "nguoi_dung",
                taiKhoan.Id.ToString(),
                chiTiet);

            await giaoDich.CommitAsync();

            TempData["ThongBao"] = dangKhoa
                ? "Đã khóa tài khoản thành công."
                : "Đã mở khóa tài khoản thành công.";
        }
        catch (Exception ex)
        {
            await giaoDich.RollbackAsync();

            _logger.LogError(
                ex,
                "Loi cap nhat trang thai tai khoan {TaiKhoanId}",
                id);

            TempData["Loi"] =
                "Có lỗi xảy ra. Thay đổi chưa được lưu.";
        }

        return RedirectToAction(nameof(Index));
    }
}
