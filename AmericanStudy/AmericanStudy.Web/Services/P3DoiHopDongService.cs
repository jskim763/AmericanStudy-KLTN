using System.Data;
using System.Text.Json;
using AmericanStudy.Web.Data;
using AmericanStudy.Web.Models.Entities;
using AmericanStudy.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace AmericanStudy.Web.Services;

// P3 / BR23 (v2.4 hc3): CHI doi hop dong khi gia han sang mot bo
// chuong trinh + hinh thuc + loai lop KHAC. Khong thay the UC2 gia han cung HD.
// Mot form, mot transaction, khong ghi tuong lai. Khong thay the chuyen lop P5.
public sealed class P3DoiHopDongService
{
    private readonly AmericanStudyDbContext _db;
    private readonly ILogger<P3DoiHopDongService> _logger;
    private readonly TrainingTestClock _testClock;
    private TimeProvider BusinessClock => _testClock.BusinessProvider;

    public P3DoiHopDongService(AmericanStudyDbContext db,
        TrainingTestClock testClock, ILogger<P3DoiHopDongService> logger)
    {
        _db = db;
        _testClock = testClock;
        _logger = logger;
    }

    private DateTime LucNay() => BusinessClock.GetUtcNow().ToOffset(TimeSpan.FromHours(7)).DateTime;
    private DateOnly HomNay() => DateOnly.FromDateTime(LucNay());
    private static string Trim(string? s) => (s ?? "").Trim();
    private static string GhiChuGioiHan(string s) => s.Length > 500 ? s[..500] : s;
    private static bool DiemHopLe(decimal x) =>
        x >= 0 && x <= 9999.99m && decimal.Round(x, 2) == x;

