using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AmericanStudy.Web.Data;
using AmericanStudy.Web.Models.Entities;
using AmericanStudy.Web.ViewModels;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace AmericanStudy.Web.Services;

// A1 / UC2: 15 lines -> read-only preview -> one atomic insert + audit.
// No SQL scripts, no migrations, and no overwriting existing lessons.
public sealed class Uc2NhapNhanhBaiHocService
{
    private readonly AmericanStudyDbContext _db;
    private readonly TrainingTestClock _testClock;
    private readonly ILogger<Uc2NhapNhanhBaiHocService> _logger;
    private readonly ITimeLimitedDataProtector _protector;

    public Uc2NhapNhanhBaiHocService(
        AmericanStudyDbContext db,
        ILogger<Uc2NhapNhanhBaiHocService> logger,
        IDataProtectionProvider protection, TrainingTestClock testClock)
    {
        _db = db;
        _testClock = testClock;
        _logger = logger;
        _protector = protection.CreateProtector("AmericanStudy.UC2.A1.NhapNhanh15Bai.v1")
            .ToTimeLimitedDataProtector();
    }

    private sealed class BaiDangCo
    {
        public long Id { get; set; }
        public byte SoThuTu { get; set; }
        public string TenBai { get; set; } = "";
        public DateTime? DeletedAt { get; set; }
    }

    private sealed record DoiChieu(
        string TenBoBa, List<string> TenBais,
        List<Uc2NhapNhanhDongBaiVm> CacDong, string AnhChup);

    private static string ChuanHoa(string s) => s.Trim().Normalize(NormalizationForm.FormC);

