
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using AmericanStudy.Web.Data;
using AmericanStudy.Web.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AmericanStudy.Web.Services;

// UC1 - Cap nhat trang thai hoc vien
// BR09, BR10, BR11, BR19, BR21, FR38
public class ChuyenTrangThaiHocVienService
{
    private readonly AmericanStudyDbContext _db;
    private readonly TrainingTestClock _testClock;

    private readonly ILogger<ChuyenTrangThaiHocVienService>
        _logger;

    public ChuyenTrangThaiHocVienService(
        AmericanStudyDbContext db,
        ILogger<ChuyenTrangThaiHocVienService> logger, TrainingTestClock testClock)
    {
        _db = db;
        _logger = logger;
        _testClock = testClock;
    }

    // ======================================
    // 1. THUC HIEN CHUYEN TRANG THAI
    // ======================================

    public async Task<KetQuaChuyenTrangThaiHocVien>
        ThucHienAsync(
            long hocVienId,
            string? trangThaiMoi,
            long nguoiThucHienId,
            bool daXacNhan,
            string? ghiChu)
    {
        string trangThai =
            (trangThaiMoi ?? "")
                .Trim()
                .ToLowerInvariant();

        ghiChu = string.IsNullOrWhiteSpace(ghiChu)
            ? null
            : ghiChu.Trim();

        // Kiem tra du lieu dau vao
        if (hocVienId <= 0 || nguoiThucHienId <= 0)
        {
            return Loi("Mã học viên hoặc người thực hiện không hợp lệ.");
        }

        if (trangThai != "studying" &&
            trangThai != "paused" &&
            trangThai != "quit")
        {
            return Loi("Trạng thái mới không hợp lệ.");
        }

        if (!daXacNhan)
        {
            return Loi(
                "Vui lòng xác nhận đã kiểm tra tác động nghiệp vụ.");
        }

        if (ghiChu != null && ghiChu.Length > 500)
        {
            return Loi("Ghi chú tối đa 500 ký tự.");
        }

        // Thoi gian ghi created_at/updated_at: UTC.
        // Ngay nghiep vu: gio Viet Nam.
        DateTime thoiDiemUtc = _testClock.BusinessNowUtc;

        DateTime thoiDiemVietNam;

        try
        {
            var muiGioVietNam =
                TimeZoneInfo.FindSystemTimeZoneById(
                    "SE Asia Standard Time");

            thoiDiemVietNam =
                TimeZoneInfo.ConvertTimeFromUtc(
                    thoiDiemUtc,
                    muiGioVietNam);
        }
        catch (TimeZoneNotFoundException ex)
        {
            _logger.LogError(
                ex,
                "Khong tim thay mui gio Viet Nam.");

            return Loi(
                "Chưa xác định được múi giờ nghiệp vụ. Không thể chuyển trạng thái.");
        }
        catch (InvalidTimeZoneException ex)
        {
            _logger.LogError(
                ex,
                "Cau hinh mui gio Viet Nam khong hop le.");

            return Loi(
                "Cấu hình múi giờ không hợp lệ. Không thể chuyển trạng thái.");
        }

        DateOnly homNay =
            DateOnly.FromDateTime(thoiDiemVietNam);

        TimeOnly gioHienTai =
            TimeOnly.FromDateTime(thoiDiemVietNam);

        try
        {
            // ==================================
            // 2. BAT DAU TRANSACTION
            // ==================================

            await using var giaoDich =
                await _db.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            // ==================================
            // 3. KIEM TRA NHAN VIEN
            // ==================================

            bool nhanVienHopLe = await (
                from u in _db.Users.AsNoTracking()

                join ur in _db.UserRoles.AsNoTracking()
                    on u.Id equals ur.UserId

                join r in _db.Roles.AsNoTracking()
                    on ur.RoleId equals r.Id

                where u.Id == nguoiThucHienId
                    && u.TrangThai == "active"
                    && r.Name == "staff"

                select u.Id
            ).AnyAsync();

            if (!nhanVienHopLe)
            {
                return Loi(
                    "Người thực hiện không có quyền hoặc tài khoản đã bị khóa.");
            }

            // ==================================
            // 4. KIEM TRA HOC VIEN
            // ==================================

            var hocVien = await _db.HocViens
                .FirstOrDefaultAsync(h => h.Id == hocVienId);

            if (hocVien == null)
            {
                return Loi("Không tìm thấy hồ sơ học viên.");
            }

            string trangThaiCu = hocVien.TrangThai;

            if (trangThaiCu == trangThai)
            {
                return Loi(
                    "Trạng thái mới trùng với trạng thái hiện tại.");
            }

            bool duocChuyen =
                (trangThaiCu == "studying" &&
                 (trangThai == "paused" ||
                  trangThai == "quit"))
                ||
                (trangThaiCu == "paused" &&
                 (trangThai == "studying" ||
                  trangThai == "quit"));

            if (!duocChuyen)
            {
                return Loi(
                    "Hướng chuyển trạng thái không được hỗ trợ. " +
                    "Hồ sơ Nghỉ hẳn không thể tự kích hoạt lại.");
            }

            bool roiLop =
                trangThai == "paused" ||
                trangThai == "quit";

            // ==================================
            // 5. KIEM TRA THANH VIEN LOP
            // ==================================

            var thanhViens = new List<ThanhVienLop>();

            var danhSachLopAnhHuong =
                new List<long>();

            if (roiLop)
            {
                thanhViens = await _db.ThanhVienLops
                    .Where(tv =>
                        tv.HocVienId == hocVienId &&
                        (!tv.NgayRa.HasValue ||
                         tv.NgayRa.Value > homNay))
                    .ToListAsync();

                // Khoang hieu luc:
                // [ngay_vao, ngay_ra)
                //
                // Khong duoc gan ngay_ra <= ngay_vao.
                if (thanhViens.Any(
                    tv => tv.NgayVao >= homNay))
                {
                    return Loi(
                        "Có giai đoạn tham gia lớp bắt đầu hôm nay " +
                        "hoặc trong tương lai. Cần xử lý riêng trước " +
                        "khi chuyển trạng thái.");
                }

                danhSachLopAnhHuong = thanhViens
                    .Select(tv => tv.LopHocId)
                    .Distinct()
                    .ToList();

                // Tranh viec dat ngay_ra = homNay
                // lam mat hieu luc thanh vien
                // cua mot buoi da/du kien hoc hom nay.
                if (danhSachLopAnhHuong.Count > 0)
                {
                    bool coBuoiHomNay =
                        await _db.BuoiHocs
                            .AsNoTracking()
                            .AnyAsync(b =>
                            danhSachLopAnhHuong
                            .Contains(b.CaGoc.LopHocId) &&
                                b.Ngay == homNay &&
                                b.TrangThai != "cancelled");

                    if (coBuoiHomNay)
                    {
                        return Loi(
                            "Lớp có buổi học trong ngày chuyển trạng thái. " +
                            "Cần xử lý nghiệp vụ ngày hiệu lực và điểm danh " +
                            "trước khi kết thúc thành viên lớp.");
                    }
                }

                // Khong duoc xoa mem luot main.
                // Neu da tao luot main tuong lai,
                // can xu ly rieng de giu lich su.
                bool coLuotChinhTuongLai =
                    await _db.LuotThamDus
                        .AsNoTracking()
                        .AnyAsync(l =>
                            l.HocVienId == hocVienId &&
                            l.Loai == "main" &&
                            l.CoMat == null &&
                            l.BuoiHoc.TrangThai == "pending" &&
                            (
                                l.BuoiHoc.Ngay > homNay ||
                                (
                                    l.BuoiHoc.Ngay == homNay &&
                                    l.BuoiHoc.GioBatDau >
                                        gioHienTai
                                )
                            ));

                if (coLuotChinhTuongLai)
                {
                    return Loi(
                        "Học viên có lượt tham dự chính chưa điểm danh " +
                        "ở buổi tương lai. Cần xử lý lịch dự kiến " +
                        "trước khi chuyển trạng thái.");
                }
            }

            // ==================================
            // 6. KIEM TRA HOP DONG
            // ==================================

            var hopDongHieuLuc =
                new List<HopDong>();

            if (trangThai == "quit")
            {
                // Neu co hop dong bat dau sau ngay nghi,
                // chua duoc phep tu xu ly.
                bool coHopDongTuongLai =
                    await _db.HopDongs
                        .AsNoTracking()
                        .AnyAsync(hd =>
                            hd.HocVienId == hocVienId &&
                            hd.NgayBatDau > homNay);

                if (coHopDongTuongLai)
                {
                    return Loi(
                        "Học viên có hợp đồng bắt đầu trong tương lai. " +
                        "Cần xử lý hợp đồng trước khi ghi Nghỉ hẳn.");
                }

                hopDongHieuLuc = await _db.HopDongs
                    .Where(hd =>
                        hd.HocVienId == hocVienId &&
                        hd.NgayBatDau <= homNay &&
                        (!hd.NgayKetThuc.HasValue ||
                         hd.NgayKetThuc.Value >= homNay))
                    .ToListAsync();

                if (hopDongHieuLuc.Count > 1)
                {
                    return Loi(
                        "Có nhiều hợp đồng cùng hiệu lực. " +
                        "Cần kiểm tra dữ liệu trước khi chuyển trạng thái.");
                }
            }

            // ==================================
            // 7. LAY CANH BAO DANG MO
            // ==================================

            var canhBaos = new List<CanhBao>();

            if (roiLop)
            {
                canhBaos = await _db.CanhBaos
                    .Where(c =>
                        c.HocVienId == hocVienId &&
                        c.TrangThai == "open")
                    .ToListAsync();
            }

            // ==================================
            // 8. LAY HOC BU TUONG LAI
            // ==================================

            var luotHocBu = new List<LuotThamDu>();

            if (roiLop)
            {
                luotHocBu = await _db.LuotThamDus
                    .Where(l =>
                        l.HocVienId == hocVienId &&
                        l.Loai == "makeup" &&
                        l.CoMat == null &&
                        l.BuoiHoc.TrangThai == "pending" &&
                        (
                            l.BuoiHoc.Ngay > homNay ||
                            (
                                l.BuoiHoc.Ngay == homNay &&
                                l.BuoiHoc.GioBatDau >
                                    gioHienTai
                            )
                        ))
                    .ToListAsync();
            }

            // ==================================
            // 9. THUC HIEN THAY DOI
            // ==================================

            foreach (var tv in thanhViens)
            {
                tv.NgayRa = homNay;
                tv.UpdatedAt = thoiDiemUtc;
            }

            foreach (var canhBao in canhBaos)
            {
                canhBao.TrangThai = "auto_closed";
                canhBao.NguoiXuLyId = null;

                // Truong nghiep vu theo gio Viet Nam.
                canhBao.ThoiDiemXuLy =
                    thoiDiemVietNam;

                canhBao.UpdatedAt = thoiDiemUtc;
            }

            foreach (var luot in luotHocBu)
            {
                // Chi xoa mem hoc bu chua diem danh.
                // Khong xoa vat ly hay sua luot da chot.
                luot.DeletedAt = thoiDiemUtc;
                luot.UpdatedAt = thoiDiemUtc;
            }

            foreach (var hopDong in hopDongHieuLuc)
            {
                // BR10: ngay ket thuc bang ngay nghi.
                hopDong.NgayKetThuc = homNay;
                hopDong.UpdatedAt = thoiDiemUtc;
            }

            hocVien.TrangThai = trangThai;

            hocVien.NgayNghiHan =
                trangThai == "quit"
                    ? homNay
                    : null;

            hocVien.UpdatedAt = thoiDiemUtc;

            // KHONG sua so cai, so du,
            // diem danh da chot hoac trinh do.
            await _db.SaveChangesAsync();

            // ==================================
            // 10. KIEM TRA DE XUAT DONG LOP
            // ==================================

            var deXuatDongLop =
                new List<string>();

            if (danhSachLopAnhHuong.Count > 0)
            {
                var cacLop = await _db.LopHocs
                    .AsNoTracking()
                    .Where(l =>
                        danhSachLopAnhHuong.Contains(l.Id) &&
                        l.TrangThai == "active")
                    .Select(l => new
                    {
                        l.Id,
                        l.MaLop,
                        Loai = l.HinhThucLoaiLop.Loai
                    })
                    .ToListAsync();

                foreach (var lop in cacLop)
                {
                    int siSo = await _db.ThanhVienLops
                        .AsNoTracking()
                        .CountAsync(tv =>
                            tv.LopHocId == lop.Id &&
                            tv.NgayVao <= homNay &&
                            (!tv.NgayRa.HasValue ||
                             tv.NgayRa.Value > homNay));

                    bool canDeXuat =
                        (lop.Loai == "group" && siSo < 3)
                        ||
                        (lop.Loai == "one_on_one" && siSo == 0);

                    if (canDeXuat)
                    {
                        deXuatDongLop.Add(
                            $"Lớp {lop.MaLop} còn {siSo} học viên. " +
                            "Cần xem xét đóng lớp.");
                    }
                }
            }

            // ==================================
            // 11. GHI NHAT KY
            // ==================================

            string chiTiet = JsonSerializer.Serialize(
                new
                {
                    hocVienId,
                    maHocVien = hocVien.MaHocVien,
                    trangThaiCu,
                    trangThaiMoi = trangThai,
                    ngayChuyen =
                        homNay.ToString("yyyy-MM-dd"),
                    nguoiThucHienId,
                    ghiChu,

                    soThanhVienKetThuc =
                        thanhViens.Count,

                    soCanhBaoTuDongDong =
                        canhBaos.Count,

                    soLuotHocBuGo =
                        luotHocBu.Count,

                    soHopDongKetThuc =
                        hopDongHieuLuc.Count,

                    danhSachLopAnhHuong,
                    deXuatDongLop
                });

            string hanhDong =
                "cap_nhat_trang_thai_hoc_vien";

            string doiTuong = "hoc_vien";

            string maDoiTuong =
                hocVienId.ToString();

            await TimeTestDirectSqlAudit.GhiAsync(
                _db,
                _testClock,
                nguoiThucHienId,
                hanhDong,
                doiTuong,
                maDoiTuong,
                chiTiet);

            // ==================================
            // 12. COMMIT TRANSACTION
            // ==================================

            await giaoDich.CommitAsync();

            string thongBao = trangThai switch
            {
                "paused" =>
                    "Đã chuyển học viên sang Tạm dừng.",

                "quit" =>
                    "Đã ghi nhận học viên Nghỉ hẳn.",

                "studying" =>
                    "Đã chuyển học viên về Đang học. " +
                    "Cần xếp lớp lại theo P1.",

                _ =>
                    "Cập nhật trạng thái thành công."
            };

            return new KetQuaChuyenTrangThaiHocVien
            {
                ThanhCong = true,
                ThongBao = thongBao,
                DeXuatDongLop = deXuatDongLop
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Loi chuyen trang thai hoc vien {HocVienId}",
                hocVienId);

            return Loi(
                "Không thể chuyển trạng thái. " +
                "Giao dịch chưa được xác nhận thành công. " +
                "Vui lòng kiểm tra nhật ký lỗi hệ thống.");
        }
    }

    private static KetQuaChuyenTrangThaiHocVien Loi(
        string thongBao)
    {
        return new KetQuaChuyenTrangThaiHocVien
        {
            ThanhCong = false,
            ThongBao = thongBao
        };
    }
}

// ==========================================
// KET QUA TRA VE CHO CONTROLLER
// ==========================================

public class KetQuaChuyenTrangThaiHocVien
{
    public bool ThanhCong { get; init; }

    public string ThongBao { get; init; }
        = string.Empty;

    public IReadOnlyList<string> DeXuatDongLop
        { get; init; } = Array.Empty<string>();
}