    private async Task KhoaAsync(string resource)
    {
        await _db.Database.ExecuteSqlInterpolatedAsync($@"
DECLARE @result int;
EXEC @result = sys.sp_getapplock
    @Resource = {resource}, @LockMode = N'Exclusive',
    @LockOwner = N'Transaction', @LockTimeout = 10000;
IF @result < 0 THROW 51430, N'Khong the khoa du lieu P3.', 1;");
    }

    private async Task<bool> ActorHopLeAsync(long actorId) =>
        await (from u in _db.Users.AsNoTracking()
               join ur in _db.UserRoles.AsNoTracking() on u.Id equals ur.UserId
               join r in _db.Roles.AsNoTracking() on ur.RoleId equals r.Id
               where u.Id == actorId && u.TrangThai == TrangThaiTaiKhoan.Active && r.Name == "staff"
               select u.Id).AnyAsync();

    private void Audit(long actorId, string ten, string doiTuong, long id, object duLieu, DateTime now)
    {
        _db.NhatKyThaoTacs.Add(new NhatKyThaoTac
        {
            NguoiThucHienId = actorId, HanhDong = ten,
            DoiTuong = doiTuong, MaDoiTuong = id.ToString(),
            ThoiDiem = now, ChiTiet = JsonSerializer.Serialize(duLieu)
        });
    }

    private async Task<(int Tong, int DaHoc)> DemSoBuoiAsync(HopDong hd)
    {
        int tong = await _db.SoCaiSoBuois.AsNoTracking()
            .Where(s => s.HopDongId == hd.Id)
            .SumAsync(s => (int?)s.SoBuoi) ?? 0;
        var ngayCuoi = hd.NgayKetThuc ?? DateOnly.MaxValue;
        int daHoc = await _db.LuotThamDus.IgnoreQueryFilters().AsNoTracking()
            .CountAsync(l => l.HocVienId == hd.HocVienId && l.DeletedAt == null &&
                l.CoMat == true && l.BuoiHoc.TrangThai == TrangThaiBuoiHoc.Locked &&
                l.BuoiHoc.Ngay >= hd.NgayBatDau && l.BuoiHoc.Ngay <= ngayCuoi);
        return (tong, daHoc);
    }

    // Form GET cung hien dung so du de lam optimistic snapshot (BR23).
    public async Task<P3DoiHopDongVm?> LayFormAsync(long hocVienId)
    {
        var today = HomNay();
        var hv = await _db.HocViens.AsNoTracking()
            .Include(x => x.TrinhDo)
            .SingleOrDefaultAsync(x => x.Id == hocVienId);
        if (hv == null) return null;
        var hd = await _db.HopDongs.AsNoTracking()
            .Include(x => x.ChuongTrinh).Include(x => x.HinhThucLoaiLop)
            .SingleOrDefaultAsync(x => x.HocVienId == hocVienId && x.NgayKetThuc == null);
        if (hd == null) return null;
        var (tong, daHoc) = await DemSoBuoiAsync(hd);
        var member = await _db.ThanhVienLops.AsNoTracking()
            .Where(x => x.HocVienId == hocVienId && !x.NgayRa.HasValue)
            .Include(x => x.LopHoc)
            .SingleOrDefaultAsync();
        return new P3DoiHopDongVm
        {
            HocVienId = hocVienId, HopDongCuId = hd.Id,
            MaHocVien = hv.MaHocVien, HoTen = hv.HoTen, TrangThai = hv.TrangThai,
            MaHopDongCu = hd.MaHopDong,
            ChuongTrinhCuId = hd.ChuongTrinhId,
            HinhThucLoaiLopCuId = hd.HinhThucLoaiLopId,
            TenChuongTrinhCu = hd.ChuongTrinh.TenChuongTrinh,
            TenHinhThucCu = hd.HinhThucLoaiLop.HinhThuc + " / " +
                (hd.HinhThucLoaiLop.Loai == LoaiLop.OneOnOne ? "1-1" : "Nhóm"),
            TenTrinhDoCu = hv.TrinhDo?.TenTrinhDo ?? "Chưa xác định",
            NgayDoiDuKien = today, NgayDoiXacNhan = today,
            MaLopHienTai = member?.LopHoc.MaLop,
            NgayVaoLopHienTai = member?.NgayVao,
            TongSoCaiCu = tong, DaHocCu = daHoc,
            SoDuCuXacNhan = tong - daHoc,
            SoDuCuHienThi = tong - daHoc,
            ChuongTrinhMoiId = hd.ChuongTrinhId,
            HinhThucLoaiLopMoiId = hd.HinhThucLoaiLopId,
            SoBuoiDangKy = 15
        };
    }

    // Xet buoi da BAT DAU den hien tai. Kiem ca lop chinh khi chua nhap luot
    // va hoc bu da xep; bo qua buoi da huy. P3 khong duoc chot buoi thay P2.
    private async Task<(bool ConBuoiChuaChot, bool DaHocHomNay)> KiemBuoiAsync(
        long hocVienId, DateOnly today, TimeOnly time)
    {
        var buois = _db.BuoiHocs.IgnoreQueryFilters().AsNoTracking()
            .Where(b => b.TrangThai != TrangThaiBuoiHoc.Cancelled &&
                (b.Ngay < today || (b.Ngay == today && b.GioBatDau <= time)) &&
                (_db.ThanhVienLops.Any(m => m.HocVienId == hocVienId &&
                    m.LopHocId == b.CaGoc.LopHocId && m.NgayVao <= b.Ngay &&
                    (!m.NgayRa.HasValue || m.NgayRa.Value > b.Ngay)) ||
                _db.LuotThamDus.IgnoreQueryFilters().Any(l => l.HocVienId == hocVienId &&
                    l.BuoiHocId == b.Id && l.Loai == LoaiLuotThamDu.Makeup &&
                    l.DeletedAt == null)));
        bool conChuaChot = await buois.AnyAsync(b => b.TrangThai == TrangThaiBuoiHoc.Pending);
        bool daHocHomNay = await buois.AnyAsync(b => b.Ngay == today);
        return (conChuaChot, daHocHomNay);
    }

    public async Task<P3KetQua> DoiHopDongAsync(P3DoiHopDongVm vm, long actorId)
    {
        if (_testClock.IsLegacyTestMode)
            return P3KetQua.Loi("P3 không chạy trong chế độ giờ giả. Hãy tắt Time Test rồi mở lại form.");
        string ma = Trim(vm.MaHopDongMoi);
        string ghiChu = Trim(vm.GhiChu);
        string canCu = Trim(vm.CanCuQuyDoi);
        string nhanXet = Trim(vm.NhanXetDauVao);
        if (actorId <= 0 || vm.HocVienId <= 0 || vm.HopDongCuId <= 0 ||
            vm.ChuongTrinhMoiId <= 0 || vm.HinhThucLoaiLopMoiId <= 0 ||
            ma.Length is < 1 or > 30 || vm.SoBuoiDangKy is < 1 or > short.MaxValue ||
            vm.SoBuoiQuyDoi < short.MinValue || vm.SoBuoiQuyDoi > short.MaxValue ||
            ghiChu.Length > 500 || canCu.Length > 500 || nhanXet.Length > 500 ||
            vm.ThanhPhan == null || vm.ThanhPhan.Count > 100 || !vm.XacNhan)
            return P3KetQua.Loi("Thông tin đổi hợp đồng hoặc xác nhận chưa hợp lệ.");

        bool coDiem = vm.DiemTong.HasValue || vm.DiemToiDa.HasValue;
        if (coDiem && (!vm.DiemTong.HasValue || !vm.DiemToiDa.HasValue ||
            !DiemHopLe(vm.DiemTong.Value) || !DiemHopLe(vm.DiemToiDa.Value) ||
            vm.DiemToiDa.Value <= 0 || vm.DiemTong.Value > vm.DiemToiDa.Value))
            return P3KetQua.Loi("Điểm tổng phải từ 0 đến điểm tối đa và có tối đa 2 chữ số thập phân.");
        var diemCon = vm.ThanhPhan.Where(x => x.Diem.HasValue || x.DiemToiDa.HasValue).ToList();
        if ((!coDiem && (diemCon.Count > 0 || nhanXet.Length > 0)) ||
            diemCon.Any(x => !x.Diem.HasValue || !x.DiemToiDa.HasValue ||
                !DiemHopLe(x.Diem!.Value) || !DiemHopLe(x.DiemToiDa!.Value) ||
                x.DiemToiDa.Value <= 0 || x.Diem.Value > x.DiemToiDa.Value) ||
            diemCon.Select(x => x.ThanhPhanDanhGiaId).Distinct().Count() != diemCon.Count)
            return P3KetQua.Loi("Điểm thành phần phải đủ cặp, đúng giới hạn và không trùng.");

        try
        {
            await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            // Khoa hoc vien truoc, sau do hop dong, sau cung lop (chung thu tu P1/P5).
            await KhoaAsync($"uc2:hv:{vm.HocVienId}");
            await KhoaAsync($"uc2:hopdong:{vm.HopDongCuId}");
            if (!await ActorHopLeAsync(actorId))
                return P3KetQua.Loi("Tài khoản không còn quyền nhân viên đào tạo.");

            var now = LucNay();
            var today = DateOnly.FromDateTime(now);
            if (vm.NgayDoiXacNhan != today)
                return P3KetQua.Loi("Ngày đổi đã khác ngày hiện tại. Tải lại form để xác nhận lại hôm nay.");
            var hv = await _db.HocViens.SingleOrDefaultAsync(x => x.Id == vm.HocVienId);
            if (hv == null || hv.TrangThai != TrangThaiHocVien.Studying)
                return P3KetQua.Loi("Chỉ đổi hợp đồng cho học viên đang học.");
            var cu = await _db.HopDongs.SingleOrDefaultAsync(x => x.Id == vm.HopDongCuId &&
                x.HocVienId == hv.Id && !x.NgayKetThuc.HasValue);
            if (cu == null || cu.NgayBatDau >= today)
                return P3KetQua.Loi("Hợp đồng cũ không còn mở, chưa hiệu lực hoặc vừa bắt đầu hôm nay. Không đổi hai hợp đồng cùng ngày.");
            if (await _db.HopDongs.AnyAsync(x => x.HocVienId == hv.Id &&
                x.NgayKetThuc == null && x.Id != cu.Id))
                return P3KetQua.Loi("Có nhiều hợp đồng chưa kết thúc; cần kiểm tra dữ liệu trước.");
            if (await _db.HopDongs.IgnoreQueryFilters().AnyAsync(x => x.MaHopDong == ma))
                return P3KetQua.Loi("Mã hợp đồng mới đã tồn tại, kể cả bản xóa mềm.");
            if (!await _db.ChuongTrinhs.AnyAsync(x => x.Id == vm.ChuongTrinhMoiId) ||
                !await _db.HinhThucLoaiLops.AnyAsync(x => x.Id == vm.HinhThucLoaiLopMoiId))
                return P3KetQua.Loi("Chương trình hoặc hình thức/loại lớp không tồn tại.");

            bool doiChuongTrinh = cu.ChuongTrinhId != vm.ChuongTrinhMoiId;
            bool doiLoai = cu.HinhThucLoaiLopId != vm.HinhThucLoaiLopMoiId;
            if (!doiChuongTrinh && !doiLoai)
                return P3KetQua.Loi("Chưa đổi chương trình/hình thức/loại lớp. Hãy dùng UC2 – Gia hạn cùng hợp đồng.");
            if (doiChuongTrinh)
            {
                if (!vm.TrinhDoBatDauMoiId.HasValue ||
                    !await _db.TrinhDos.AnyAsync(t => t.Id == vm.TrinhDoBatDauMoiId.Value &&
                        t.ChuongTrinhId == vm.ChuongTrinhMoiId))
                    return P3KetQua.Loi("Đổi chương trình phải chọn trình độ bắt đầu thuộc chương trình mới.");
            }
            else
            {
                if (!hv.TrinhDoId.HasValue ||
                    !await _db.TrinhDos.AnyAsync(t => t.Id == hv.TrinhDoId.Value &&
                        t.ChuongTrinhId == cu.ChuongTrinhId))
                    return P3KetQua.Loi("Trình độ hiện tại chưa khớp chương trình cũ. Xác nhận trình độ trước khi chỉ đổi hình thức/loại lớp.");
                if (coDiem || diemCon.Count > 0 || nhanXet.Length > 0 ||
                    (vm.TrinhDoBatDauMoiId.HasValue && vm.TrinhDoBatDauMoiId.Value != hv.TrinhDoId.Value))
                    return P3KetQua.Loi("Chỉ đổi hình thức/loại lớp phải giữ nguyên trình độ và không ghi đánh giá đầu vào mới.");
            }
            var idsTp = diemCon.Select(x => x.ThanhPhanDanhGiaId).ToList();
            if (doiChuongTrinh && idsTp.Count > 0 &&
                await _db.ThanhPhanDanhGias.CountAsync(t => idsTp.Contains(t.Id) &&
                    t.ChuongTrinhId == vm.ChuongTrinhMoiId) != idsTp.Count)
                return P3KetQua.Loi("Điểm thành phần không thuộc chương trình mới.");

            var (tongCu, daHocCu) = await DemSoBuoiAsync(cu);
            int soDuCu = tongCu - daHocCu;
            if (soDuCu != vm.SoDuCuXacNhan)
                return P3KetQua.Loi($"Số dư đã thay đổi (hiện là {soDuCu}). Chưa ghi gì; tải lại form và kiểm tra số buổi quy đổi.");
            if (soDuCu > short.MaxValue || soDuCu <= short.MinValue)
                return P3KetQua.Loi("Số dư cũ vượt giới hạn một dòng điều chỉnh; cần xử lý riêng, không tự chia dòng.");
            if (soDuCu == 0 && vm.SoBuoiQuyDoi != 0)
                return P3KetQua.Loi("Số dư cũ bằng 0 thì số buổi quy đổi phải bằng 0.");
            if (soDuCu != 0 && (vm.SoBuoiQuyDoi == 0 || canCu.Length < 5 ||
                Math.Sign(vm.SoBuoiQuyDoi) != Math.Sign(soDuCu)))
                return P3KetQua.Loi("Số dư cũ khác 0: cần số buổi quy đổi cùng dấu và căn cứ quy đổi ít nhất 5 ký tự.");

            var (conBuoiChuaChot, daHocHomNay) = await KiemBuoiAsync(hv.Id, today, TimeOnly.FromDateTime(now));
            if (conBuoiChuaChot)
                return P3KetQua.Loi("Còn buổi đã bắt đầu nhưng chưa chốt (lớp chính hoặc học bù). NVĐT cần chốt trong P2 trước.");
            if (daHocHomNay)
                return P3KetQua.Loi("Học viên có buổi đã bắt đầu trong hôm nay. Phải đổi hợp đồng vào ngày hôm sau.");

            var member = await _db.ThanhVienLops
                .Where(m => m.HocVienId == hv.Id && !m.NgayRa.HasValue)
                .SingleOrDefaultAsync();
            if (member != null)
            {
                // Rang buoc ck_thanh_vien_lop_ngay: ngay_ra PHAI > ngay_vao.
                // Khong xoa/doi ngay vao tuong lai (giu lich su; P5 xu ly rieng).
                if (member.NgayVao >= today)
                    return P3KetQua.Loi("Giai đoạn lớp chính bắt đầu hôm nay/ở tương lai, không thể kết thúc với ngày ra hợp lệ. Cần xử lý lịch xếp trước qua P5.");
                await KhoaAsync($"p1:lop:{member.LopHocId}");
                // Recheck sau khi lay khoa lop.
                if (await _db.ThanhVienLops.AnyAsync(m => m.HocVienId == hv.Id &&
                    !m.NgayRa.HasValue && m.Id != member.Id))
                    return P3KetQua.Loi("Có giai đoạn lớp chính khác chưa kết thúc.");
            }

            // BR23: ket thuc cu X-1, HD moi X, khong duoc ghi nhan truoc.
            cu.NgayKetThuc = today.AddDays(-1);
            cu.UpdatedAt = now;
            if (member != null)
            {
                member.NgayRa = today; // Khoang [vao, ra)
                member.UpdatedAt = now;
            }
            if (doiChuongTrinh)
            {
                hv.TrinhDoId = vm.TrinhDoBatDauMoiId!.Value;
                hv.UpdatedAt = now;
            }
            var moi = new HopDong
            {
                HocVienId = hv.Id, MaHopDong = ma,
                ChuongTrinhId = vm.ChuongTrinhMoiId,
                HinhThucLoaiLopId = vm.HinhThucLoaiLopMoiId,
                NgayBatDau = today, NgayKetThuc = null, CreatedAt = now
            };
            // Luu cap nhat HD cu TRUOC khi tao moi: co unique filtered HD mo.
            await _db.SaveChangesAsync();
            _db.HopDongs.Add(moi);
            await _db.SaveChangesAsync();

            _db.SoCaiSoBuois.Add(new SoCaiSoBuoi
            {
                HopDongId = moi.Id, NguoiGhiId = actorId,
                LoaiDong = LoaiDongSoCai.Register,
                SoBuoi = checked((short)vm.SoBuoiDangKy), NgayGhi = today,
                GhiChu = ghiChu.Length > 0 ? ghiChu : "P3 - Đăng ký hợp đồng mới",
                CreatedAt = now
            });
            if (soDuCu != 0)
            {
                _db.SoCaiSoBuois.Add(new SoCaiSoBuoi
                {
                    HopDongId = cu.Id, NguoiGhiId = actorId,
                    LoaiDong = LoaiDongSoCai.Adjust,
                    SoBuoi = checked((short)-soDuCu), NgayGhi = today,
                    GhiChu = GhiChuGioiHan($"P3 - Đưa số dư cũ về 0 khi đổi sang {ma}. {canCu}"),
                    CreatedAt = now
                });
                _db.SoCaiSoBuois.Add(new SoCaiSoBuoi
                {
                    HopDongId = moi.Id, NguoiGhiId = actorId,
                    LoaiDong = LoaiDongSoCai.Adjust,
                    SoBuoi = checked((short)vm.SoBuoiQuyDoi), NgayGhi = today,
                    GhiChu = GhiChuGioiHan($"P3 - Quy đổi số dư từ HD {cu.MaHopDong}. {canCu}"),
                    CreatedAt = now
                });
            }
            if (doiChuongTrinh && coDiem)
            {
                var kq = new KetQuaDanhGia
                {
                    HocVienId = hv.Id, TrinhDoId = vm.TrinhDoBatDauMoiId!.Value,
                    NguoiGhiId = actorId, Loai = LoaiDanhGia.Entry,
                    NgayDanhGia = today, Diem = vm.DiemTong!.Value,
                    DiemToiDa = vm.DiemToiDa!.Value,
                    NhanXet = nhanXet.Length > 0 ? nhanXet : null, CreatedAt = now
                };
                foreach (var tp in diemCon)
                    kq.ChiTietKetQuaDanhGias.Add(new ChiTietKetQuaDanhGia
                    {
                        ThanhPhanDanhGiaId = tp.ThanhPhanDanhGiaId,
                        Diem = tp.Diem!.Value, DiemToiDa = tp.DiemToiDa!.Value
                    });
                _db.KetQuaDanhGias.Add(kq);
            }
            int soDuMoi = vm.SoBuoiDangKy + vm.SoBuoiQuyDoi;
            if (soDuMoi >= 3)
            {
                var canhBaos = await _db.CanhBaos.Where(c => c.HocVienId == hv.Id &&
                    c.Loai == LoaiCanhBao.LowBalance && c.TrangThai == TrangThaiCanhBao.Open)
                    .ToListAsync();
                foreach (var cb in canhBaos)
                {
                    cb.TrangThai = TrangThaiCanhBao.AutoClosed;
                    cb.ThoiDiemXuLy = now;
                    cb.UpdatedAt = now;
                    Audit(actorId, "UC5 - Tự đóng cảnh báo sau P3 đổi hợp đồng",
                        "canh_bao", cb.Id,
                        new { cb.HocVienId, HopDongCuId = cu.Id, HopDongMoiId = moi.Id,
                              SoDuMoi = soDuMoi }, now);
                }
            }
            int soLuotBuTuongLai = await _db.LuotThamDus.AsNoTracking()
                .CountAsync(l => l.HocVienId == hv.Id && l.Loai == LoaiLuotThamDu.Makeup &&
                    l.CoMat == null && l.BuoiHoc.TrangThai == TrangThaiBuoiHoc.Pending &&
                    l.BuoiHoc.Ngay >= today);
            Audit(actorId, "P3 - Đổi hợp đồng", "hop_dong", moi.Id, new
            {
                HocVienId = hv.Id, HopDongCuId = cu.Id, HopDongMoiId = moi.Id,
                MaHopDongCu = cu.MaHopDong, MaHopDongMoi = ma,
                NgayDoi = today, NgayKetThucCu = cu.NgayKetThuc,
                ChuongTrinhCuId = cu.ChuongTrinhId, ChuongTrinhMoiId = vm.ChuongTrinhMoiId,
                HinhThucLoaiLopCuId = cu.HinhThucLoaiLopId,
                HinhThucLoaiLopMoiId = vm.HinhThucLoaiLopMoiId,
                TrinhDoSau = hv.TrinhDoId, ThanhVienLopCuId = member?.Id,
                SoDuCu = soDuCu, SoBuoiDangKyMoi = vm.SoBuoiDangKy,
                SoBuoiQuyDoi = vm.SoBuoiQuyDoi, CanCu = canCu,
                CoDanhGiaDauVao = coDiem, SoThanhPhan = diemCon.Count,
                LuotBuTuongLaiCanDoiChieuLai = soLuotBuTuongLai
            }, now);
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return P3KetQua.Dat(
                "Đã đổi hợp đồng và lưu sổ cái trong một transaction. " +
                "Lớp cũ đã kết thúc (nếu có); cần xếp lại qua P1/P5. " +
                (soLuotBuTuongLai > 0 ?
                    $"Có {soLuotBuTuongLai} lượt học bù tương lai cần NVĐT đối chiếu lại." :
                    "Các lượt học bù cũ giữ lịch sử; phải kiểm tra tính hợp lệ theo hợp đồng mới."), moi.Id);
        }
        catch (DbUpdateException ex)
        {
            _logger.LogWarning(ex, "P3: database tu choi doi hop dong {HocVienId}", vm.HocVienId);
            return P3KetQua.Loi("CSDL từ chối đổi hợp đồng; toàn bộ transaction đã hoàn tác. Kiểm tra lại dữ liệu.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "P3: loi doi hop dong {HocVienId}", vm.HocVienId);
            return P3KetQua.Loi("Không đổi được hợp đồng; chưa có transaction nào xác nhận lưu.");
        }
    }
}