    private static (string? Loi, List<string> TenBais) Doc15Dong(string? raw)
    {
        if (raw == null || raw.Length > 4000)
            return ("Danh sách tên bài không hợp lệ hoặc quá dài.", new());
        var dong = raw.Replace("\r\n", "\n").Replace('\r', '\n')
            .TrimEnd('\n').Split('\n');
        if (dong.Length != 15)
            return ($"Cần đúng 15 dòng tên bài, nhưng bạn đã nhập {dong.Length} dòng.", new());
        var tenBais = new List<string>(15);
        var tenDaNhap = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < 15; i++)
        {
            var ten = ChuanHoa(dong[i]);
            if (ten.Length is < 1 or > 200 || ten.Contains('\t') ||
                ten.Any(c => char.IsControl(c)))
                return ($"Bài số {i + 1}: tên phải có 1–200 ký tự, không chứa tab hoặc ký tự điều khiển.", new());
            if (!tenDaNhap.Add(ten))
                return ($"Tên bài bị trùng trong 15 dòng: '{ten}'.", new());
            tenBais.Add(ten);
        }
        return (null, tenBais);
    }

    private async Task<(string? Loi, DoiChieu? GiaTri)> DoiChieuAsync(Uc2NhapNhanhBaiHocVm vm)
    {
        if (vm.ChuongTrinhId <= 0 || vm.TrinhDoId <= 0 || vm.KyNangId <= 0)
            return ("Hãy chọn chương trình, trình độ và kỹ năng.", null);
        var (loiDong, tenBais) = Doc15Dong(vm.DanhSachTenBai);
        if (loiDong != null) return (loiDong, null);

        var trinhDo = await _db.TrinhDos.AsNoTracking()
            .Include(x => x.ChuongTrinh)
            .SingleOrDefaultAsync(x => x.Id == vm.TrinhDoId);
        var kyNang = await _db.KyNangs.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == vm.KyNangId);
        if (trinhDo == null || kyNang == null ||
            trinhDo.ChuongTrinhId != vm.ChuongTrinhId ||
            kyNang.ChuongTrinhId != vm.ChuongTrinhId)
            return ("Chương trình, trình độ và kỹ năng không khớp nhau.", null);
        if (trinhDo.LaTrinhDoCuoi)
            return ("Advanced không có danh mục bài cố định; không được nhập nhanh.", null);
        if (trinhDo.SoBuoiChuan != 15)
            return ($"Trình độ này có {trinhDo.SoBuoiChuan} buổi chuẩn, không áp dụng chức năng nhập nhanh 15 bài.", null);

        // Read historical rows as well: a soft-deleted slot must not be silently re-created.
        var daCo = await _db.BaiHocs.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.TrinhDoId == vm.TrinhDoId && x.KyNangId == vm.KyNangId)
            .OrderBy(x => x.SoThuTu).ThenBy(x => x.Id)
            .Select(x => new BaiDangCo { Id = x.Id, SoThuTu = x.SoThuTu,
                TenBai = x.TenBai, DeletedAt = x.DeletedAt })
            .ToListAsync();
        var dangCo = daCo.Where(x => x.DeletedAt == null).ToList();
        var rows = new List<Uc2NhapNhanhDongBaiVm>(15);
        for (var i = 0; i < 15; i++)
        {
            var stt = i + 1;
            var ten = tenBais[i];
            var hienTai = dangCo.FirstOrDefault(x => x.SoThuTu == stt);
            if (hienTai != null)
            {
                if (!string.Equals(ChuanHoa(hienTai.TenBai), ten, StringComparison.OrdinalIgnoreCase))
                    return ($"Bài số {stt} đã có tên '{hienTai.TenBai}'. Không thể ghi đè bằng '{ten}'.", null);
                rows.Add(new Uc2NhapNhanhDongBaiVm
                { SoThuTu = stt, TenBai = ten, SeThemMoi = false, TrangThai = "Đã có – giữ nguyên" });
                continue;
            }
            if (daCo.Any(x => x.SoThuTu == stt && x.DeletedAt != null))
                return ($"Bài số {stt} có lịch sử xóa mềm. Cần kiểm tra thủ công, không tự tạo lại.", null);
            if (dangCo.Any(x => string.Equals(ChuanHoa(x.TenBai), ten, StringComparison.OrdinalIgnoreCase)))
                return ($"Tên '{ten}' đã tồn tại ở số bài khác trong trình độ và kỹ năng này.", null);
            rows.Add(new Uc2NhapNhanhDongBaiVm
            { SoThuTu = stt, TenBai = ten, SeThemMoi = true, TrangThai = "Sẽ thêm" });
        }
        // Recheck every historical record on confirm, not just existing active slots.
        var anhChup = Bam(JsonSerializer.Serialize(daCo.Select(x => new
        {
            x.Id, x.SoThuTu, x.TenBai, x.DeletedAt
        })));
        return (null, new DoiChieu(
            $"{trinhDo.ChuongTrinh.TenChuongTrinh} / {trinhDo.TenTrinhDo} / {kyNang.TenKyNang}",
            tenBais, rows, anhChup));
    }

    private static string Bam(string value) => Convert.ToHexString(
        SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    private static string DauVanTay(Uc2NhapNhanhBaiHocVm vm, long actorId, DoiChieu x) =>
        Bam(JsonSerializer.Serialize(new
        {
            actorId, vm.ChuongTrinhId, vm.TrinhDoId, vm.KyNangId,
            TenBais = x.TenBais, x.AnhChup
        }));

    public async Task<string?> XemTruocAsync(Uc2NhapNhanhBaiHocVm vm, long actorId)
    {
        vm.TokenXemTruoc = null;
        vm.CacDong.Clear();
        try
        {
            var (loi, doiChieu) = await DoiChieuAsync(vm);
            if (loi != null) return loi;
            var x = doiChieu!;
            if (!x.CacDong.Any(d => d.SeThemMoi))
                return "Cả 15 bài đã tồn tại với đúng tên. Không có bản ghi mới cần nhập.";
            vm.TenBoBa = x.TenBoBa;
            vm.CacDong = x.CacDong;
            vm.TokenXemTruoc = _protector.Protect(DauVanTay(vm, actorId, x), TimeSpan.FromMinutes(15));
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "UC2 A1: preview unavailable");
            return "Không thể xem trước danh mục bài. Vui lòng kiểm tra kết nối Test.";
        }
    }

    public async Task<Uc2KetQua> XacNhanAsync(Uc2NhapNhanhBaiHocVm vm, long actorId)
    {
        if (string.IsNullOrWhiteSpace(vm.TokenXemTruoc))
            return Uc2KetQua.Loi("Chưa xem trước. Không ghi bất kỳ bài nào.");
        string giaTriDuocDuyet;
        try
        {
            giaTriDuocDuyet = _protector.Unprotect(vm.TokenXemTruoc);
        }
        catch (Exception ex) when (ex is CryptographicException or FormatException)
        {
            return Uc2KetQua.Loi("Phiên xem trước đã hết hạn hoặc không hợp lệ. Hãy xem trước lại.");
        }

        try
        {
            await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var (loi, doiChieu) = await DoiChieuAsync(vm);
            if (loi != null) return Uc2KetQua.Loi(loi);
            var x = doiChieu!;
            if (!string.Equals(giaTriDuocDuyet, DauVanTay(vm, actorId, x), StringComparison.Ordinal))
                return Uc2KetQua.Loi("Danh mục, tên bài hoặc dữ liệu đã đổi sau xem trước. Hãy xem trước lại.");
            var moi = x.CacDong.Where(d => d.SeThemMoi).ToList();
            if (moi.Count == 0)
                return Uc2KetQua.Loi("Không có bài mới cần nhập; không ghi dữ liệu.");

            var now = _testClock.BusinessNowVn;
            var baiMoi = moi.Select(d => new BaiHoc
            {
                TrinhDoId = vm.TrinhDoId,
                KyNangId = vm.KyNangId,
                SoThuTu = checked((byte)d.SoThuTu),
                TenBai = d.TenBai,
                CreatedAt = now
            }).ToList();
            _db.BaiHocs.AddRange(baiMoi);
            await _db.SaveChangesAsync();

            _db.NhatKyThaoTacs.Add(new NhatKyThaoTac
            {
                NguoiThucHienId = actorId,
                HanhDong = "Nhập nhanh bài học (A1)",
                DoiTuong = "bai_hoc",
                MaDoiTuong = $"{vm.TrinhDoId}:{vm.KyNangId}",
                ThoiDiem = now,
                ChiTiet = JsonSerializer.Serialize(new
                {
                    vm.ChuongTrinhId, vm.TrinhDoId, vm.KyNangId,
                    SoBaiThem = baiMoi.Count,
                    SoBaiGiuNguyen = x.CacDong.Count - baiMoi.Count,
                    BaiThem = baiMoi.Select(b => new { b.Id, b.SoThuTu, b.TenBai })
                })
            });
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return Uc2KetQua.Dat($"Đã nhập thành công {baiMoi.Count} bài; {15 - baiMoi.Count} bài đã có được giữ nguyên. Có nhật ký thao tác.");
        }
        catch (DbUpdateException ex)
        {
            _logger.LogWarning(ex, "UC2 A1: database rejected bulk lesson import");
            return Uc2KetQua.Loi("Dữ liệu thay đổi/trùng trong lúc xác nhận. Không nhập nửa danh sách; hãy xem trước lại.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "UC2 A1: bulk lesson import failed");
            return Uc2KetQua.Loi("Không thể nhập nhanh; transaction đã được hủy. Vui lòng xem trước lại.");
        }
    }
}
