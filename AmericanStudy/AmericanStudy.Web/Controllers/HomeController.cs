using System;
using System.Linq;
using System.Threading.Tasks;
using AmericanStudy.Web.Data;
using AmericanStudy.Web.Models;
using AmericanStudy.Web.Models.Entities;
using AmericanStudy.Web.Services;
using AmericanStudy.Web.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace AmericanStudy.Web.Controllers;

// B2: homepage only aggregates read-only data from already reviewed services.
public class HomeController : Controller
{
    private readonly AmericanStudyDbContext _db;
    private readonly UserManager<NguoiDung> _users;
    private readonly TrainingTestClock _clock;
    private readonly G2LichDayService _lich;
    private readonly Uc6BaoCaoService _baoCao;
    private readonly Uc4BuoiHocService _uc4;

    public HomeController(AmericanStudyDbContext db, UserManager<NguoiDung> users,
        TrainingTestClock clock, G2LichDayService lich,
        Uc6BaoCaoService baoCao, Uc4BuoiHocService uc4)
    {
        _db = db;
        _users = users;
        _clock = clock;
        _lich = lich;
        _baoCao = baoCao;
        _uc4 = uc4;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var now = _clock.BusinessNowVn;
        var today = _clock.BusinessTodayVn;
        var vm = new G2TrangChuVm { HomNay = today, LucNayVn = now };
        if (User.Identity?.IsAuthenticated != true) return View(vm);
        var actor = await _users.GetUserAsync(User);
        if (actor == null || actor.TrangThai != TrangThaiTaiKhoan.Active)
            return View(vm);

        if (User.IsInRole("teacher"))
        {
            var gvId = await _db.GiangViens.AsNoTracking()
                .Where(x => x.TaiKhoanId == actor.Id)
                .Select(x => (long?)x.Id).SingleOrDefaultAsync();
            var week = await _lich.LayTuanAsync(today, false, gvId, null, null);
            vm.LichHomNay = week.BuoiHocs.Where(x => x.Ngay == today).ToList();
            foreach (var b in vm.LichHomNay.Where(b => b.Quyen.DuocGhiNhan))
            {
                var detail = await _uc4.ChiTietAsync(b.BuoiId, false, gvId);
                if (detail != null && detail.DiemDanh.DanhSach.Any(d => !d.CoMat.HasValue))
                    vm.BuoiCanGhiNhan++;
            }
            return View(vm);
        }
        if (User.IsInRole("staff"))
        {
            var week = await _lich.LayTuanAsync(today, true, null, null, null);
            vm.LichHomNay = week.BuoiHocs.Where(x => x.Ngay == today).ToList();
            vm.BuoiHomNay = vm.LichHomNay.Count;
            // Includes sessions from previous days: "completed but not locked"
            // is an operational backlog, not just today's sessions.
            var timeNow = TimeOnly.FromDateTime(now);
            vm.BuoiChoChot = await _db.BuoiHocs.AsNoTracking()
                .CountAsync(b => b.TrangThai == TrangThaiBuoiHoc.Pending &&
                    (b.Ngay < today || (b.Ngay == today && b.GioKetThuc <= timeNow)));
            vm.BuoiOfflineChuaPhong = vm.LichHomNay.Count(b =>
                !b.HocOnline && b.MaPhong == null);
            // Tomorrow may be in the next week; read that week too. The actual
            // teacher resolver remains UC4, not a second scheduling formula.
            var tomorrow = today.AddDays(1);
            var next = G2LichDayService.ThuHaiCuaTuan(tomorrow) == week.DauTuan
                ? week : await _lich.LayTuanAsync(tomorrow, true, null, null, null);
            vm.BuoiThieuGv = week.BuoiHocs.Where(b => b.Ngay == today)
                .Concat(next.BuoiHocs.Where(b => b.Ngay == tomorrow))
                .Count(b => b.TenGv == "Chưa có GV thực tế hợp lệ");
            await NapBaoCaoAsync(vm, actor.Id);
            return View(vm);
        }
        if (User.IsInRole("receptionist"))
        {
            vm.BuoiOfflineChuaPhong = await _db.BuoiHocs.AsNoTracking()
                .CountAsync(b => b.Ngay == today &&
                    b.TrangThai != TrangThaiBuoiHoc.Cancelled &&
                    b.CaGoc.LopHoc.HinhThucLoaiLop.HinhThuc == HinhThucHoc.Offline &&
                    !b.HocOnlineThay && b.PhongHocId == null);
            return View(vm);
        }
        if (User.IsInRole("head"))
            await NapBaoCaoAsync(vm, null);
        return View(vm);
    }

    private async Task NapBaoCaoAsync(G2TrangChuVm vm, long? nhanVienId)
    {
        // Same FR34 source as the report; don't manufacture another formula.
        var filter = new Uc6BoLocVm
        {
            ChiCuaToi = nhanVienId.HasValue,
            NguoiDangXemId = nhanVienId,
            Nhom = "can_chu_y"
        };
        var report = await _baoCao.VanHanhV12Async(filter);
        if (report.Bang.Loi != null) return;
        vm.CoThongTinBaoCao = true;
        vm.CanhBaoNghi = report.TongNghi;
        vm.SoDuThap = report.TongSoDuThap;
        vm.HocBu = report.TongCanBu;
        vm.ChuaCoLop = report.TongChuaCoLop;
        vm.KpiBiGioiHan = report.Bang.CatGioiHan ||
            report.Bang.GhiChu.Contains("200 cảnh báo", StringComparison.OrdinalIgnoreCase);
    }

    public IActionResult Privacy() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View(new ErrorViewModel
    {
        RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
    });
}
