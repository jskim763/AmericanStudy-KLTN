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
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace AmericanStudy.Web.Controllers;

// UC3 / P6: moi ky nang co dung mot ca / tuan; GV theo chuyen mon.
[Authorize(Roles = "staff")]
public class LopHocController : Controller
{
    private readonly AmericanStudyDbContext _db;
    private readonly UserManager<NguoiDung> _userManager;
    private readonly ILogger<LopHocController> _logger;
    private readonly TrainingTestClock _testClock;
    private readonly P6ThoiGianLichService _p6Time;

    public LopHocController(AmericanStudyDbContext db,
        UserManager<NguoiDung> userManager, ILogger<LopHocController> logger,
        TrainingTestClock testClock, P6ThoiGianLichService p6Time)
    {
        _db = db;
        _userManager = userManager;
        _logger = logger;
        _testClock = testClock;
        _p6Time = p6Time;
    }

    private sealed record CaNhap(long KyNangId, long GiangVienId,
        long? TroGiangId, byte Thu, TimeOnly BatDau, TimeOnly KetThuc);

    private sealed record BuoiDuKien(long KyNangId, DateOnly Ngay,
        TimeOnly BatDau, TimeOnly KetThuc, int SoThuTu);

    private DateOnly HomNayVietNam() => _testClock.BusinessTodayVn;

