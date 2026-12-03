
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

// UC1 - Quan ly thong tin hoc vien
[Authorize(Roles = "staff")]
public class HocVienController : Controller
{
    private readonly AmericanStudyDbContext _db;
    private readonly UserManager<NguoiDung> _userManager;
    private readonly ILogger<HocVienController> _logger;
    private readonly TrainingTestClock _testClock;

    public HocVienController(
        AmericanStudyDbContext db,
        UserManager<NguoiDung> userManager,
        ILogger<HocVienController> logger, TrainingTestClock testClock)
    {
        _db = db;
        _userManager = userManager;
        _logger = logger;
        _testClock = testClock;
    }

    // ==========================================
    // 1. KIEM TRA QUYEN NHAN VIEN DAO TAO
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
    // 2. TRA CUU HOC VIEN
    // GET /HocVien
    // ==========================================

    [HttpGet]
    public async Task<IActionResult> Index(
        string? tuKhoa,
        string? trangThai,
        long? chuongTrinhId,
        long? trinhDoId,
        bool chiChuaCoLop = false,
        bool chiCuaToi = false)
    {
        var nguoiDung =
            await LayNhanVienHopLeAsync();

        if (nguoiDung == null)
        {
            return Forbid();
        }

        var model = new TraCuuHocVienViewModel
        {
            TuKhoa = (tuKhoa ?? "").Trim(),

            TrangThai = (trangThai ?? "")
                .Trim()
                .ToLowerInvariant(),

            ChiChuaCoLop = chiChuaCoLop,
            ChiCuaToi = chiCuaToi,
            ChuongTrinhId = chuongTrinhId,
            TrinhDoId = trinhDoId
        };

        if (model.TrangThai != "" &&
            model.TrangThai != "studying" &&
            model.TrangThai != "paused" &&
            model.TrangThai != "quit")
        {
            return BadRequest(
                "Trạng thái học viên không hợp lệ.");
        }

        model.ChuongTrinhs = await _db.ChuongTrinhs.AsNoTracking()
            .OrderBy(c => c.TenChuongTrinh)
            .Select(c => new Uc1DanhMucLocVm { Id = c.Id, Ten = c.TenChuongTrinh })
            .ToListAsync();
        model.TrinhDos = await _db.TrinhDos.AsNoTracking()
            .OrderBy(t => t.ChuongTrinh.TenChuongTrinh).ThenBy(t => t.ThuTu)
            .Select(t => new Uc1TrinhDoLocVm
            {
                Id = t.Id, ChuongTrinhId = t.ChuongTrinhId, Ten = t.TenTrinhDo
            }).ToListAsync();
        if (chuongTrinhId.HasValue && !model.ChuongTrinhs.Any(x => x.Id == chuongTrinhId.Value))
            return BadRequest("Chương trình lọc không hợp lệ.");
        if (trinhDoId.HasValue && (!chuongTrinhId.HasValue ||
            !model.TrinhDos.Any(x => x.Id == trinhDoId.Value && x.ChuongTrinhId == chuongTrinhId.Value)))
            return BadRequest("Trình độ không thuộc chương trình được chọn.");

        IQueryable<HocVien> truyVan =
            _db.HocViens.AsNoTracking();

        // Tim theo ma, ten, SDT, email
        if (!string.IsNullOrWhiteSpace(model.TuKhoa))
        {
            string tuKhoaTim = model.TuKhoa;

            truyVan = truyVan.Where(h =>
                h.MaHocVien.Contains(tuKhoaTim) ||
                h.HoTen.Contains(tuKhoaTim) ||
                h.SoDienThoai.Contains(tuKhoaTim) ||
                h.Email.Contains(tuKhoaTim));
        }

        // A3: chuong trinh cua hoc vien la chuong trinh cua trinh do HIEN TAI.
        // Khong suy tu hop dong cu hoac lop cu.
        if (chuongTrinhId.HasValue)
            truyVan = truyVan.Where(h => h.TrinhDo != null &&
                h.TrinhDo.ChuongTrinhId == chuongTrinhId.Value);
        if (trinhDoId.HasValue)
            truyVan = truyVan.Where(h => h.TrinhDoId == trinhDoId.Value);

        // Loc trang thai
        if (!string.IsNullOrWhiteSpace(model.TrangThai))
        {
            string trangThaiLoc = model.TrangThai;

            truyVan = truyVan.Where(
                h => h.TrangThai == trangThaiLoc);
        }

        // Loc hoc vien minh phu trach
        if (model.ChiCuaToi)
        {
            long maNhanVien = nguoiDung.Id;

            truyVan = truyVan.Where(
                h => h.NguoiPhuTrachId == maNhanVien);
        }

        DateOnly homNay =
            DateOnly.FromDateTime(_testClock.BusinessNowVn);

        // Hoc vien dang hoc nhung chua co
        // giai doan thanh vien lop hieu luc
        if (model.ChiChuaCoLop)
        {
            truyVan = truyVan.Where(h =>
                h.TrangThai == "studying" &&
                !_db.ThanhVienLops.Any(tv =>
                    tv.HocVienId == h.Id &&
                    tv.NgayVao <= homNay &&
                    (
                        !tv.NgayRa.HasValue ||
                        tv.NgayRa.Value > homNay
                    )));
        }

        model.DanhSach = await truyVan
            .OrderBy(h => h.HoTen)
            .ThenBy(h => h.MaHocVien)
            .Select(h => new HocVienDanhSachItemViewModel
            {
                Id = h.Id,

                MaHocVien = h.MaHocVien,
                HoTen = h.HoTen,
                SoDienThoai = h.SoDienThoai,
                Email = h.Email,
                TrangThai = h.TrangThai,

                TenTrinhDo =
                    h.TrinhDo != null ? h.TrinhDo.TenTrinhDo : "",
                TenChuongTrinh =
                    h.TrinhDo != null ? h.TrinhDo.ChuongTrinh.TenChuongTrinh : "",
                LopChinhHienTai = _db.ThanhVienLops
                    .Where(tv => tv.HocVienId == h.Id && tv.NgayVao <= homNay &&
                        (!tv.NgayRa.HasValue || tv.NgayRa.Value > homNay))
                    .OrderByDescending(tv => tv.NgayVao).ThenByDescending(tv => tv.Id)
                    .Select(tv => tv.LopHoc.MaLop).FirstOrDefault(),

                NguoiPhuTrach =
                    h.NguoiPhuTrach != null
                    ? (h.NguoiPhuTrach.UserName ?? "")
                    : "",

                ChuaCoLop =
                    h.TrangThai == "studying" &&
                    !_db.ThanhVienLops.Any(tv =>
                        tv.HocVienId == h.Id &&
                        tv.NgayVao <= homNay &&
                        (
                            !tv.NgayRa.HasValue ||
                            tv.NgayRa.Value > homNay
                        ))
            })
            .ToListAsync();

        return View(model);
    }

