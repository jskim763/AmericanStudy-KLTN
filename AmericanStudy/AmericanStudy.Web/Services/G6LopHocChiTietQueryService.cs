using AmericanStudy.Web.Data;
using AmericanStudy.Web.Models.Entities;
using AmericanStudy.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace AmericanStudy.Web.Services;

// Independent read-only projection. Reuse P4 counts and UC4 actual-teacher resolver.
public sealed class G6LopHocChiTietQueryService
{
    private readonly AmericanStudyDbContext _db;
    private readonly P4LenTrinhDoService _p4;
    private readonly Uc4BuoiHocService _uc4;
    private const int PageSize = 20;

    public G6LopHocChiTietQueryService(AmericanStudyDbContext db,
        P4LenTrinhDoService p4, Uc4BuoiHocService uc4)
    {
        _db = db;
        _p4 = p4;
        _uc4 = uc4;
    }

    public async Task<G6LopHocChiTietVm?> LayAsync(long id, string tab, int page)
    {
        var lop = await _db.LopHocs.AsNoTracking()
            .Where(l => l.Id == id && l.DeletedAt == null)
            .Select(l => new
            {
                l.Id, l.MaLop, l.NgayBatDau, l.TrangThai,
                ChuongTrinh = l.TrinhDo.ChuongTrinh.TenChuongTrinh,
                TrinhDo = l.TrinhDo.TenTrinhDo,
                l.TrinhDo.LaTrinhDoCuoi, l.TrinhDo.SoBuoiChuan,
                l.HinhThucLoaiLop.HinhThuc, l.HinhThucLoaiLop.Loai,
                l.HinhThucLoaiLop.SucChua
            }).SingleOrDefaultAsync();
        if (lop == null) return null;

        // Existing P4 query has no business writes. Use its business date and
        // count of regular locked sessions that have started by business time.
        var p4 = await _p4.LayChiTietAsync(id);
        if (p4 == null || p4.DaXoaMem) return null;
        var day = p4.NgayDoiChieu;
        var vm = new G6LopHocChiTietVm
        {
            Id = lop.Id, MaLop = lop.MaLop, ChuongTrinh = lop.ChuongTrinh,
            TrinhDo = lop.TrinhDo, HinhThuc = lop.HinhThuc, LoaiLop = lop.Loai,
            TrangThai = lop.TrangThai, NgayBatDau = lop.NgayBatDau,
            NgayDoiChieu = day, LaTrinhDoCuoi = lop.LaTrinhDoCuoi,
            SoBuoiChuan = lop.SoBuoiChuan, SucChua = lop.SucChua,
            SiSo = p4.SoThanhVienHienTai, ChoNgayVao = p4.SoThanhVienChoVao,
            Tab = tab,
            KyNangs = p4.KyNangs.Select(k => new G6KyNangRow(k.TenKyNang,
                k.DaChotHopLeTheoThoiGian, k.SoBuoiTheoLich, k.ChuaChot,
                k.DaHuy, k.DaChotTrongTuongLai)).ToList()
        };
        var buois = _db.BuoiHocs.AsNoTracking().Where(b => b.CaGoc.LopHocId == id);
        vm.TongBuoi = await buois.CountAsync();

        if (tab == "tong-quan")
        {
            vm.CaHocs = await _db.CaHocs.AsNoTracking().Where(c => c.LopHocId == id)
                .OrderBy(c => c.KyNang.ThuTu).ThenBy(c => c.Id)
                .Select(c => new G6CaRow(c.KyNang.TenKyNang, c.Thu,
                    c.GioBatDau, c.GioKetThuc)).ToListAsync();
            var pcs = await _db.PhanCongGiangDays.AsNoTracking()
                .Where(p => p.LopHocId == id)
                .OrderBy(p => p.KyNang.ThuTu).ThenBy(p => p.VaiTro)
                .ThenByDescending(p => p.NgayBatDau).ThenByDescending(p => p.Id)
                .Select(p => new { TenKyNang = p.KyNang.TenKyNang, p.VaiTro,
                    p.GiangVien.HoTen, p.NgayBatDau, p.NgayKetThuc,
                    p.GiangVien.NgayNgungDay }).ToListAsync();
            vm.PhanCongs = pcs.Select(p => new G6PhanCongRow(p.TenKyNang,
                p.VaiTro, p.HoTen, p.NgayBatDau, p.NgayKetThuc,
                p.NgayKetThuc.HasValue && p.NgayKetThuc.Value < p.NgayBatDau
                    ? "Không có ngày hiệu lực"
                    : lop.TrangThai == TrangThaiLopHoc.Closed ? "Lịch sử (lớp đã đóng)"
                    : p.NgayKetThuc.HasValue && p.NgayKetThuc.Value < day ? "Lịch sử"
                    : p.NgayBatDau > day ? "Sắp tới"
                    : p.NgayNgungDay.HasValue && p.NgayNgungDay.Value <= day
                        ? "Danh nghĩa - đã ngừng dạy" : "Theo phân công hiện tại",
                p.NgayNgungDay)).ToList();
        }
        else if (tab == "hoc-vien")
        {
            // BR03/BR15: membership intervals, not attendance/makeup rows.
            var tvs = await _db.ThanhVienLops.AsNoTracking()
                .Where(t => t.LopHocId == id && t.HocVien.DeletedAt == null)
                .OrderBy(t => t.NgayVao).ThenBy(t => t.Id)
                .Select(t => new { t.HocVien.MaHocVien, t.HocVien.HoTen,
                    t.HocVien.TrangThai, t.NgayVao, t.NgayRa }).ToListAsync();
            vm.ThanhViens = tvs.Select(t => new G6ThanhVienRow(t.MaHocVien,
                t.HoTen, t.NgayVao, t.NgayRa, t.TrangThai,
                t.NgayRa.HasValue && t.NgayRa.Value <= day ? "Đã rời lớp"
                    : t.NgayVao > day ? "Chờ ngày vào" : "Đang trong lớp")).ToList();
        }
        else if (tab == "buoi-hoc")
        {
            vm.TongTrang = Math.Max(1, (int)Math.Ceiling(vm.TongBuoi / (double)PageSize));
            vm.Trang = Math.Min(page, vm.TongTrang);
            var rows = await buois.OrderBy(b => b.Ngay).ThenBy(b => b.GioBatDau)
                .ThenBy(b => b.Id).Skip((vm.Trang - 1) * PageSize).Take(PageSize)
                .Select(b => new { b.Id, b.Ngay, b.GioBatDau, b.GioKetThuc,
                    TenKyNang = b.CaGoc.KyNang.TenKyNang,
                    BaiHoc = b.BaiHoc == null ? null : b.BaiHoc.TenBai,
                    b.LoaiBuoi, b.TrangThai, b.HocOnlineThay,
                    Phong = b.PhongHoc == null ? null : b.PhongHoc.TenPhong })
                .ToListAsync();
            // Bounded per-page lookups: reuse the authoritative resolver rather
            // than duplicating substitute/assignment/stop-date rules.
            foreach (var b in rows)
            {
                var huy = b.TrangThai == TrangThaiBuoiHoc.Cancelled;
                string gv = "—", ta = "—";
                if (!huy)
                {
                    var actual = await _uc4.LayNguoiDayThucTeBaoCaoAsync(b.Id);
                    gv = actual.TenGv;
                    ta = actual.TenTa;
                }
                var diaDiem = huy ? "—" : lop.HinhThuc == HinhThucHoc.Online || b.HocOnlineThay
                    ? "Online" : b.Phong ?? "Chưa xếp phòng";
                vm.BuoiHocs.Add(new G6BuoiRow(b.Id, b.Ngay, b.GioBatDau, b.GioKetThuc,
                    b.TenKyNang, b.BaiHoc, b.LoaiBuoi, b.TrangThai, gv, ta, diaDiem));
            }
        }
        return vm;
    }
}
