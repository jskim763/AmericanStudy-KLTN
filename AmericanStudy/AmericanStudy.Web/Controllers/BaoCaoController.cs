using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Claims;
using System.Text;
using AmericanStudy.Web.Data;
using AmericanStudy.Web.Models.Entities;
using AmericanStudy.Web.Services;
using AmericanStudy.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AmericanStudy.Web.Controllers;

// UC6 v1.2: staff/head view-only reports; CSV is derived from SAME server-side tab.
// No writes. Deep links to operational controllers keep the destination's own auth.
[Authorize(Roles = "staff,head")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class BaoCaoController : Controller
{
    private readonly Uc6BaoCaoService _report;
    private readonly AmericanStudyDbContext _db;
    public BaoCaoController(Uc6BaoCaoService report, AmericanStudyDbContext db)
    {
        _report = report;
        _db = db;
    }

    [HttpGet]
    public IActionResult Index() => RedirectToAction(nameof(VanHanh));

    private async Task<List<Uc6DanhMucLocVm>> LayNhanVienDaoTaoAsync()
    {
        // Include all accounts currently bearing staff role, even if locked:
        // historical students may still be assigned to them. No client-supplied
        // account ID is trusted unless present in this server-side list.
        return await (from user in _db.Users.AsNoTracking()
                      join userRole in _db.UserRoles.AsNoTracking() on user.Id equals userRole.UserId
                      join role in _db.Roles.AsNoTracking() on userRole.RoleId equals role.Id
                      where role.Name == "staff"
                      orderby user.UserName, user.Id
                      select new Uc6DanhMucLocVm
                      {
                          Id = user.Id,
                          Ten = user.UserName ?? "NVĐT"
                      }).ToListAsync();
    }

    // The old UC6 service accepts ChiCuaToi + NguoiDangXemId as its owner
    // selection. Map the independent UI controls to that existing service filter
    // WITHOUT changing the UC2/P4/UC5 calculations or trusting a user ID in URL.
    private async Task<(bool HopLe, bool ChiCuaToiUi, List<Uc6DanhMucLocVm> DanhSach)>
        NapPhamViHocVienAsync(Uc6BoLocVm filter)
    {
        filter.NguoiDangXemId = null;
        var danhSach = await LayNhanVienDaoTaoAsync();
        if (filter.NguoiPhuTrachId.HasValue &&
            !danhSach.Any(x => x.Id == filter.NguoiPhuTrachId.Value))
            return (false, false, danhSach);

        var laStaff = User.IsInRole("staff");
        // No BoLocDaGui = first visit: automatically select "my students".
        // An explicit unchecked checkbox is carried via BoLocDaGui=true.
        var chiCuaToiUi = laStaff && (!filter.BoLocDaGui || filter.ChiCuaToi);
        filter.ChiCuaToi = chiCuaToiUi;
        if (chiCuaToiUi)
        {
            if (!long.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) || id <= 0)
                return (false, false, danhSach);
            filter.NguoiDangXemId = id;
            // "Mine" takes priority; keep the dropdown reflecting the actual scope.
            filter.NguoiPhuTrachId = null;
        }
        else if (filter.NguoiPhuTrachId.HasValue)
        {
            // This internal compatibility switch filters by the selected
            // verified staff account, including when the viewer is head.
            filter.ChiCuaToi = true;
            filter.NguoiDangXemId = filter.NguoiPhuTrachId.Value;
        }
        return (true, chiCuaToiUi, danhSach);
    }

    private static void BoQuaPhamViHocVien(Uc6BoLocVm filter)
    {
        // FR36 is class/teacher/room-based and has no student-owner filter.
        filter.NguoiDangXemId = null;
        filter.NguoiPhuTrachId = null;
        filter.ChiCuaToi = false;
    }

    [HttpGet]
    public async Task<IActionResult> VanHanh([FromQuery] Uc6BoLocVm filter)
    {
        var scope = await NapPhamViHocVienAsync(filter);
        if (!scope.HopLe) return BadRequest("NVĐT phụ trách không hợp lệ.");
        var vm = await _report.VanHanhV12Async(filter);
        await GanLienHeNeuLaNvAsync(vm);
        // Restore the visible checkbox state after the service read. Otherwise
        // selecting another staff account accidentally ticks "my students".
        filter.ChiCuaToi = scope.ChiCuaToiUi;
        vm.NhanVienPhuTrachs = scope.DanhSach;
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> TienDo([FromQuery] Uc6BoLocVm filter)
    {
        var scope = await NapPhamViHocVienAsync(filter);
        if (!scope.HopLe) return BadRequest("NVĐT phụ trách không hợp lệ.");
        var vm = await _report.TienDoV12Async(filter);
        filter.ChiCuaToi = scope.ChiCuaToiUi;
        vm.NhanVienPhuTrachs = scope.DanhSach;
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> NguonLuc([FromQuery] Uc6BoLocVm filter)
    {
        BoQuaPhamViHocVien(filter);
        return View(await _report.NguonLucV12Async(filter));
    }

    // G2: contacts belong only on the operational staff screen / staff export.
    // A head request NEVER gets the private phone values attached to its VM.
    private async Task GanLienHeNeuLaNvAsync(Uc6VanHanhV12Vm report)
    {
        if (!User.IsInRole("staff") ||
            report.Nhom is not ("so_du" or "nghi_hoc")) return;
        var ids = report.Dong.Select(x => x.HocVienId).Distinct().ToArray();
        var list = await _db.HocViens.AsNoTracking()
            .Where(x => ids.Contains(x.Id))
            .Select(x => new { x.Id, x.SdtPhuHuynh, x.SoDienThoai })
            .ToListAsync();
        var byId = list.ToDictionary(x => x.Id);
        foreach (var row in report.Dong)
        {
            if (!byId.TryGetValue(row.HocVienId, out var hv)) continue;
            if (!string.IsNullOrWhiteSpace(hv.SdtPhuHuynh))
            {
                row.NhanLienHe = "SĐT phụ huynh";
                row.SoLienHe = hv.SdtPhuHuynh;
            }
            else if (!string.IsNullOrWhiteSpace(hv.SoDienThoai))
            {
                row.NhanLienHe = "SĐT học viên";
                row.SoLienHe = hv.SoDienThoai;
            }
        }
    }

    // Protect against Excel formula injection, including leading whitespace.
    private static string CsvCell(string? text)
    {
        text ??= "";
        var first = text.TrimStart(' ', '\t', '\r', '\n');
        if ((first.Length > 0 && "=+-@".Contains(first[0])) ||
            (text.Length > 0 && (text[0] == '\t' || text[0] == '\r' || text[0] == '\n')))
            text = "'" + text;
        text = text.Replace("\0", "");
        return "\"" + text.Replace("\"", "\"\"") + "\"";
    }
    private static FileContentResult TaoCsv(string name, string[] head, IEnumerable<string[]> rows)
    {
        var data = new StringBuilder();
        data.AppendLine(string.Join(",", head.Select(CsvCell)));
        foreach (var row in rows) data.AppendLine(string.Join(",", row.Select(CsvCell)));
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(data.ToString())).ToArray();
        return new FileContentResult(bytes, "text/csv; charset=utf-8") { FileDownloadName = name };
    }
    private static string N(int value) => value.ToString(CultureInfo.InvariantCulture);
    private static string P(decimal? value) => value.HasValue
        ? value.Value.ToString("0.#", CultureInfo.InvariantCulture) + "%" : "—";
    private static string Date(DateTime? value) => value.HasValue
        ? value.Value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) : "—";
    private static string Code(string? s) => string.IsNullOrWhiteSpace(s) ? "—" : s;
    // A head export must not advertise an operational route that will return 403.
    private string DuongDanXuLyCsv(string route) => User.IsInRole("staff") ? route : "NVĐT xử lý";

    [HttpGet]
    public async Task<IActionResult> CsvVanHanh([FromQuery] Uc6BoLocVm filter)
    {
        var scope = await NapPhamViHocVienAsync(filter);
        if (!scope.HopLe) return BadRequest("NVĐT phụ trách không hợp lệ.");
        var vm = await _report.VanHanhV12Async(filter);
        if (vm.Bang.Loi != null) return BadRequest(vm.Bang.Loi);
        await GanLienHeNeuLaNvAsync(vm);
        var rows = vm.Nhom == "nghi_hoc"
            ? vm.Dong.OrderByDescending(x => x.TuoiCanhBaoNghi ?? -1).ThenBy(x => x.MaHocVien).ToList()
            : vm.Nhom == "so_du"
                ? vm.Dong.OrderByDescending(x => x.SoDu < 0).ThenByDescending(x => x.TuoiCanhBaoSoDu ?? -1).ThenBy(x => x.MaHocVien).ToList()
                : vm.Dong;
        var name = $"UC6_FR34_{vm.Nhom}_{vm.Bang.HomNayNghiepVu:yyyyMMdd}.csv";
        return vm.Nhom switch
        {
            "so_du" when User.IsInRole("staff") => TaoCsv(name,
                new[] { "Học viên", "NVĐT phụ trách", "Hợp đồng", "Số dư", "Liên hệ", "Tuổi cảnh báo (ngày)", "Xử lý tại" },
                rows.Select(x => new[] { x.MaHocVien + " · " + x.HoTen, x.NguoiPhuTrach, x.MaHopDong,
                    x.SoDu?.ToString() ?? "—", (x.NhanLienHe ?? "Chưa có SĐT") + ": " + (x.SoLienHe ?? "—"),
                    x.TuoiCanhBaoSoDu?.ToString() ?? "—", DuongDanXuLyCsv($"/SoBuoi/ChiTiet/{x.HocVienId}") })),
            "nghi_hoc" when User.IsInRole("staff") => TaoCsv(name,
                new[] { "Học viên", "Lớp", "Cảnh báo", "Liên hệ", "Tuổi cảnh báo (ngày)", "NVĐT phụ trách", "Xử lý tại" },
                rows.Select(x => new[] { x.MaHocVien + " · " + x.HoTen, x.LopHienTai,
                    "Từ 3 buổi (cảnh báo UC5)", (x.NhanLienHe ?? "Chưa có SĐT") + ": " + (x.SoLienHe ?? "—"),
                    x.TuoiCanhBaoNghi?.ToString() ?? "—", x.NguoiPhuTrach,
                    DuongDanXuLyCsv("/CanhBao?tuKhoa=" + Uri.EscapeDataString(x.MaHocVien) + "&loai=absence&trangThai=open") })),
            "so_du" => TaoCsv(name,
                new[] { "Học viên", "NVĐT phụ trách", "Hợp đồng", "Số dư", "Cảnh báo số dư mở từ", "Tuổi (ngày)", "Xử lý tại" },
                rows.Select(x => new[] { x.MaHocVien + " · " + x.HoTen, x.NguoiPhuTrach, x.MaHopDong,
                    x.SoDu?.ToString() ?? "—", Date(x.NgayCanhBaoSoDu), x.TuoiCanhBaoSoDu?.ToString() ?? "—", DuongDanXuLyCsv($"/SoBuoi/ChiTiet/{x.HocVienId}") })),
            "nghi_hoc" => TaoCsv(name,
                new[] { "Học viên", "Lớp", "Nghỉ liên tiếp", "Cảnh báo từ", "Tuổi (ngày)", "NVĐT phụ trách", "Xử lý tại" },
                rows.Select(x => new[] { x.MaHocVien + " · " + x.HoTen, x.LopHienTai,
                    "Từ 3 buổi (cảnh báo UC5)", Date(x.NgayCanhBaoNghi), x.TuoiCanhBaoNghi?.ToString() ?? "—", x.NguoiPhuTrach,
                    DuongDanXuLyCsv("/CanhBao?tuKhoa=" + Uri.EscapeDataString(x.MaHocVien) + "&loai=absence&trangThai=open") })),
            "hoc_bu" => TaoCsv(name,
                new[] { "Học viên", "Lớp tính tiến độ", "Số bài cần bù", "Bài cần bù", "Xử lý tại" },
                rows.Select(x => new[] { x.MaHocVien + " · " + x.HoTen, x.LopDoiChieu, N(x.SoBaiThieu),
                    x.ChiTietBaiCanBu, DuongDanXuLyCsv($"/P4/TienDoHocVien?lopHocId={x.LopDoiChieuId}&hocVienId={x.HocVienId}") })),
            "chua_lop" => TaoCsv(name,
                new[] { "Học viên", "Chương trình", "Trình độ", "Hợp đồng hiện hành", "Xử lý tại" },
                rows.Select(x => new[] { x.MaHocVien + " · " + x.HoTen, x.ChuongTrinh,
                    x.TrinhDo, x.MaHopDong, DuongDanXuLyCsv($"/P1/TimLop?hocVienId={x.HocVienId}") })),
            _ => TaoCsv(name,
                new[] { "Học viên", "NVĐT phụ trách", "Trạng thái", "Số dư", "Cảnh báo nghỉ mở",
                    "Bài cần bù", "Chưa có lớp" },
                rows.Select(x => new[] { x.MaHocVien + " · " + x.HoTen, x.NguoiPhuTrach,
                    Uc6Nhan.HocVien(x.TrangThaiHocVien), x.SoDu?.ToString() ?? "—", N(x.CanhBaoNghiMo),
                    x.CoDuLieuTienDoP4 ? N(x.SoBaiThieu) : "—", x.ChuaCoLop ? "Có" : "Không" }))
        };
    }

    [HttpGet]
    public async Task<IActionResult> CsvTienDo([FromQuery] Uc6BoLocVm filter)
    {
        var scope = await NapPhamViHocVienAsync(filter);
        if (!scope.HopLe) return BadRequest("NVĐT phụ trách không hợp lệ.");
        var vm = await _report.TienDoV12Async(filter);
        if (vm.Bang.Loi != null) return BadRequest(vm.Bang.Loi);
        var name = $"UC6_FR35_{vm.Nhom}_{vm.Bang.HomNayNghiepVu:yyyyMMdd}.csv";
        if (vm.Nhom == "tong_hop")
            return TaoCsv(name,
                new[] { "Chương trình", "Trình độ", "Lớp", "Học viên", "Đủ điều kiện",
                    "Tỷ lệ hoàn thành", "Chuyên cần trung bình kỳ" },
                vm.TongHops.Select(x => new[] { x.ChuongTrinh, x.TrinhDo, x.MaLop,
                    N(x.SoHocVien), x.SoDuDieuKien?.ToString() ?? "—", P(x.TyLeHoanThanh),
                    P(x.ChuyenCanTrungBinh) }));
        if (vm.Nhom == "advanced")
            return TaoCsv(name,
                new[] { "Học viên", "Lớp", "Trình độ", "Có mặt hợp lệ tích lũy P4", "Chuyên cần kỳ",
                    "Điểm đầu vào", "Điểm cuối khóa" },
                vm.DangXem.Select(x => new[] { x.MaHocVien + " · " + x.HoTen, x.MaLop,
                    x.TrinhDo, x.KhongCoDuLieuP4 ? "—" : N(x.LuotCoMatHopLe),
                    P(x.ChuyenCan), x.DiemDauVao, x.DiemCuoiKhoa }));
        return TaoCsv(name,
            new[] { "Học viên", "Lớp", "Trình độ", "Kỹ năng 1", "Kỹ năng 2",
                "Đủ điều kiện", "Chuyên cần kỳ", "Đánh giá đầu vào / cuối khóa" },
            vm.DangXem.Select(x => new[] { x.MaHocVien + " · " + x.HoTen, x.MaLop,
                x.TrinhDo,
                x.KhongCoDuLieuP4 ? "— / xem P4" : string.Join("; ", x.KyNangs.Take(1)
                    .Select(k => k.KyNang + ": " + N(k.LuotCoMatHopLe) + "/15")),
                x.KhongCoDuLieuP4 ? "—" : string.Join("; ", x.KyNangs.Skip(1)
                    .Select(k => k.KyNang + ": " + N(k.LuotCoMatHopLe) + "/15")),
                x.KhongCoDuLieuP4 ? "—" : x.Du15MoiKyNang ? "Có" : "Chưa",
                P(x.ChuyenCan), x.DiemDauVao + " / " + x.DiemCuoiKhoa }));
    }

    [HttpGet]
    public async Task<IActionResult> CsvNguonLuc([FromQuery] Uc6BoLocVm filter)
    {
        BoQuaPhamViHocVien(filter);
        var vm = await _report.NguonLucV12Async(filter);
        if (vm.Bang.Loi != null) return BadRequest(vm.Bang.Loi);
        var name = $"UC6_FR36_{vm.Nhom}_{vm.Bang.HomNayNghiepVu:yyyyMMdd}.csv";
        if (vm.Nhom == "gv")
            return TaoCsv(name,
                new[] { "Người dạy", "Vai trò", "Kỹ năng", "Lớp hiện tại", "Học viên",
                    "Tải dạy theo tuần", "Dạy thay", "Buổi hủy" },
                vm.GiangViens.Select(x => new[] { x.Ten,
                    x.Loai == LoaiGiangVien.Teacher ? "GV" : "TA", x.KyNang,
                    N(x.SoLop), N(x.SoHocVien),
                    string.Join("; ", vm.Tuans.Select(w => $"{w:dd/MM}: {x.SoBuoiTheoTuan.GetValueOrDefault(w)}")),
                    N(x.SoBuoiDayThay), N(x.SoBuoiHuy) }));
        if (vm.Nhom == "phong")
            return TaoCsv(name,
                new[] { "Phòng", "Trạng thái", "Sức chứa", "Buổi dùng phòng",
                    "Ngày có sử dụng", "Sĩ số trung bình", "Mức tận dụng chỗ", "Lịch ngày" },
                vm.Phongs.Select(x => new[] { x.MaPhong + " · " + x.TenPhong,
                    x.TrangThai == TrangThaiPhongHoc.Active ? "Đang dùng" : "Ngừng dùng",
                    N(x.SucChua), N(x.LuotDung), N(x.SoNgaySuDung),
                    x.SiSoTrungBinh?.ToString("0.#", CultureInfo.InvariantCulture) ?? "—",
                    P(x.TyLeSuDungCho), User.IsInRole("staff")
                        ? "/PhongHoc/LichNgay?ngay=" +
                          (x.NgayGanNhat ?? vm.Bang.Loc.TuNgay)?.ToString("yyyy-MM-dd")
                        : "Chỉ NVĐT / Lễ tân xem lịch phòng" }));
        return TaoCsv(name,
            new[] { "Lớp", "Chương trình/trình độ", "Hình thức/loại", "Trạng thái",
                "Sĩ số/sức chứa", "Lấp đầy", "Chốt/hủy", "Chuyên cần kỳ" },
            vm.Lops.Select(x => new[] { x.MaLop, x.ChuongTrinh + " / " + x.TrinhDo,
                Uc6Nhan.HinhThuc(x.HinhThucLoaiLop), Uc6Nhan.Lop(x.TrangThai),
                $"{x.SiSo}/{x.SucChua}", P(x.LapDay), $"{x.BuoiDaChot}/{x.BuoiDaHuy}", P(x.ChuyenCan) }));
    }
}