    // ==========================================
    // 3. XEM CHI TIET HOC VIEN
    // GET /HocVien/ChiTiet/1
    // ==========================================

    [HttpGet]
    public async Task<IActionResult> ChiTiet(long id)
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

        var model = await _db.HocViens
            .AsNoTracking()
            .Where(h => h.Id == id)
            .Select(h => new ChiTietHocVienViewModel
            {
                Id = h.Id,

                MaHocVien = h.MaHocVien,
                HoTen = h.HoTen,

                SoDienThoai = h.SoDienThoai,
                Email = h.Email,

                NgaySinh = h.NgaySinh,
                GioiTinh = h.GioiTinh,

                HoTenPhuHuynh = h.HoTenPhuHuynh,
                SdtPhuHuynh = h.SdtPhuHuynh,

                TrangThai = h.TrangThai,

                TenTrinhDo =
                    h.TrinhDo != null ? h.TrinhDo.TenTrinhDo : "",
                TenChuongTrinh =
                    h.TrinhDo != null ? h.TrinhDo.ChuongTrinh.TenChuongTrinh : "",

                NguoiPhuTrachId =
                    h.NguoiPhuTrachId,

                NguoiPhuTrach =
                    h.NguoiPhuTrach != null
                    ? (h.NguoiPhuTrach.UserName ?? "")
                    : "",

                TaiKhoanId = h.TaiKhoanId,

                CreatedAt = h.CreatedAt,
                UpdatedAt = h.UpdatedAt
            })
            .FirstOrDefaultAsync();

        if (model == null)
        {
            return NotFound();
        }