    private async Task<NguoiDung?> LayStaffAsync()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null || user.TrangThai != "active") return null;
        return await _userManager.IsInRoleAsync(user, "staff") ? user : null;
    }

    private async Task NapDanhMucAsync()
    {
        var chuongTrinhs = await _db.Set<ChuongTrinh>()
            .AsNoTracking().OrderBy(c => c.Id).ToListAsync();
        ViewBag.DanhSachChuongTrinh = chuongTrinhs.Select(c => new SelectListItem
        {
            Value = c.Id.ToString(), Text = c.TenChuongTrinh
        }).ToList();

        var trinhDos = await _db.Set<TrinhDo>().AsNoTracking()
            .Include(t => t.ChuongTrinh)
            .OrderBy(t => t.ChuongTrinhId).ThenBy(t => t.ThuTu)
            .ToListAsync();
        ViewBag.DanhSachTrinhDo = trinhDos.Select(t => new SelectListItem
        {
            Value = t.Id.ToString(),
            Text = $"{t.ChuongTrinh.TenChuongTrinh} - {t.TenTrinhDo} - {t.SoBuoiChuan} buoi"
        }).ToList();

        var hinhThucs = await _db.Set<HinhThucLoaiLop>().AsNoTracking()
            .OrderBy(h => h.Id).ToListAsync();
        ViewBag.DanhSachHinhThucLoaiLop = hinhThucs.Select(h => new SelectListItem
        {
            Value = h.Id.ToString(),
            Text = $"{h.HinhThuc} - {h.Loai} - Suc chua {h.SucChua}"
        }).ToList();

        // Danh muc tu database, khong ghi cung RW/LS/MATH/VERBAL.
        ViewBag.DanhSachKyNang = await _db.Set<KyNang>().AsNoTracking()
            .OrderBy(k => k.ChuongTrinhId).ThenBy(k => k.ThuTu)
            .ThenBy(k => k.Id).ToListAsync();

        DateOnly homNay = HomNayVietNam();
        var dangDay = await _db.Set<GiangVien>().AsNoTracking()
            .Where(g => !g.NgayNgungDay.HasValue || g.NgayNgungDay.Value > homNay)
            .OrderBy(g => g.HoTen).ToListAsync();
        ViewBag.DanhSachGiaoVienTheoKyNang = dangDay
            .Where(g => g.Loai == LoaiGiangVien.Teacher && g.KyNangId.HasValue)
            .ToList();
        // TA la assistant, ho so Khong co KyNangId; phan cong van co KyNangId.
        ViewBag.DanhSachTroGiang = dangDay
            .Where(g => g.Loai == LoaiGiangVien.Assistant)
            .Select(g => new SelectListItem
            {
                Value = g.Id.ToString(), Text = $"{g.HoTen} (ID {g.Id})"
            }).ToList();
    }

    private async Task<IActionResult> TraVeFormAsync(TaoLopHocViewModel model)
    {
        await NapDanhMucAsync();
        return View("TaoMoi", model);
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        if (await LayStaffAsync() == null) return Forbid();
        var ds = await _db.Set<LopHoc>().AsNoTracking()
            .Include(l => l.TrinhDo).ThenInclude(t => t.ChuongTrinh)
            .Include(l => l.HinhThucLoaiLop)
            .OrderByDescending(l => l.NgayBatDau)
            .ThenByDescending(l => l.Id).ToListAsync();
        return View(ds);
    }

    [HttpGet]
    public async Task<IActionResult> TaoMoi(long? hocVienId)
    {
        if (await LayStaffAsync() == null) return Forbid();
        // Chỉ mang theo ngữ cảnh quay lại P1, không tự xếp học viên.
        ViewBag.P1HocVienId = hocVienId is > 0 ? hocVienId : null;
        return await TraVeFormAsync(new TaoLopHocViewModel
        {
            NgayBatDau = HomNayVietNam(),
            DanhSachCaHoc = new List<CaHocTaoLopViewModel>()
        });
    }

    private static byte LayThu(DateOnly ngay) =>
        ngay.DayOfWeek == DayOfWeek.Sunday ? (byte)8 :
            (byte)((int)ngay.DayOfWeek + 1);

    private static List<BuoiDuKien> SinhLich(
        DateOnly ngayBatDau, CaNhap ca, int soBuoi)
    {
        var ngay = ngayBatDau;
        while (LayThu(ngay) != ca.Thu) ngay = ngay.AddDays(1);
        var ketQua = new List<BuoiDuKien>(soBuoi);
        for (int i = 1; i <= soBuoi; i++)
        {
            ketQua.Add(new BuoiDuKien(ca.KyNangId, ngay,
                ca.BatDau, ca.KetThuc, i));
            ngay = ngay.AddDays(7);
        }
        return ketQua;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TaoMoi(
        TaoLopHocViewModel model, bool xacNhanNgoaiLichRanh = false,
        long? hocVienId = null)
    {
        var staff = await LayStaffAsync();
        if (staff == null) return Forbid();
        ViewBag.P1HocVienId = hocVienId is > 0 ? hocVienId : null;

        model.MaLop = (model.MaLop ?? string.Empty).Trim();
        model.DanhSachCaHoc ??= new List<CaHocTaoLopViewModel>();
        ViewBag.XacNhanNgoaiLichRanh = xacNhanNgoaiLichRanh;
        ModelState.Clear();
        TryValidateModel(model);

        if (model.MaLop.Length > 20)
            ModelState.AddModelError(nameof(model.MaLop), "Mã lớp tối đa 20 ký tự.");
        if (model.DanhSachCaHoc.Count == 0)
            ModelState.AddModelError(nameof(model.DanhSachCaHoc),
                "Phải chọn chương trình và thiết lập ca cho mọi kỹ năng.");

        var cacCa = new List<CaNhap>();
        for (int i = 0; i < model.DanhSachCaHoc.Count; i++)
        {
            var ca = model.DanhSachCaHoc[i];
            if (ca == null || !ca.KyNangId.HasValue || ca.KyNangId <= 0 ||
                !ca.GiangVienId.HasValue || ca.GiangVienId <= 0 ||
                !ca.Thu.HasValue || ca.Thu < 2 || ca.Thu > 8 ||
                !ca.GioBatDau.HasValue || !ca.GioKetThuc.HasValue ||
                ca.GioKetThuc <= ca.GioBatDau)
            {
                ModelState.AddModelError($"DanhSachCaHoc[{i}]",
                    "Ca cần có kỹ năng, GV, thứ và giờ hợp lệ.");
                continue;
            }
            if (ca.TroGiangId.HasValue && ca.TroGiangId <= 0)
            {
                ModelState.AddModelError($"DanhSachCaHoc[{i}].TroGiangId",
                    "Trợ giảng không hợp lệ.");
                continue;
            }
            if (ca.TroGiangId == ca.GiangVienId)
            {
                ModelState.AddModelError($"DanhSachCaHoc[{i}].TroGiangId",
                    "Không chọn cùng một người làm GV và TA.");
                continue;
            }
            cacCa.Add(new CaNhap(ca.KyNangId.Value, ca.GiangVienId.Value,
                ca.TroGiangId, ca.Thu.Value,
                ca.GioBatDau.Value, ca.GioKetThuc.Value));
        }

        // Khong cho cac ca cung thu chong gio.
        foreach (var nhom in cacCa.GroupBy(c => c.Thu))
        {
            var cacCaThu = nhom.OrderBy(c => c.BatDau).ToList();
            for (int i = 1; i < cacCaThu.Count; i++)
                if (cacCaThu[i].BatDau < cacCaThu[i - 1].KetThuc)
                    ModelState.AddModelError(nameof(model.DanhSachCaHoc),
                        "Hai ca cùng thứ không được chồng giờ.");
        }
        if (model.NgayBatDau.HasValue)
        {
            string? loiNgay = _p6Time.KiemTraTaoLop(model.NgayBatDau.Value, null);
            if (loiNgay != null)
                ModelState.AddModelError(nameof(model.NgayBatDau), loiNgay);
        }
        if (!ModelState.IsValid) return await TraVeFormAsync(model);

        try
        {
            await using var giaoDich = await _db.Database
                .BeginTransactionAsync(IsolationLevel.Serializable);

            // Serialize all UC3 create operations, including cross-class staff conflicts.
            // Other writers that assign staff must use compatible resource locking.
            await _db.Database.ExecuteSqlRawAsync(@"
                DECLARE @lockResult int;
                EXEC @lockResult = sys.sp_getapplock
                    @Resource = N'AmericanStudy_UC3_TaoLop',
                    @LockMode = N'Exclusive',
                    @LockOwner = N'Transaction',
                    @LockTimeout = 10000;
                IF @lockResult < 0
                    THROW 51126, N'Khong lay duoc khoa tao lop; thu lai.', 1;");

            if (await _db.Set<LopHoc>().AnyAsync(l => l.MaLop == model.MaLop))
            {
                ModelState.AddModelError(nameof(model.MaLop), "Mã lớp đã tồn tại.");
                return await TraVeFormAsync(model);
            }

            var trinhDo = await _db.Set<TrinhDo>()
                .FirstOrDefaultAsync(t => t.Id == model.TrinhDoId);
            var hinhThuc = await _db.Set<HinhThucLoaiLop>()
                .FirstOrDefaultAsync(h => h.Id == model.HinhThucLoaiLopId);
            if (trinhDo == null || hinhThuc == null ||
                trinhDo.ChuongTrinhId != model.ChuongTrinhId)
            {
                ModelState.AddModelError(string.Empty,
                    "Trình độ, chương trình hoặc hình thức/loại lớp không hợp lệ.");
                return await TraVeFormAsync(model);
            }
            if (trinhDo.SoBuoiChuan <= 0)
            {
                ModelState.AddModelError(nameof(model.TrinhDoId),
                    "Số buổi chuẩn phải lớn hơn 0.");
                return await TraVeFormAsync(model);
            }

            var kyNangs = await _db.Set<KyNang>().AsNoTracking()
                .Where(k => k.ChuongTrinhId == trinhDo.ChuongTrinhId)
                .OrderBy(k => k.ThuTu).ThenBy(k => k.Id).ToListAsync();
            var idKyNang = kyNangs.Select(k => k.Id).ToHashSet();
            if (kyNangs.Count == 0 || cacCa.Count != kyNangs.Count ||
                cacCa.Select(c => c.KyNangId).Distinct().Count() != kyNangs.Count ||
                cacCa.Any(c => !idKyNang.Contains(c.KyNangId)))
            {
                ModelState.AddModelError(nameof(model.DanhSachCaHoc),
                    "Mỗi kỹ năng của chương trình phải có đúng một ca, không thừa/thiếu/trùng (K29).");
                return await TraVeFormAsync(model);
            }

            int soBuoi = trinhDo.SoBuoiChuan;
            var ngayBatDau = model.NgayBatDau!.Value;
            var lich = cacCa.SelectMany(c => SinhLich(ngayBatDau, c, soBuoi))
                .OrderBy(b => b.Ngay).ThenBy(b => b.BatDau).ToList();
            // P6 time guard inside SERIALIZABLE transaction, after real schedule generation.
            // Protects crafted POSTs, past dates and same-day sessions that already started.
            DateTime buoiDauTienVn = lich.Min(b => b.Ngay.ToDateTime(b.BatDau));
            string? loiLich = _p6Time.KiemTraTaoLop(ngayBatDau, buoiDauTienVn);
            if (loiLich != null)
            {
                ModelState.AddModelError(nameof(model.NgayBatDau), loiLich);
                return await TraVeFormAsync(model);
            }
            var ngayCuoi = lich.Max(b => b.Ngay);
            var ngayCuoiTheoKyNang = lich.GroupBy(b => b.KyNangId)
                .ToDictionary(g => g.Key, g => g.Max(b => b.Ngay));

            var idsGv = cacCa.Select(c => c.GiangVienId).Distinct().ToList();
            var idsTa = cacCa.Where(c => c.TroGiangId.HasValue)
                .Select(c => c.TroGiangId!.Value).Distinct().ToList();
            var allIds = idsGv.Concat(idsTa).Distinct().OrderBy(id => id).ToList();
            var nhanSu = await _db.Set<GiangVien>().AsNoTracking()
                .Where(g => allIds.Contains(g.Id)).ToListAsync();
            var nhanSuTheoId = nhanSu.ToDictionary(g => g.Id);

            foreach (var ca in cacCa)
            {
                if (!nhanSuTheoId.TryGetValue(ca.GiangVienId, out var gv) ||
                    gv.Loai != LoaiGiangVien.Teacher || gv.KyNangId != ca.KyNangId ||
                    (gv.NgayNgungDay.HasValue &&
                     gv.NgayNgungDay <= ngayCuoiTheoKyNang[ca.KyNangId]))
                {
                    ModelState.AddModelError(nameof(model.DanhSachCaHoc),
                        $"GV của kỹ năng {ca.KyNangId} không đúng chuyên môn hoặc đã ngừng dạy trước khi kết thúc lịch.");
                    return await TraVeFormAsync(model);
                }
                if (ca.TroGiangId.HasValue &&
                    (!nhanSuTheoId.TryGetValue(ca.TroGiangId.Value, out var ta) ||
                     ta.Loai != LoaiGiangVien.Assistant || ta.KyNangId.HasValue ||
                     (ta.NgayNgungDay.HasValue &&
                      ta.NgayNgungDay <= ngayCuoiTheoKyNang[ca.KyNangId])))
                {
                    ModelState.AddModelError(nameof(model.DanhSachCaHoc),
                        "TA không hợp lệ hoặc ngừng dạy trước khi kết thúc lịch.");
                    return await TraVeFormAsync(model);
                }
            }

            // BR24: day du bai 1..soBuoi theo TUNG ky nang cho B/I.
            var baiTheoKyNangVaSo = new Dictionary<(long, int), long>();
            if (!trinhDo.LaTrinhDoCuoi)
            {
                var baiHocs = await _db.Set<BaiHoc>().AsNoTracking()
                    .Where(b => b.TrinhDoId == trinhDo.Id).ToListAsync();
                foreach (var kyNang in kyNangs)
                {
                    var baiCuaKyNang = baiHocs.Where(b => b.KyNangId == kyNang.Id)
                        .ToList();
                    if (baiCuaKyNang.Count != soBuoi ||
                        Enumerable.Range(1, soBuoi).Any(i =>
                            baiCuaKyNang.Count(b => b.SoThuTu == i) != 1))
                    {
                        ModelState.AddModelError(nameof(model.TrinhDoId),
                            $"Chưa đủ {soBuoi} bài cho kỹ năng {kyNang.TenKyNang} của trình độ (BR24/D17).");
                        return await TraVeFormAsync(model);
                    }
                    foreach (var bai in baiCuaKyNang)
                        baiTheoKyNangVaSo[(kyNang.Id, (int)bai.SoThuTu)] = bai.Id;
                }
            }

            // Ngoai lich ranh: canh bao + yeu cau xac nhan, khong tu bo qua.
            var lichRanh = await _db.Set<LichRanhGiangVien>().AsNoTracking()
                .Where(r => allIds.Contains(r.GiangVienId)).ToListAsync();
            var canhBao = new List<string>();
            foreach (var ca in cacCa)
            {
                var caNhanSu = new List<long> { ca.GiangVienId };
                if (ca.TroGiangId.HasValue) caNhanSu.Add(ca.TroGiangId.Value);
                foreach (var id in caNhanSu)
                {
                    bool khop = lichRanh.Any(r => r.GiangVienId == id &&
                        r.Thu == ca.Thu && r.GioBatDau <= ca.BatDau &&
                        r.GioKetThuc >= ca.KetThuc);
                    if (!khop)
                        canhBao.Add($"{nhanSuTheoId[id].HoTen}: thứ {ca.Thu}, " +
                            $"{ca.BatDau:HH:mm}-{ca.KetThuc:HH:mm} ngoài lịch rảnh.");
                }
            }
            if (canhBao.Count > 0 && !xacNhanNgoaiLichRanh)
            {
                ViewBag.CanhBaoLichRanh = canhBao;
                ModelState.AddModelError(string.Empty,
                    "Có ca ngoài lịch rảnh; cần kiểm tra và xác nhận trước khi tạo lớp.");
                return await TraVeFormAsync(model);
            }

            // Trung lich THUC TE cua nguoi day/hoc tro tren moi buoi, qua ca goc.
            var buoiCu = await _db.Set<BuoiHoc>().AsNoTracking()
                .Include(b => b.CaGoc)
                .Where(b => b.Ngay >= ngayBatDau && b.Ngay <= ngayCuoi &&
                            b.TrangThai != TrangThaiBuoiHoc.Cancelled)
                .ToListAsync();
            var lopIds = buoiCu.Select(b => b.CaGoc.LopHocId).Distinct().ToList();
            var phanCongCu = await _db.Set<PhanCongGiangDay>().AsNoTracking()
                .Where(p => lopIds.Contains(p.LopHocId)).ToListAsync();

            foreach (var buoi in lich)
            {
                var caMoi = cacCa.Single(c => c.KyNangId == buoi.KyNangId);
                foreach (var cu in buoiCu.Where(c => c.Ngay == buoi.Ngay &&
                    buoi.BatDau < c.GioKetThuc && c.GioBatDau < buoi.KetThuc))
                {
                    long lopIdCu = cu.CaGoc.LopHocId;
                    long kyNangIdCu = cu.CaGoc.KyNangId;
                    long? gvThucTe = cu.GvDayThayId ?? phanCongCu
                        .Where(p => p.LopHocId == lopIdCu &&
                            p.KyNangId == kyNangIdCu && p.VaiTro == "teacher" &&
                            p.NgayBatDau <= cu.Ngay &&
                            (!p.NgayKetThuc.HasValue || p.NgayKetThuc >= cu.Ngay))
                        .OrderByDescending(p => p.NgayBatDau)
                        .Select(p => (long?)p.GiangVienId).FirstOrDefault();
                    long? taThucTe = cu.TaDayThayId ?? phanCongCu
                        .Where(p => p.LopHocId == lopIdCu &&
                            p.KyNangId == kyNangIdCu && p.VaiTro == "assistant" &&
                            p.NgayBatDau <= cu.Ngay &&
                            (!p.NgayKetThuc.HasValue || p.NgayKetThuc >= cu.Ngay))
                        .OrderByDescending(p => p.NgayBatDau)
                        .Select(p => (long?)p.GiangVienId).FirstOrDefault();
                    if (gvThucTe == caMoi.GiangVienId || taThucTe == caMoi.GiangVienId ||
                        (caMoi.TroGiangId.HasValue &&
                         (gvThucTe == caMoi.TroGiangId || taThucTe == caMoi.TroGiangId)))
                    {
                        ModelState.AddModelError(nameof(model.DanhSachCaHoc),
                            $"Trùng lịch dạy với lớp ID {lopIdCu} ngày {buoi.Ngay:dd/MM/yyyy}, " +
                            $"{buoi.BatDau:HH:mm}-{buoi.KetThuc:HH:mm}.");
                        return await TraVeFormAsync(model);
                    }
                }
            }

            // Revalidate just before creating rows; real-time requests may cross midnight
            // while staff/conflict/lesson checks are being evaluated.
            string? loiTruocLuu = _p6Time.KiemTraTaoLop(ngayBatDau, buoiDauTienVn);
            if (loiTruocLuu != null)
            {
                ModelState.AddModelError(nameof(model.NgayBatDau), loiTruocLuu);
                return await TraVeFormAsync(model);
            }

            DateTime utc = _testClock.BusinessNowUtc;
            var lop = new LopHoc
            {
                MaLop = model.MaLop,
                TrinhDoId = trinhDo.Id,
                HinhThucLoaiLopId = hinhThuc.Id,
                NgayBatDau = ngayBatDau,
                TrangThai = TrangThaiLopHoc.Active,
                NgayXacNhanLenTrinhDo = null,
                CreatedAt = utc, UpdatedAt = utc
            };
            _db.Set<LopHoc>().Add(lop);
            await _db.SaveChangesAsync();

            var caDaTao = cacCa.Select(c => new CaHoc
            {
                LopHocId = lop.Id, KyNangId = c.KyNangId,
                Thu = c.Thu, GioBatDau = c.BatDau, GioKetThuc = c.KetThuc,
                CreatedAt = utc, UpdatedAt = utc
            }).ToList();
            _db.Set<CaHoc>().AddRange(caDaTao);
            await _db.SaveChangesAsync();
            var caTheoKyNang = caDaTao.ToDictionary(c => c.KyNangId);

            foreach (var ca in cacCa)
            {
                _db.Set<PhanCongGiangDay>().Add(new PhanCongGiangDay
                {
                    LopHocId = lop.Id, KyNangId = ca.KyNangId,
                    GiangVienId = ca.GiangVienId, VaiTro = "teacher",
                    NgayBatDau = ngayBatDau, CreatedAt = utc, UpdatedAt = utc
                });
                if (ca.TroGiangId.HasValue)
                    _db.Set<PhanCongGiangDay>().Add(new PhanCongGiangDay
                    {
                        LopHocId = lop.Id, KyNangId = ca.KyNangId,
                        GiangVienId = ca.TroGiangId.Value, VaiTro = "assistant",
                        NgayBatDau = ngayBatDau, CreatedAt = utc, UpdatedAt = utc
                    });
            }

            foreach (var buoi in lich)
                _db.Set<BuoiHoc>().Add(new BuoiHoc
                {
                    CaHocId = caTheoKyNang[buoi.KyNangId].Id,
                    BaiHocId = trinhDo.LaTrinhDoCuoi ? null :
                        baiTheoKyNangVaSo[(buoi.KyNangId, buoi.SoThuTu)],
                    PhongHocId = null, GvDayThayId = null, TaDayThayId = null,
                    Ngay = buoi.Ngay, GioBatDau = buoi.BatDau,
                    GioKetThuc = buoi.KetThuc,
                    LoaiBuoi = LoaiBuoiHoc.Regular,
                    TrangThai = TrangThaiBuoiHoc.Pending,
                    HocOnlineThay = false, CreatedAt = utc, UpdatedAt = utc
                });
            await _db.SaveChangesAsync();

            string chiTiet = JsonSerializer.Serialize(new
            {
                lopHocId = lop.Id, maLop = lop.MaLop,
                trinhDoId = trinhDo.Id, hinhThucLoaiLopId = hinhThuc.Id,
                ngayBatDau = ngayBatDau.ToString("yyyy-MM-dd"),
                phanCongTheoKyNang = cacCa.Select(c => new
                {
                    c.KyNangId, c.GiangVienId, c.TroGiangId
                }).ToList(),
                soCaHoc = cacCa.Count, soBuoiHoc = lich.Count,
                daXacNhanNgoaiLichRanh = xacNhanNgoaiLichRanh,
                soCanhBaoLichRanh = canhBao.Count
            });
            string hanhDong = "tao_lop_hoc";
            string doiTuong = "lop_hoc";
            string maDoiTuong = lop.Id.ToString();
            await TimeTestDirectSqlAudit.GhiAsync(
                _db,
                _testClock,
                staff.Id,
                hanhDong,
                doiTuong,
                maDoiTuong,
                chiTiet);

            await giaoDich.CommitAsync();
            if (hocVienId is > 0)
            {
                TempData["P1Ok"] = $"Đã tạo lớp {lop.MaLop} với {lich.Count} buổi. " +
                    "Hãy tìm và xếp học viên qua P1 nếu đủ điều kiện.";
                return RedirectToAction("TimLop", "P1", new { hocVienId = hocVienId.Value });
            }
            TempData["ThongBao"] = $"Đã tạo lớp {lop.MaLop}: " +
                $"{cacCa.Count} ca, {lich.Count} buổi (mỗi kỹ năng {soBuoi} buổi).";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi tạo lớp {MaLop}", model.MaLop);
            ModelState.AddModelError(string.Empty,
                "Không thể tạo lớp; dữ liệu chưa được lưu thành công.");
            return await TraVeFormAsync(model);
        }
    }
}
