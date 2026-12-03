using System.Data;
using System.Text.Json;
using AmericanStudy.Web.Data;
using AmericanStudy.Web.Models.Entities;
using AmericanStudy.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace AmericanStudy.Web.Services;

// P5 / BR15, BR18, BR19 - dot 1: chuyen/ket thuc thanh vien va de xuat dong lop.
// KHONG thay the P1, P3, P4; dot 1 KHONG ghi trang thai closed cho lop.
public sealed class P5ChuyenLopService
{
    private readonly AmericanStudyDbContext _db;
    private readonly ILogger<P5ChuyenLopService> _logger;
    private readonly TrainingTestClock _testClock;
    private TimeProvider BusinessClock => _testClock.BusinessProvider;

    public P5ChuyenLopService(AmericanStudyDbContext db,
        TrainingTestClock testClock, ILogger<P5ChuyenLopService> logger)
    {
        _db = db;
        _testClock = testClock;
        _logger = logger;
    }

    private DateTime LucNay() => BusinessClock.GetUtcNow().ToOffset(TimeSpan.FromHours(7)).DateTime;
    private DateOnly HomNay() => DateOnly.FromDateTime(LucNay());

    private async Task KhoaAsync(string resource)
    {
        await _db.Database.ExecuteSqlInterpolatedAsync($@"
DECLARE @ret int;
EXEC @ret = sys.sp_getapplock @Resource = {resource},
    @LockMode = N'Exclusive', @LockOwner = N'Transaction', @LockTimeout = 10000;
IF @ret < 0 THROW 51505, N'Khong the khoa du lieu P5.', 1;");
    }

    private async Task<bool> ActorHopLeAsync(long actorId) =>
        await (from u in _db.Users.AsNoTracking()
               join ur in _db.UserRoles.AsNoTracking() on u.Id equals ur.UserId
               join r in _db.Roles.AsNoTracking() on ur.RoleId equals r.Id
               where u.Id == actorId && u.TrangThai == TrangThaiTaiKhoan.Active && r.Name == "staff"
               select u.Id).AnyAsync();

    public async Task<P5DanhSachVm> LayDanhSachAsync(string? tuKhoa)
    {
        string key = (tuKhoa ?? "").Trim();
        var day = HomNay();
        var hocViens = _db.HocViens.AsNoTracking();
        if (key.Length > 0)
            hocViens = hocViens.Where(h => h.MaHocVien.Contains(key) ||
                h.HoTen.Contains(key) || h.SoDienThoai.Contains(key));
        var result = new P5DanhSachVm { TuKhoa = key };
        result.HocViens = await hocViens.OrderBy(h => h.MaHocVien).Take(100)
            .Select(h => new P5HocVienItemVm
            {
                Id = h.Id, MaHocVien = h.MaHocVien, HoTen = h.HoTen,
                TrangThai = h.TrangThai,
                MaLopChinh = _db.ThanhVienLops.Where(m => m.HocVienId == h.Id &&
                    !m.NgayRa.HasValue).Select(m => m.LopHoc.MaLop).FirstOrDefault(),
                NgayVao = _db.ThanhVienLops.Where(m => m.HocVienId == h.Id &&
                    !m.NgayRa.HasValue).Select(m => (DateOnly?)m.NgayVao).FirstOrDefault(),
                MaHopDong = _db.HopDongs.Where(x => x.HocVienId == h.Id &&
                    !x.NgayKetThuc.HasValue).Select(x => x.MaHopDong).FirstOrDefault()
            }).ToListAsync();

        var dsLop = await _db.LopHocs.AsNoTracking()
            .Include(l => l.HinhThucLoaiLop)
            .Where(l => l.TrangThai == TrangThaiLopHoc.Active)
            .OrderBy(l => l.MaLop).Take(200).ToListAsync();
        var ids = dsLop.Select(l => l.Id).ToArray();
        var member = await _db.ThanhVienLops.AsNoTracking()
            .Where(m => ids.Contains(m.LopHocId) && m.NgayVao <= day &&
                (!m.NgayRa.HasValue || m.NgayRa.Value > day))
            .GroupBy(m => m.LopHocId).Select(g => new { LopId = g.Key, So = g.Count() })
            .ToListAsync();
        var count = member.ToDictionary(x => x.LopId, x => x.So);
        // BR19 dot 2: khong de xuat lop vua tao chua van hanh, hoac co
        // hoc vien dang cho ngay vao (tranh de xuat sai ngay sau P6 -> P1).
        var daTungCo = await _db.ThanhVienLops.AsNoTracking()
            .Where(m => ids.Contains(m.LopHocId) && m.NgayVao <= day)
            .Select(m => m.LopHocId).Distinct().ToListAsync();
        var dsDaTungCo = daTungCo.ToHashSet();
        var coThanhVienTuongLai = await _db.ThanhVienLops.AsNoTracking()
            .Where(m => ids.Contains(m.LopHocId) && m.NgayVao > day &&
                (!m.NgayRa.HasValue || m.NgayRa.Value > day))
            .Select(m => m.LopHocId).Distinct().ToListAsync();
        var dsTuongLai = coThanhVienTuongLai.ToHashSet();
        foreach (var lop in dsLop)
        {
            int so = count.GetValueOrDefault(lop.Id);
            bool doiDong = P5DongLopService.DuocDeXuatBr19(lop, so,
                dsDaTungCo.Contains(lop.Id), dsTuongLai.Contains(lop.Id), day);
            if (!doiDong) continue;
            bool sauP4 = lop.NgayXacNhanLenTrinhDo.HasValue;
            result.LopDeXuatDong.Add(new P5LopDongDeXuatVm
            {
                LopHocId = lop.Id, MaLop = lop.MaLop, TrangThai = lop.TrangThai,
                LoaiLop = lop.HinhThucLoaiLop.Loai,
                SiSoHienTai = so, DeXuatDong = true,
                LyDo = sauP4 ? "Lớp đã xác nhận lên trình độ và không còn học viên." :
                    lop.HinhThucLoaiLop.Loai == LoaiLop.OneOnOne ?
                    "Lớp 1-1 không còn học viên." : "Lớp nhóm có sĩ số dưới 3."
            });
        }
        return result;
    }

    private async Task<bool> CoBuoiCuDaBatDauHomNayAsync(long lopCuId, DateOnly day, TimeOnly time) =>
        await _db.BuoiHocs.AsNoTracking().AnyAsync(b => b.CaGoc.LopHocId == lopCuId &&
            b.Ngay == day && b.GioBatDau <= time &&
            b.TrangThai != TrangThaiBuoiHoc.Cancelled);

    private async Task<P5LopDeXuatVm> DanhGiaLopAsync(long hocVienId,
        long trinhDoId, HopDong hd, LopHoc lop,
        IReadOnlyList<LichRanhHocVien> lichRanh, DateOnly ngayVao)
    {
        var row = new P5LopDeXuatVm
        {
            LopHocId = lop.Id, MaLop = lop.MaLop, NgayVao = ngayVao,
            SucChua = lop.HinhThucLoaiLop.SucChua
        };
        if (lop.TrangThai != TrangThaiLopHoc.Active ||
            lop.NgayXacNhanLenTrinhDo.HasValue)
            row.LyDoKhongDat.Add("Lớp không còn nhận học viên.");
        if (lop.TrinhDoId != trinhDoId ||
            lop.TrinhDo.ChuongTrinhId != hd.ChuongTrinhId ||
            lop.HinhThucLoaiLopId != hd.HinhThucLoaiLopId)
            row.LyDoKhongDat.Add("Không khớp chương trình, trình độ hoặc hình thức/loại lớp của hợp đồng.");
        if (ngayVao < HomNay() || ngayVao < lop.NgayBatDau ||
            ngayVao < hd.NgayBatDau ||
            (hd.NgayKetThuc.HasValue && ngayVao > hd.NgayKetThuc.Value))
            row.LyDoKhongDat.Add("Ngày vào ngoài hiệu lực lớp/hợp đồng hoặc thuộc quá khứ.");

        var ca = await _db.CaHocs.AsNoTracking().Where(c => c.LopHocId == lop.Id).ToListAsync();
        if (ca.Count == 0)
            row.LyDoKhongDat.Add("Lớp chưa có ca học.");
        var caLech = ca.Where(c => !lichRanh.Any(r => r.Thu == c.Thu &&
            r.GioBatDau <= c.GioBatDau && r.GioKetThuc >= c.GioKetThuc)).ToList();
        if (caLech.Count > 0)
            row.LyDoKhongDat.Add("Lịch rảnh không bao phủ: " + string.Join(", ",
                caLech.Select(c => $"thứ {c.Thu} {c.GioBatDau:HH:mm}-{c.GioKetThuc:HH:mm}")));

        var buois = await _db.BuoiHocs.AsNoTracking()
            .Where(b => b.CaGoc.LopHocId == lop.Id && b.LoaiBuoi == LoaiBuoiHoc.Regular)
            .Select(b => new { b.Ngay, b.TrangThai, b.BaiHocId,
                KyNangId = b.CaGoc.KyNangId }).ToListAsync();
        var conLai = buois.Where(b => b.TrangThai == TrangThaiBuoiHoc.Pending &&
            b.Ngay >= ngayVao).ToList();
        if (ca.Any(c => !conLai.Any(b => b.KyNangId == c.KyNangId)))
            row.LyDoKhongDat.Add("Không còn buổi theo lịch chưa chốt của đủ các kỹ năng từ ngày vào.");
        var end = buois.Count > 0 ? buois.Max(b => b.Ngay) : ngayVao;
        var thanhVien = await _db.ThanhVienLops.AsNoTracking()
            .Where(m => m.LopHocId == lop.Id).ToListAsync();
        row.SiSo = thanhVien.Count(m => m.NgayVao <= ngayVao &&
            (!m.NgayRa.HasValue || m.NgayRa.Value > ngayVao));
        var moc = thanhVien.Where(m => m.NgayVao >= ngayVao && m.NgayVao <= end)
            .Select(m => m.NgayVao).Append(ngayVao).Distinct();
        if (moc.Any(d => thanhVien.Count(m => m.NgayVao <= d &&
            (!m.NgayRa.HasValue || m.NgayRa.Value > d)) >= row.SucChua))
            row.LyDoKhongDat.Add("Hết chỗ tại ngày vào hoặc tại một ngày vào lớp tiếp theo.");

        var daChot = buois.Where(b => b.TrangThai == TrangThaiBuoiHoc.Locked &&
            b.Ngay < ngayVao).ToList();
        row.BuoiTheoLichDaChot = daChot.Count;
        if (daChot.Any(x => x.BaiHocId.HasValue))
        {
            var daHoc = await _db.LuotThamDus.AsNoTracking()
                .Where(x => x.HocVienId == hocVienId && x.CoMat == true &&
                    x.BuoiHoc.TrangThai == TrangThaiBuoiHoc.Locked)
                .Select(x => x.BaiHocMucTieuId ?? x.BuoiHoc.BaiHocId).ToListAsync();
            var daHocSet = daHoc.Where(x => x.HasValue).Select(x => x!.Value).ToHashSet();
            var ids = daChot.Where(x => x.BaiHocId.HasValue &&
                !daHocSet.Contains(x.BaiHocId.Value))
                .Select(x => x.BaiHocId!.Value).Distinct().ToList();
            if (ids.Count > 0)
            {
                var bai = await _db.BaiHocs.AsNoTracking().Include(x => x.KyNang)
                    .Where(x => ids.Contains(x.Id))
                    .OrderBy(x => x.KyNang.ThuTu).ThenBy(x => x.SoThuTu).ToListAsync();
                row.BaiConThieu = string.Join("; ", bai.Select(b =>
                    $"{b.KyNang.TenKyNang} - bài {b.SoThuTu}"));
            }
        }
        return row;
    }

    public async Task<P5ChuyenLopTrangVm?> LayChuyenLopAsync(long hocVienId, DateOnly? ngayDuKien)
    {
        var hv = await _db.HocViens.AsNoTracking().Include(h => h.TrinhDo)
            .SingleOrDefaultAsync(h => h.Id == hocVienId);
        if (hv == null) return null;
        var cu = await _db.ThanhVienLops.AsNoTracking().Include(m => m.LopHoc)
            .SingleOrDefaultAsync(m => m.HocVienId == hocVienId && !m.NgayRa.HasValue);
        var hd = await _db.HopDongs.AsNoTracking().Include(h => h.HinhThucLoaiLop)
            .SingleOrDefaultAsync(h => h.HocVienId == hocVienId && !h.NgayKetThuc.HasValue);
        var today = HomNay();
        bool daBatDau = cu != null && await CoBuoiCuDaBatDauHomNayAsync(
            cu.LopHocId, today, TimeOnly.FromDateTime(LucNay()));
        var min = daBatDau ? today.AddDays(1) : today;
        if (cu != null && min <= cu.NgayVao) min = cu.NgayVao.AddDays(1);
        DateOnly day = ngayDuKien ?? min;
        if (day < min) day = min;
        var lichRanh = await _db.LichRanhHocViens.AsNoTracking()
            .Where(r => r.HocVienId == hocVienId).ToListAsync();
        var vm = new P5ChuyenLopTrangVm
        {
            HocVienId = hocVienId, MaHocVien = hv.MaHocVien,
            HoTen = hv.HoTen, TrangThai = hv.TrangThai,
            ThanhVienLopCuId = cu?.Id, LopCuId = cu?.LopHocId,
            MaLopCu = cu?.LopHoc.MaLop ?? "", NgayVaoLopCu = cu?.NgayVao,
            MaHopDong = hd?.MaHopDong ?? "",
            TenTrinhDo = hv.TrinhDo?.TenTrinhDo ?? "Chưa xác định",
            HinhThucLoai = hd == null ? "" : hd.HinhThucLoaiLop.HinhThuc + " / " +
                hd.HinhThucLoaiLop.Loai,
            SoKhungLichRanh = lichRanh.Count, NgayChuyenDuKien = day,
            CanhBao = cu == null ? "Học viên chưa có giai đoạn lớp chính đang mở. Hãy dùng P1 để xếp lớp." :
                daBatDau ? "Lớp cũ đã có buổi bắt đầu hôm nay: chỉ được chuyển từ ngày mai." : ""
        };
        if (cu == null || hd == null || hv.TrangThai != TrangThaiHocVien.Studying ||
            !hv.TrinhDoId.HasValue || hv.TrinhDo?.ChuongTrinhId != hd.ChuongTrinhId)
            return vm;
        var ds = await _db.LopHocs.AsNoTracking().Include(l => l.TrinhDo)
            .Include(l => l.HinhThucLoaiLop)
            .Where(l => l.Id != cu.LopHocId && l.TrangThai == TrangThaiLopHoc.Active &&
                l.TrinhDoId == hv.TrinhDoId &&
                l.HinhThucLoaiLopId == hd.HinhThucLoaiLopId &&
                l.NgayXacNhanLenTrinhDo == null)
            .OrderBy(l => l.NgayBatDau).ThenBy(l => l.MaLop).Take(100).ToListAsync();
        foreach (var lop in ds)
        {
            var vao = day >= lop.NgayBatDau ? day : lop.NgayBatDau;
            if (hd.NgayBatDau > vao) vao = hd.NgayBatDau;
            if (vao <= cu.NgayVao) vao = cu.NgayVao.AddDays(1);
            vm.LopDeXuat.Add(await DanhGiaLopAsync(hv.Id, hv.TrinhDoId.Value,
                hd, lop, lichRanh, vao));
        }
        return vm;
    }

    private async Task<P5KetQua> ThucHienAsync(long hocVienId,
        long thanhVienCuId, long? lopMoiId, DateOnly ngay, bool xacNhanLich,
        bool xacNhanBai, string? lyDo, long actorId)
    {
        if (_testClock.IsLegacyTestMode)
            return P5KetQua.Loi("P5 không dùng đồng hồ giả. Hãy tắt Time Test và mở lại form.");
        if (hocVienId <= 0 || thanhVienCuId <= 0 ||
            (lopMoiId.HasValue && (lopMoiId.Value <= 0 || !xacNhanLich)) ||
            (!lopMoiId.HasValue && (string.IsNullOrWhiteSpace(lyDo) || lyDo.Trim().Length < 10 ||
                lyDo.Trim().Length > 500)))
            return P5KetQua.Loi("Chưa đủ xác nhận, lý do hoặc thông tin lớp hợp lệ.");
        try
        {
            await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            await KhoaAsync($"uc2:hv:{hocVienId}");
            if (!await ActorHopLeAsync(actorId))
                return P5KetQua.Loi("Tài khoản nhân viên không còn hoạt động hoặc không có quyền.");
            var hv = await _db.HocViens.SingleOrDefaultAsync(h => h.Id == hocVienId);
            var cu = await _db.ThanhVienLops.Include(m => m.LopHoc)
                .SingleOrDefaultAsync(m => m.Id == thanhVienCuId &&
                    m.HocVienId == hocVienId && !m.NgayRa.HasValue);
            if (hv == null || hv.TrangThai != TrangThaiHocVien.Studying ||
                !hv.TrinhDoId.HasValue || cu == null)
                return P5KetQua.Loi("Học viên/lớp chính đã thay đổi. Tải lại form.");
            if (ngay < HomNay() || ngay <= cu.NgayVao)
                return P5KetQua.Loi("Ngày chuyển phải từ hôm nay và sau ngày vào giai đoạn lớp cũ.");
            if (await _db.ThanhVienLops.AnyAsync(m => m.HocVienId == hocVienId &&
                m.Id != cu.Id && (!m.NgayRa.HasValue || m.NgayRa.Value > ngay)))
                return P5KetQua.Loi("Có giai đoạn thành viên khác chồng lên ngày chuyển.");

            var hd = await _db.HopDongs.AsNoTracking()
                .SingleOrDefaultAsync(h => h.HocVienId == hocVienId &&
                    h.NgayBatDau <= ngay && (!h.NgayKetThuc.HasValue ||
                    h.NgayKetThuc.Value >= ngay));
            if (hd == null)
                return P5KetQua.Loi("Không có hợp đồng hiệu lực tại ngày chuyển. Phải xử lý P1/P3 trước.");
            await KhoaAsync($"uc2:hopdong:{hd.Id}");
            var idsLop = lopMoiId.HasValue ? new[] { cu.LopHocId, lopMoiId.Value }
                .Distinct().OrderBy(x => x).ToArray() : new[] { cu.LopHocId };
            foreach (long id in idsLop) await KhoaAsync($"p1:lop:{id}");

            if (await _db.ThanhVienLops.AnyAsync(m => m.HocVienId == hocVienId &&
                m.Id != cu.Id && (!m.NgayRa.HasValue || m.NgayRa.Value > ngay)))
                return P5KetQua.Loi("Giai đoạn thành viên đã thay đổi sau khi khóa lớp.");
            var luc = LucNay();
            var today = DateOnly.FromDateTime(luc);
            if (ngay == today && await CoBuoiCuDaBatDauHomNayAsync(
                cu.LopHocId, today, TimeOnly.FromDateTime(luc)))
                return P5KetQua.Loi("Lớp cũ đã có buổi bắt đầu hôm nay. Chuyển/rời lớp từ ngày mai.");
            if (await _db.BuoiHocs.AsNoTracking().AnyAsync(b =>
                b.CaGoc.LopHocId == cu.LopHocId && b.Ngay == ngay &&
                b.TrangThai == TrangThaiBuoiHoc.Locked))
                return P5KetQua.Loi("Ngày chuyển đã có buổi lớp cũ được chốt, không thể ghi đè lịch sử.");
            if (await _db.LuotThamDus.AsNoTracking().AnyAsync(l =>
                l.HocVienId == hocVienId && l.Loai == LoaiLuotThamDu.Main &&
                l.CoMat.HasValue && l.BuoiHoc.CaGoc.LopHocId == cu.LopHocId &&
                l.BuoiHoc.Ngay >= ngay))
                return P5KetQua.Loi("Lớp cũ có điểm danh đã nhập từ ngày chuyển. Không được làm mất hiệu lực lịch sử đó.");

            P5LopDeXuatVm? danhGia = null;
            LopHoc? moi = null;
            if (lopMoiId.HasValue)
            {
                if (lopMoiId.Value == cu.LopHocId)
                    return P5KetQua.Loi("Lớp đích không được là lớp hiện tại.");
                moi = await _db.LopHocs.AsNoTracking().Include(l => l.TrinhDo)
                    .Include(l => l.HinhThucLoaiLop)
                    .SingleOrDefaultAsync(l => l.Id == lopMoiId.Value);
                if (moi == null)
                    return P5KetQua.Loi("Lớp đích không còn tồn tại.");
                var lich = await _db.LichRanhHocViens.AsNoTracking()
                    .Where(x => x.HocVienId == hocVienId).ToListAsync();
                danhGia = await DanhGiaLopAsync(hocVienId, hv.TrinhDoId.Value,
                    hd, moi, lich, ngay);
                if (!danhGia.DuDieuKien)
                    return P5KetQua.Loi("Không thể chuyển lớp: " + string.Join(" ", danhGia.LyDoKhongDat));
                if (danhGia.BuoiTheoLichDaChot > 0 && !xacNhanBai)
                    return P5KetQua.Loi("Lớp đích đang học dở, cần xác nhận đã đối chiếu bài còn thiếu.");
            }

            cu.NgayRa = ngay;
            cu.UpdatedAt = luc;
            await _db.SaveChangesAsync(); // Giai phong unique filter cua thanh vien lop cu TRUOC khi insert moi.
            ThanhVienLop? tvMoi = null;
            if (moi != null)
            {
                tvMoi = new ThanhVienLop
                {
                    HocVienId = hocVienId, LopHocId = moi.Id,
                    NgayVao = ngay, CreatedAt = luc
                };
                _db.ThanhVienLops.Add(tvMoi);
                await _db.SaveChangesAsync();
            }
            _db.NhatKyThaoTacs.Add(new NhatKyThaoTac
            {
                NguoiThucHienId = actorId,
                HanhDong = moi == null ? "P5 - Kết thúc lớp chính, chưa có lớp" :
                    "P5 - Chuyển học viên sang lớp khác",
                DoiTuong = "thanh_vien_lop",
                MaDoiTuong = cu.Id.ToString(), ThoiDiem = luc,
                ChiTiet = JsonSerializer.Serialize(new
                {
                    hocVienId, thanhVienCuId = cu.Id,
                    lopCuId = cu.LopHocId, ngayVaoCu = cu.NgayVao,
                    ngayRaCu = ngay, thanhVienMoiId = tvMoi?.Id,
                    lopMoiId = moi?.Id, ngayVaoMoi = tvMoi?.NgayVao,
                    hopDongId = hd.Id, xacNhanLich,
                    xacNhanBai, baiConThieu = danhGia?.BaiConThieu,
                    buoiDaChot = danhGia?.BuoiTheoLichDaChot,
                    lyDoKhongTheTiepTuc = lyDo
                })
            });
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return moi == null ?
                P5KetQua.Dat("Đã kết thúc giai đoạn lớp cũ, giữ lịch sử. Học viên hiện chưa có lớp; xếp lại qua P1. Kiểm tra đề xuất đóng lớp cũ tại P5.") :
                P5KetQua.Dat("Đã chuyển lớp trong một transaction, giữ lịch sử và nhật ký. Nếu còn bài thiếu, NVĐT xếp học bù qua UC4/P2. Kiểm tra đề xuất đóng lớp cũ tại P5.");
        }
        catch (DbUpdateException ex)
        {
            _logger.LogWarning(ex, "P5: rang buoc CSDL tu choi ghi {HocVienId}", hocVienId);
            return P5KetQua.Loi("CSDL từ chối vì dữ liệu đã thay đổi hoặc vi phạm ràng buộc; không ghi chuyển lớp.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "P5: khong ghi duoc chuyen lop {HocVienId}", hocVienId);
            return P5KetQua.Loi("Không thể chuyển lớp; transaction chưa xác nhận lưu. Chụp lỗi gửi kiểm tra.");
        }
    }

    public Task<P5KetQua> ChuyenAsync(P5ChuyenLopNhapVm vm, long actorId) =>
        !vm.XacNhanChuyen ? Task.FromResult(P5KetQua.Loi("Cần xác nhận chuyển lớp.")) :
            ThucHienAsync(vm.HocVienId, vm.ThanhVienLopCuId, vm.LopMoiId,
                vm.NgayChuyen, vm.XacNhanLichRanh, vm.XacNhanBaiConThieu,
                null, actorId);

    public Task<P5KetQua> RoiLopAsync(P5RoiLopNhapVm vm, long actorId) =>
        !vm.XacNhanKhongCoLop ? Task.FromResult(P5KetQua.Loi("Cần xác nhận học viên không thể tiếp tục ở lớp cũ.")) :
            ThucHienAsync(vm.HocVienId, vm.ThanhVienLopCuId, null,
                vm.NgayRa, false, false, vm.LyDo, actorId);
}