        var homNayChiTiet = _testClock.BusinessTodayVn;
        var hopDongHieuLuc = await _db.HopDongs.AsNoTracking()
            .Where(h => h.HocVienId == id && h.DeletedAt == null &&
                h.NgayBatDau <= homNayChiTiet &&
                (!h.NgayKetThuc.HasValue || h.NgayKetThuc.Value >= homNayChiTiet))
            .OrderByDescending(h => h.NgayBatDau).ThenByDescending(h => h.Id)
            .Select(h => new Uc1HopDongHieuLucVm
            {
                MaHopDong = h.MaHopDong,
                TenChuongTrinh = h.ChuongTrinh.TenChuongTrinh,
                HinhThuc = h.HinhThucLoaiLop.HinhThuc,
                LoaiLop = h.HinhThucLoaiLop.Loai
            }).ToListAsync();
        model.SoHopDongHieuLuc = hopDongHieuLuc.Count;
        model.HopDongHieuLuc = hopDongHieuLuc.FirstOrDefault();
        return View(model);
    }

    // ==========================================
    // 4. NAP DANH MUC CHO FORM TAO HOC VIEN
    // ==========================================

    private async Task NapDanhMucAsync()
    {
        var nhanViens = await (
            from u in _db.Users.AsNoTracking()

            join ur in _db.UserRoles.AsNoTracking()
                on u.Id equals ur.UserId

            join r in _db.Roles.AsNoTracking()
                on ur.RoleId equals r.Id

            where r.Name == "staff"
                && u.TrangThai == "active"

            orderby u.UserName

            select new
            {
                u.Id,
                u.UserName
            }
        ).ToListAsync();

        ViewBag.DanhSachNhanVien = nhanViens
            .Select(u => new SelectListItem
            {
                Value = u.Id.ToString(),
                Text = u.UserName ?? ""
            })
            .ToList();

    }

    // ==========================================
    // 5. HIEN THI FORM TAO HO SO
    // GET /HocVien/TaoMoi
    // ==========================================

    [HttpGet]
    public async Task<IActionResult> TaoMoi()
    {
        var nguoiDung =
            await LayNhanVienHopLeAsync();

        if (nguoiDung == null)
        {
            return Forbid();
        }

        await NapDanhMucAsync();

        var model = new TaoHocVienViewModel
        {
            NguoiPhuTrachId = nguoiDung.Id
        };

        return View(model);
    }

    // ==========================================
    // 6. XU LY TAO HO SO HOC VIEN
    // POST /HocVien/TaoMoi
    // ==========================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TaoMoi(
        TaoHocVienViewModel model)
    {
        var nguoiThucHien =
            await LayNhanVienHopLeAsync();

        if (nguoiThucHien == null)
        {
            return Forbid();
        }

        // Chuan hoa du lieu
        model.MaHocVien =
            (model.MaHocVien ?? "").Trim();

        model.HoTen =
            (model.HoTen ?? "").Trim();

        model.SoDienThoai =
            (model.SoDienThoai ?? "").Trim();

        model.Email =
            (model.Email ?? "").Trim();

        model.HoTenPhuHuynh =
            string.IsNullOrWhiteSpace(model.HoTenPhuHuynh)
                ? null
                : model.HoTenPhuHuynh.Trim();

        model.SdtPhuHuynh =
            string.IsNullOrWhiteSpace(model.SdtPhuHuynh)
                ? null
                : model.SdtPhuHuynh.Trim();

        model.GioiTinh =
            string.IsNullOrWhiteSpace(model.GioiTinh)
                ? null
                : model.GioiTinh.Trim().ToLowerInvariant();

        // Kiem tra du lieu
        if (string.IsNullOrWhiteSpace(model.MaHocVien))
        {
            ModelState.AddModelError(
                nameof(model.MaHocVien),
                "Mã học viên không được để trống.");
        }

        if (string.IsNullOrWhiteSpace(model.HoTen))
        {
            ModelState.AddModelError(
                nameof(model.HoTen),
                "Họ tên học viên không được để trống.");
        }

        if (model.GioiTinh != null &&
            model.GioiTinh != "male" &&
            model.GioiTinh != "female")
        {
            ModelState.AddModelError(
                nameof(model.GioiTinh),
                "Giới tính không hợp lệ.");
        }

        if (model.NgaySinh.HasValue &&
            model.NgaySinh.Value >
                DateOnly.FromDateTime(_testClock.BusinessNowVn))
        {
            ModelState.AddModelError(
                nameof(model.NgaySinh),
                "Ngày sinh không được ở tương lai.");
        }

        // Kiem tra nguoi phu trach
        if (model.NguoiPhuTrachId.HasValue &&
            model.NguoiPhuTrachId.Value > 0)
        {
            long maNguoiPhuTrach =
                model.NguoiPhuTrachId.Value;

            bool nhanVienHopLe = await (
                from u in _db.Users.AsNoTracking()

                join ur in _db.UserRoles.AsNoTracking()
                    on u.Id equals ur.UserId

                join r in _db.Roles.AsNoTracking()
                    on ur.RoleId equals r.Id

                where u.Id == maNguoiPhuTrach
                    && u.TrangThai == "active"
                    && r.Name == "staff"

                select u.Id
            ).AnyAsync();

            if (!nhanVienHopLe)
            {
                ModelState.AddModelError(
                    nameof(model.NguoiPhuTrachId),
                    "Người phụ trách phải là nhân viên đào tạo đang hoạt động.");
            }
        }
        else
        {
            ModelState.AddModelError(
                nameof(model.NguoiPhuTrachId),
                "Vui lòng chọn nhân viên phụ trách.");
        }

        // Kiem tra ma hoc vien trung
        if (!string.IsNullOrWhiteSpace(model.MaHocVien))
        {
            bool maDaTonTai =
                await _db.HocViens
                    .IgnoreQueryFilters()
                    .AsNoTracking()
                    .AnyAsync(h =>
                        h.MaHocVien == model.MaHocVien);

            if (maDaTonTai)
            {
                ModelState.AddModelError(
                    nameof(model.MaHocVien),
                    "Mã học viên đã tồn tại trong hệ thống.");
            }
        }

        if (!ModelState.IsValid)
        {
            await NapDanhMucAsync();
            return View(model);
        }

        // Tao ho so
        var hocVien = new HocVien
        {
            MaHocVien = model.MaHocVien,
            HoTen = model.HoTen,

            SoDienThoai = model.SoDienThoai,
            Email = model.Email,

            NgaySinh = model.NgaySinh,
            GioiTinh = model.GioiTinh,

            HoTenPhuHuynh = model.HoTenPhuHuynh,
            SdtPhuHuynh = model.SdtPhuHuynh,

            NguoiPhuTrachId =
                model.NguoiPhuTrachId!.Value,

            TrinhDoId = null,

            TaiKhoanId = null,
            TrangThai = "studying",
            NgayNghiHan = null,

            CreatedAt = _testClock.BusinessNowUtc,
            UpdatedAt = _testClock.BusinessNowUtc
        };

        // Luu ho so va nhat ky cung transaction
        try
        {
            await using var giaoDich =
                await _db.Database.BeginTransactionAsync();

            _db.HocViens.Add(hocVien);
            await _db.SaveChangesAsync();

            string chiTiet = JsonSerializer.Serialize(
                new
                {
                    hocVienId = hocVien.Id,
                    maHocVien = hocVien.MaHocVien,
                    nguoiPhuTrachId =
                        hocVien.NguoiPhuTrachId,
                    trinhDoId = hocVien.TrinhDoId,
                    trangThai = hocVien.TrangThai,
                    nguoiThucHienId = nguoiThucHien.Id
                });

            string hanhDong = "tao_ho_so_hoc_vien";
            string doiTuong = "hoc_vien";
            string maDoiTuong = hocVien.Id.ToString();

            await TimeTestDirectSqlAudit.GhiAsync(
                _db,
                _testClock,
                nguoiThucHien.Id,
                hanhDong,
                doiTuong,
                maDoiTuong,
                chiTiet);

            await giaoDich.CommitAsync();

            TempData["ThongBao"] =
                "Đã tạo hồ sơ học viên " +
                hocVien.MaHocVien +
                " thành công.";

            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(
                ex,
                "Loi luu ho so hoc vien {MaHocVien}",
                model.MaHocVien);

            ModelState.AddModelError(
                string.Empty,
                "Không thể lưu hồ sơ. Vui lòng kiểm tra mã học viên và dữ liệu nhập.");
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Loi tao ho so hoc vien {MaHocVien}",
                model.MaHocVien);

            ModelState.AddModelError(
                string.Empty,
                "Có lỗi xảy ra. Hồ sơ chưa được tạo thành công.");
        }

        await NapDanhMucAsync();
        return View(model);
    }

    // ==========================================
    // 7. CAP NHAT HO SO - GET (MOI)
    // GET /HocVien/CapNhat/1
    // ==========================================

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

        // Lay du lieu hien tai tu SQL Server
        var model = await _db.HocViens
            .AsNoTracking()
            .Where(h => h.Id == id)
            .Select(h => new CapNhatHocVienViewModel
            {
                Id = h.Id,
                MaHocVien = h.MaHocVien,

                HoTen = h.HoTen,
                SoDienThoai = h.SoDienThoai,
                Email = h.Email,

                NgaySinh = h.NgaySinh,
                GioiTinh = h.GioiTinh,

                HoTenPhuHuynh = h.HoTenPhuHuynh,
                SdtPhuHuynh = h.SdtPhuHuynh,

                TrangThai = h.TrangThai,

                TenTrinhDo =
                    h.TrinhDo != null ? h.TrinhDo.TenTrinhDo : "",
                TenChuongTrinh =
                    h.TrinhDo != null ? h.TrinhDo.ChuongTrinh.TenChuongTrinh : "",

                NguoiPhuTrach =
                    h.NguoiPhuTrach != null
                    ? (h.NguoiPhuTrach.UserName ?? "")
                    : ""
            })
            .FirstOrDefaultAsync();

        if (model == null)
        {
            return NotFound();
        }

        return View(model);
    }

    // ==========================================
    // 8. CAP NHAT HO SO - POST (MOI)
    // POST /HocVien/CapNhat/1
    // ==========================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CapNhat(
        long id,
        CapNhatHocVienViewModel model)
    {
        if (id <= 0 || id != model.Id)
        {
            return BadRequest();
        }

        // 8.1. Kiem tra quyen nguoi thuc hien
        var nguoiThucHien =
            await LayNhanVienHopLeAsync();

        if (nguoiThucHien == null)
        {
            return Forbid();
        }

        // 8.2. Lay lai ho so that tu database.
        // Chua thay doi gi cho den khi kiem tra xong.
        var hocVien = await _db.HocViens
            .Include(h => h.TrinhDo).ThenInclude(t => t!.ChuongTrinh)
            .Include(h => h.NguoiPhuTrach)
            .FirstOrDefaultAsync(h => h.Id == id);

        if (hocVien == null)
        {
            return NotFound();
        }

        // 8.3. Chi lay cac truong duoc phep sua
        model.HoTen =
            (model.HoTen ?? "").Trim();

        model.SoDienThoai =
            (model.SoDienThoai ?? "").Trim();

        model.Email =
            (model.Email ?? "").Trim();

        model.GioiTinh =
            string.IsNullOrWhiteSpace(model.GioiTinh)
                ? null
                : model.GioiTinh.Trim().ToLowerInvariant();

        model.HoTenPhuHuynh =
            string.IsNullOrWhiteSpace(model.HoTenPhuHuynh)
                ? null
                : model.HoTenPhuHuynh.Trim();

        model.SdtPhuHuynh =
            string.IsNullOrWhiteSpace(model.SdtPhuHuynh)
                ? null
                : model.SdtPhuHuynh.Trim();

        // 8.4. Thong tin chi doc phai lay tu DB,
        // khong tin du lieu gui tu trinh duyet.
        model.MaHocVien = hocVien.MaHocVien;
        model.TrangThai = hocVien.TrangThai;

        model.TenTrinhDo =
            hocVien.TrinhDo?.TenTrinhDo ?? "";
        model.TenChuongTrinh =
            hocVien.TrinhDo?.ChuongTrinh?.TenChuongTrinh ?? "";

        model.NguoiPhuTrach =
            hocVien.NguoiPhuTrach?.UserName ?? "";

        // Cac truong chi doc khong can gui
        // trong form POST.
        ModelState.Remove(nameof(model.MaHocVien));
        ModelState.Remove(nameof(model.TrangThai));
        ModelState.Remove(nameof(model.TenTrinhDo));
        ModelState.Remove(nameof(model.TenChuongTrinh));
        ModelState.Remove(nameof(model.NguoiPhuTrach));

        // 8.5. Kiem tra du lieu
        if (string.IsNullOrWhiteSpace(model.HoTen))
        {
            ModelState.AddModelError(
                nameof(model.HoTen),
                "Vui lòng nhập họ tên học viên.");
        }

        if (string.IsNullOrWhiteSpace(model.SoDienThoai))
        {
            ModelState.AddModelError(
                nameof(model.SoDienThoai),
                "Vui lòng nhập số điện thoại.");
        }

        if (string.IsNullOrWhiteSpace(model.Email))
        {
            ModelState.AddModelError(
                nameof(model.Email),
                "Vui lòng nhập email.");
        }

        if (model.GioiTinh != null &&
            model.GioiTinh != "male" &&
            model.GioiTinh != "female")
        {
            ModelState.AddModelError(
                nameof(model.GioiTinh),
                "Giới tính không hợp lệ.");
        }

        if (model.NgaySinh.HasValue &&
            model.NgaySinh.Value >
                DateOnly.FromDateTime(_testClock.BusinessNowVn))
        {
            ModelState.AddModelError(
                nameof(model.NgaySinh),
                "Ngày sinh không được ở tương lai.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // ======================================
        // 9. XAC DINH NHUNG TRUONG THAY DOI
        // ======================================

        var truongThayDoi = new List<string>();

        if (hocVien.HoTen != model.HoTen)
            truongThayDoi.Add("ho_ten");

        if (hocVien.SoDienThoai != model.SoDienThoai)
            truongThayDoi.Add("so_dien_thoai");

        if (hocVien.Email != model.Email)
            truongThayDoi.Add("email");

        if (hocVien.NgaySinh != model.NgaySinh)
            truongThayDoi.Add("ngay_sinh");

        if (hocVien.GioiTinh != model.GioiTinh)
            truongThayDoi.Add("gioi_tinh");

        if (hocVien.HoTenPhuHuynh != model.HoTenPhuHuynh)
            truongThayDoi.Add("ho_ten_phu_huynh");

        if (hocVien.SdtPhuHuynh != model.SdtPhuHuynh)
            truongThayDoi.Add("sdt_phu_huynh");

        // Neu khong thay doi gi thi khong tao
        // ban ghi nhat ky khong can thiet.
        if (truongThayDoi.Count == 0)
        {
            TempData["ThongBao"] =
                "Hồ sơ không có thông tin thay đổi.";

            return RedirectToAction(nameof(Index));
        }

        // ======================================
        // 10. CAP NHAT HO SO VA GHI NHAT KY
        // ======================================

        try
        {
            await using var giaoDich =
                await _db.Database.BeginTransactionAsync();

            // Chi cap nhat cac truong cho phep
            hocVien.HoTen = model.HoTen;
            hocVien.SoDienThoai = model.SoDienThoai;
            hocVien.Email = model.Email;

            hocVien.NgaySinh = model.NgaySinh;
            hocVien.GioiTinh = model.GioiTinh;

            hocVien.HoTenPhuHuynh =
                model.HoTenPhuHuynh;

            hocVien.SdtPhuHuynh =
                model.SdtPhuHuynh;

            hocVien.UpdatedAt = _testClock.BusinessNowUtc;

            // KHONG thay doi:
            // MaHocVien, TrangThai,
            // TrinhDoId, NguoiPhuTrachId,
            // TaiKhoanId va thong tin lop/hop dong.

            await _db.SaveChangesAsync();

            // Chi ghi ten truong thay doi
            // de han che dua du lieu ca nhan
            // vao nhat ky bat bien.
            string chiTiet = JsonSerializer.Serialize(
                new
                {
                    hocVienId = hocVien.Id,
                    maHocVien = hocVien.MaHocVien,
                    truongThayDoi = truongThayDoi,
                    nguoiThucHienId = nguoiThucHien.Id
                });

            string hanhDong =
                "cap_nhat_ho_so_hoc_vien";

            string doiTuong = "hoc_vien";
            string maDoiTuong = hocVien.Id.ToString();

            await TimeTestDirectSqlAudit.GhiAsync(
                _db,
                _testClock,
                nguoiThucHien.Id,
                hanhDong,
                doiTuong,
                maDoiTuong,
                chiTiet);

            // Ca cap nhat va nhat ky deu thanh cong
            // thi moi xac nhan giao dich.
            await giaoDich.CommitAsync();

            TempData["ThongBao"] =
                "Đã cập nhật hồ sơ học viên " +
                hocVien.MaHocVien +
                " thành công.";

            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(
                ex,
                "Loi cap nhat ho so hoc vien {HocVienId}",
                id);

            ModelState.AddModelError(
                string.Empty,
                "Không thể cập nhật hồ sơ. Vui lòng kiểm tra dữ liệu nhập.");
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Loi xu ly cap nhat ho so {HocVienId}",
                id);

            ModelState.AddModelError(
                string.Empty,
                "Có lỗi xảy ra. Thay đổi chưa được lưu thành công.");
        }

        // Neu co loi, hien lai form va du lieu da nhap.
        return View(model);
    }
}
