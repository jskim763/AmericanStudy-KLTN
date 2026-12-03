using System.Data;
using System.Text.Json;
using AmericanStudy.Web.Data;
using AmericanStudy.Web.Models.Entities;
using AmericanStudy.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace AmericanStudy.Web.Services;

public sealed record Uc2KetQua(bool ThanhCong, string ThongBao)
{
    public static Uc2KetQua Dat(string thongBao) => new(true, thongBao);
    public static Uc2KetQua Loi(string thongBao) => new(false, thongBao);
}

// UC2 / FR07, FR48. Chi chay tren DB da co schema 5.3.2.
// KHONG thay doi DbContext, khong yeu cau migration, khong su dung SQL DDL.
public sealed class Uc2DanhMucService
{
    private readonly AmericanStudyDbContext _db;
    private readonly TrainingTestClock _testClock;
    private readonly ILogger<Uc2DanhMucService> _logger;

    public Uc2DanhMucService(AmericanStudyDbContext db, ILogger<Uc2DanhMucService> logger,
        TrainingTestClock testClock)
    {
        _db = db;
        _logger = logger;
        _testClock = testClock;
    }

    private static string S(string? value) => (value ?? "").Trim();
    private static bool R(byte value) => value > 0;

    private async Task<Uc2KetQua> GhiAsync(
        long actorId, string hanhDong, string doiTuong,
        Func<Task<(string? Loi, long MaDoiTuong, object? ChiTiet)>> thayDoi)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            var (loi, ma, chiTiet) = await thayDoi();
            if (loi != null)
                return Uc2KetQua.Loi(loi);

            await _db.SaveChangesAsync();
            _db.NhatKyThaoTacs.Add(new NhatKyThaoTac
            {
                NguoiThucHienId = actorId,
                HanhDong = hanhDong,
                DoiTuong = doiTuong,
                MaDoiTuong = ma.ToString(),
                ThoiDiem = _testClock.BusinessNowVn,
                ChiTiet = JsonSerializer.Serialize(chiTiet)
            });
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return Uc2KetQua.Dat("Đã lưu thành công.");
        }
        catch (DbUpdateException ex)
        {
            _logger.LogWarning(ex, "UC2: database tu choi ghi {DoiTuong}", doiTuong);
            return Uc2KetQua.Loi("Dữ liệu trùng hoặc đang được sử dụng; thao tác không được lưu.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "UC2: khong the ghi {DoiTuong}", doiTuong);
            return Uc2KetQua.Loi("Không thể lưu dữ liệu. Vui lòng kiểm tra lại và thử sau.");
        }
    }

    private Task<bool> DaCoLopAsync(long chuongTrinhId) =>
        _db.LopHocs.IgnoreQueryFilters().AnyAsync(x => x.TrinhDo.ChuongTrinhId == chuongTrinhId);

    // NFR04: tao chuong trinh + ky nang ban dau + trinh do CUOI trong mot transaction.
    public Task<Uc2KetQua> TaoChuongTrinhAsync(Uc2TaoChuongTrinhVm vm, long actorId) =>
        GhiAsync(actorId, "Tạo chương trình đào tạo", "chuong_trinh", async () =>
        {
            var ma = S(vm.MaChuongTrinh).ToUpperInvariant();
            var ten = S(vm.TenChuongTrinh);
            var maKyNang = S(vm.MaKyNang).ToUpperInvariant();
            var tenKyNang = S(vm.TenKyNang);
            var tenTrinhDo = S(vm.TenTrinhDo);
            if (ma.Length is 0 or > 20 || ten.Length is 0 or > 100 ||
                maKyNang.Length is 0 or > 20 || tenKyNang.Length is 0 or > 100 ||
                tenTrinhDo.Length is 0 or > 50 || !R(vm.ThuTuKyNang) ||
                !R(vm.ThuTuTrinhDo) || !R(vm.SoBuoiChuan))
                return ("Thiếu hoặc sai thông tin chương trình ban đầu.", 0L, (object?)null);

            if (await _db.ChuongTrinhs.AnyAsync(c => c.MaChuongTrinh == ma || c.TenChuongTrinh == ten))
                return ("Mã hoặc tên chương trình đã tồn tại.", 0L, (object?)null);

            var chuongTrinh = new ChuongTrinh
            {
                MaChuongTrinh = ma,
                TenChuongTrinh = ten,
                CreatedAt = _testClock.BusinessNowVn
            };
            _db.ChuongTrinhs.Add(chuongTrinh);
            await _db.SaveChangesAsync();
            _db.KyNangs.Add(new KyNang
            {
                ChuongTrinhId = chuongTrinh.Id,
                MaKyNang = maKyNang,
                TenKyNang = tenKyNang,
                ThuTu = vm.ThuTuKyNang,
                CreatedAt = _testClock.BusinessNowVn
            });
            _db.TrinhDos.Add(new TrinhDo
            {
                ChuongTrinhId = chuongTrinh.Id,
                TenTrinhDo = tenTrinhDo,
                ThuTu = vm.ThuTuTrinhDo,
                SoBuoiChuan = vm.SoBuoiChuan,
                LaTrinhDoCuoi = true,
                CreatedAt = _testClock.BusinessNowVn
            });
            return (null, chuongTrinh.Id, (object?)new { ma, ten, maKyNang, tenTrinhDo });
        });

    public Task<Uc2KetQua> SuaChuongTrinhAsync(Uc2SuaChuongTrinhVm vm, long actorId) =>
        GhiAsync(actorId, "Sửa chương trình đào tạo", "chuong_trinh", async () =>
        {
            var c = await _db.ChuongTrinhs.FindAsync(vm.Id);
            if (c == null) return ("Không tìm thấy chương trình.", 0L, (object?)null);
            var ma = S(vm.MaChuongTrinh).ToUpperInvariant();
            var ten = S(vm.TenChuongTrinh);
            if (ma.Length is 0 or > 20 || ten.Length is 0 or > 100)
                return ("Mã hoặc tên chương trình không hợp lệ.", 0L, (object?)null);
            if (await _db.ChuongTrinhs.AnyAsync(x => x.Id != c.Id &&
                (x.MaChuongTrinh == ma || x.TenChuongTrinh == ten)))
                return ("Mã hoặc tên chương trình đã được sử dụng.", 0L, (object?)null);
            // Khong doi ma chuong trinh khi da co lop hoac hop dong,
            // vi ma duoc su dung cho tra cuu / bao cao nghiep vu.
            if (ma != c.MaChuongTrinh &&
                (await DaCoLopAsync(c.Id) ||
                 await _db.HopDongs.IgnoreQueryFilters().AnyAsync(x => x.ChuongTrinhId == c.Id)))
                return ("Chương trình đã có lớp hoặc hợp đồng: chỉ được sửa tên, không đổi mã.", 0L, (object?)null);
            var cu = new { c.MaChuongTrinh, c.TenChuongTrinh };
            c.MaChuongTrinh = ma;
            c.TenChuongTrinh = ten;
            c.UpdatedAt = _testClock.BusinessNowVn;
            return (null, c.Id, (object?)new { cu, moi = new { ma, ten } });
        });

    public Task<Uc2KetQua> ThemKyNangAsync(Uc2ThemKyNangVm vm, long actorId) =>
        GhiAsync(actorId, "Thêm kỹ năng", "ky_nang", async () =>
        {
            if (!await _db.ChuongTrinhs.AnyAsync(x => x.Id == vm.ChuongTrinhId))
                return ("Chương trình không tồn tại.", 0L, (object?)null);
            // Tam ap dung phuong an an toan, muc 11 TL v2.4 hc3 CHUA CHOT.
            if (await DaCoLopAsync(vm.ChuongTrinhId))
                return ("Chương trình đã có lớp: tạm khóa thêm kỹ năng, chờ chốt nghiệp vụ.", 0L, (object?)null);
            var ma = S(vm.MaKyNang).ToUpperInvariant();
            var ten = S(vm.TenKyNang);
            if (ma.Length is 0 or > 20 || ten.Length is 0 or > 100 || !R(vm.ThuTu))
                return ("Thông tin kỹ năng không hợp lệ.", 0L, (object?)null);
            if (await _db.KyNangs.AnyAsync(x => x.ChuongTrinhId == vm.ChuongTrinhId &&
                (x.MaKyNang == ma || x.TenKyNang == ten)))
                return ("Mã hoặc tên kỹ năng đã tồn tại trong chương trình.", 0L, (object?)null);
            var k = new KyNang { ChuongTrinhId = vm.ChuongTrinhId,
                MaKyNang = ma, TenKyNang = ten, ThuTu = vm.ThuTu,
                CreatedAt = _testClock.BusinessNowVn };
            _db.KyNangs.Add(k);
            await _db.SaveChangesAsync();
            return (null, k.Id, (object?)new { vm.ChuongTrinhId, ma, ten, vm.ThuTu });
        });

    public Task<Uc2KetQua> SuaTenKyNangAsync(Uc2SuaTenKyNangVm vm, long actorId) =>
        GhiAsync(actorId, "Sửa tên kỹ năng", "ky_nang", async () =>
        {
            var k = await _db.KyNangs.FindAsync(vm.Id);
            if (k == null || k.ChuongTrinhId != vm.ChuongTrinhId)
                return ("Kỹ năng không thuộc chương trình này.", 0L, (object?)null);
            var ten = S(vm.TenKyNang);
            if (ten.Length is 0 or > 100)
                return ("Tên kỹ năng phải có 1–100 ký tự.", 0L, (object?)null);
            if (await _db.KyNangs.AnyAsync(x => x.ChuongTrinhId == vm.ChuongTrinhId &&
                x.Id != vm.Id && x.TenKyNang == ten))
                return ("Tên kỹ năng trùng trong chương trình.", 0L, (object?)null);
            var tenCu = k.TenKyNang;
            k.TenKyNang = ten;
            k.UpdatedAt = _testClock.BusinessNowVn;
            return (null, k.Id, (object?)new { tenCu, tenMoi = ten });
        });

    public Task<Uc2KetQua> XoaKyNangAsync(long id, long actorId) =>
        GhiAsync(actorId, "Xóa kỹ năng chưa sử dụng", "ky_nang", async () =>
        {
            var k = await _db.KyNangs.FindAsync(id);
            if (k == null) return ("Không tìm thấy kỹ năng.", 0L, (object?)null);
            if (await DaCoLopAsync(k.ChuongTrinhId))
                return ("Chương trình đã có lớp, không được xóa kỹ năng trong phương án tạm.", 0L, (object?)null);
            if (await _db.KyNangs.CountAsync(x => x.ChuongTrinhId == k.ChuongTrinhId) < 2)
                return ("Mỗi chương trình phải còn ít nhất một kỹ năng.", 0L, (object?)null);
            if (await _db.BaiHocs.IgnoreQueryFilters().AnyAsync(x => x.KyNangId == id) ||
                await _db.CaHocs.IgnoreQueryFilters().AnyAsync(x => x.KyNangId == id) ||
                await _db.PhanCongGiangDays.IgnoreQueryFilters().AnyAsync(x => x.KyNangId == id) ||
                await _db.GiangViens.IgnoreQueryFilters().AnyAsync(x => x.KyNangId == id))
                return ("Kỹ năng đã được tham chiếu, không thể xóa.", 0L, (object?)null);
            _db.KyNangs.Remove(k);
            return (null, id, (object?)new { k.ChuongTrinhId, k.MaKyNang, k.TenKyNang });
        });

    public Task<Uc2KetQua> ThemTrinhDoAsync(Uc2ThemTrinhDoVm vm, long actorId) =>
        GhiAsync(actorId, "Thêm trình độ", "trinh_do", async () =>
        {
            if (!await _db.ChuongTrinhs.AnyAsync(x => x.Id == vm.ChuongTrinhId))
                return ("Không tìm thấy chương trình.", 0L, (object?)null);
            var ten = S(vm.TenTrinhDo);
            if (ten.Length is 0 or > 50 || !R(vm.ThuTu) || !R(vm.SoBuoiChuan))
                return ("Thông tin trình độ không hợp lệ.", 0L, (object?)null);
            if (await _db.TrinhDos.AnyAsync(x => x.ChuongTrinhId == vm.ChuongTrinhId &&
                (x.TenTrinhDo == ten || x.ThuTu == vm.ThuTu)))
                return ("Trùng tên hoặc thứ tự trình độ trong chương trình.", 0L, (object?)null);
            // Trinh do cuoi phai co thu tu lon nhat trong chuong trinh.
            // Trinh do them moi mac dinh KHONG phai trinh do cuoi.
            var trinhDoCuoi = await _db.TrinhDos.AsNoTracking()
                .SingleOrDefaultAsync(x => x.ChuongTrinhId == vm.ChuongTrinhId && x.LaTrinhDoCuoi);
            if (trinhDoCuoi == null)
                return ("Chương trình chưa có trình độ cuối; cần kiểm tra danh mục.", 0L, (object?)null);
            if (vm.ThuTu >= trinhDoCuoi.ThuTu)
                return ("Trình độ mới phải có thứ tự nhỏ hơn trình độ cuối. Hãy tăng thứ tự của trình độ cuối trước nếu cần.", 0L, (object?)null);
            var t = new TrinhDo { ChuongTrinhId = vm.ChuongTrinhId,
                TenTrinhDo = ten, ThuTu = vm.ThuTu, SoBuoiChuan = vm.SoBuoiChuan,
                LaTrinhDoCuoi = false, CreatedAt = _testClock.BusinessNowVn };
            _db.TrinhDos.Add(t);
            await _db.SaveChangesAsync();
            return (null, t.Id, (object?)new { vm.ChuongTrinhId, ten, vm.ThuTu, vm.SoBuoiChuan });
        });

    public Task<Uc2KetQua> SuaTrinhDoAsync(Uc2SuaTrinhDoVm vm, long actorId) =>
        GhiAsync(actorId, "Sửa trình độ", "trinh_do", async () =>
        {
            var t = await _db.TrinhDos.FindAsync(vm.Id);
            if (t == null || t.ChuongTrinhId != vm.ChuongTrinhId)
                return ("Không tìm thấy trình độ của chương trình.", 0L, (object?)null);
            var ten = S(vm.TenTrinhDo);
            if (ten.Length is 0 or > 50 || !R(vm.ThuTu) || !R(vm.SoBuoiChuan))
                return ("Thông tin trình độ không hợp lệ.", 0L, (object?)null);
            if (await _db.TrinhDos.AnyAsync(x => x.ChuongTrinhId == t.ChuongTrinhId &&
                x.Id != t.Id && (x.TenTrinhDo == ten || x.ThuTu == vm.ThuTu)))
                return ("Tên hoặc thứ tự đã có trong chương trình.", 0L, (object?)null);
            bool daCoLop = await _db.LopHocs.IgnoreQueryFilters().AnyAsync(x => x.TrinhDoId == t.Id);
            if (daCoLop && (t.ThuTu != vm.ThuTu || t.SoBuoiChuan != vm.SoBuoiChuan))
                return ("Trình độ đã có lớp: không sửa thứ tự hoặc số buổi chuẩn.", 0L, (object?)null);
            if (await _db.BaiHocs.IgnoreQueryFilters().AnyAsync(x => x.TrinhDoId == t.Id &&
                x.SoThuTu > vm.SoBuoiChuan))
                return ("Số buổi chuẩn mới nhỏ hơn số thứ tự một bài đã có.", 0L, (object?)null);
            var thuTuCuoi = await _db.TrinhDos.AsNoTracking()
                .Where(x => x.ChuongTrinhId == t.ChuongTrinhId && x.LaTrinhDoCuoi)
                .Select(x => (byte?)x.ThuTu).SingleOrDefaultAsync();
            if (!thuTuCuoi.HasValue)
                return ("Chương trình chưa có trình độ cuối; cần kiểm tra danh mục.", 0L, (object?)null);
            if (t.LaTrinhDoCuoi)
            {
                bool coTrinhDoDungSau = await _db.TrinhDos.AsNoTracking().AnyAsync(x =>
                    x.ChuongTrinhId == t.ChuongTrinhId && x.Id != t.Id && x.ThuTu >= vm.ThuTu);
                if (coTrinhDoDungSau)
                    return ("Trình độ cuối phải đứng sau tất cả trình độ khác.", 0L, (object?)null);
            }
            else if (vm.ThuTu >= thuTuCuoi.Value)
                return ("Trình độ thường phải đứng trước trình độ cuối.", 0L, (object?)null);
            var cu = new { t.TenTrinhDo, t.ThuTu, t.SoBuoiChuan };
            t.TenTrinhDo = ten;
            t.ThuTu = vm.ThuTu;
            t.SoBuoiChuan = vm.SoBuoiChuan;
            t.UpdatedAt = _testClock.BusinessNowVn;
            return (null, t.Id, (object?)new { cu, moi = new { ten, vm.ThuTu, vm.SoBuoiChuan } });
        });

    public Task<Uc2KetQua> DatTrinhDoCuoiAsync(long id, long actorId) =>
        GhiAsync(actorId, "Đặt trình độ cuối", "trinh_do", async () =>
        {
            var t = await _db.TrinhDos.FindAsync(id);
            if (t == null) return ("Không tìm thấy trình độ.", 0L, (object?)null);
            if (t.LaTrinhDoCuoi)
                return (null, id, (object?)new { khongDoi = true });
            if (await DaCoLopAsync(t.ChuongTrinhId))
                return ("Chương trình đã có lớp: không đổi trình độ cuối vì ảnh hưởng lịch học.", 0L, (object?)null);
            // Khong bien trinh do co bai (ke ca bai da xoa mem) thanh Advanced.
            if (await _db.BaiHocs.IgnoreQueryFilters().AnyAsync(x => x.TrinhDoId == t.Id))
                return ("Trình độ đã có bài học: không thể đặt làm trình độ cuối.", 0L, (object?)null);
            var cu = await _db.TrinhDos.SingleOrDefaultAsync(x =>
                x.ChuongTrinhId == t.ChuongTrinhId && x.LaTrinhDoCuoi);
            if (cu == null) return ("Dữ liệu đang thiếu trình độ cuối; cần kiểm kê trước.", 0L, (object?)null);
            // Neu dat cuoi cho trinh do hien dang dung truoc Advanced: hoan doi THU TU
            // voi trinh do cuoi cu de van giu thu tu cuoi la lon nhat.
            // UNIQUE (chuong_trinh_id, thu_tu) => can ba lan Save voi thu tu tam.
            byte thuTuMoiCu = t.ThuTu;
            byte thuTuCuCu = cu.ThuTu;
            if (thuTuMoiCu != thuTuCuCu)
            {
                var used = await _db.TrinhDos.AsNoTracking()
                    .Where(x => x.ChuongTrinhId == t.ChuongTrinhId)
                    .Select(x => x.ThuTu).ToListAsync();
                var temp = Enumerable.Range(1, 255).FirstOrDefault(x => !used.Contains((byte)x));
                if (temp == 0)
                    return ("Không còn thứ tự tạm trống để chuyển trình độ cuối an toàn.", 0L, (object?)null);
                t.ThuTu = (byte)temp;
                await _db.SaveChangesAsync();
                cu.ThuTu = thuTuMoiCu;
                cu.UpdatedAt = _testClock.BusinessNowVn;
                await _db.SaveChangesAsync();
                t.ThuTu = thuTuCuCu;
                await _db.SaveChangesAsync();
            }
            // UNIQUE loc chi cho phep 1 dong la_trinh_do_cuoi=1.
            // Transaction: ha co cu va SaveChanges TRUOC khi bat co moi.
            cu.LaTrinhDoCuoi = false;
            cu.UpdatedAt = _testClock.BusinessNowVn;
            await _db.SaveChangesAsync();
            t.LaTrinhDoCuoi = true;
            t.UpdatedAt = _testClock.BusinessNowVn;
            return (null, t.Id, (object?)new
            {
                truoc = cu.Id, sau = t.Id,
                thuTuCu = thuTuMoiCu, thuTuMoi = t.ThuTu
            });
        });

    public Task<Uc2KetQua> ThemThanhPhanAsync(Uc2ThemThanhPhanVm vm, long actorId) =>
        GhiAsync(actorId, "Thêm thành phần đánh giá", "thanh_phan_danh_gia", async () =>
        {
            if (!await _db.ChuongTrinhs.AnyAsync(x => x.Id == vm.ChuongTrinhId))
                return ("Không tìm thấy chương trình.", 0L, (object?)null);
            var ma = S(vm.MaThanhPhan).ToUpperInvariant();
            var ten = S(vm.TenThanhPhan);
            if (ma.Length is 0 or > 20 || ten.Length is 0 or > 100 || !R(vm.ThuTu))
                return ("Thông tin thành phần đánh giá không hợp lệ.", 0L, (object?)null);
            if (await _db.ThanhPhanDanhGias.AnyAsync(x => x.ChuongTrinhId == vm.ChuongTrinhId &&
                (x.MaThanhPhan == ma || x.TenThanhPhan == ten || x.ThuTu == vm.ThuTu)))
                return ("Mã, tên hoặc thứ tự thành phần đã tồn tại trong chương trình.", 0L, (object?)null);
            var p = new ThanhPhanDanhGia { ChuongTrinhId = vm.ChuongTrinhId,
                MaThanhPhan = ma, TenThanhPhan = ten, ThuTu = vm.ThuTu };
            _db.ThanhPhanDanhGias.Add(p);
            await _db.SaveChangesAsync();
            return (null, p.Id, (object?)new { vm.ChuongTrinhId, ma, ten, vm.ThuTu });
        });

    public Task<Uc2KetQua> SuaThanhPhanAsync(Uc2SuaThanhPhanVm vm, long actorId) =>
        GhiAsync(actorId, "Sửa thành phần đánh giá", "thanh_phan_danh_gia", async () =>
        {
            var p = await _db.ThanhPhanDanhGias.FindAsync(vm.Id);
            if (p == null || p.ChuongTrinhId != vm.ChuongTrinhId)
                return ("Không tìm thấy thành phần thuộc chương trình này.", 0L, (object?)null);
            var ten = S(vm.TenThanhPhan);
            if (ten.Length is 0 or > 100 || !R(vm.ThuTu))
                return ("Tên hoặc thứ tự không hợp lệ.", 0L, (object?)null);
            if (await _db.ThanhPhanDanhGias.AnyAsync(x => x.ChuongTrinhId == p.ChuongTrinhId &&
                x.Id != p.Id && x.TenThanhPhan == ten))
                return ("Tên thành phần bị trùng trong chương trình.", 0L, (object?)null);
            var oldName = p.TenThanhPhan;
            var oldOrder = p.ThuTu;
            p.TenThanhPhan = ten;
            if (vm.ThuTu != oldOrder)
            {
                var other = await _db.ThanhPhanDanhGias.SingleOrDefaultAsync(x =>
                    x.ChuongTrinhId == p.ChuongTrinhId && x.Id != p.Id && x.ThuTu == vm.ThuTu);
                if (other == null)
                {
                    p.ThuTu = vm.ThuTu;
                }
                else
                {
                    // K31: doi cho thu tu phai qua gia tri tam va SAVE ba lan,
                    // neu khong UNIQUE (chuong_trinh_id, thu_tu) se bao loi.
                    var used = await _db.ThanhPhanDanhGias
                        .Where(x => x.ChuongTrinhId == p.ChuongTrinhId)
                        .Select(x => x.ThuTu).ToListAsync();
                    var temp = Enumerable.Range(1, 255).FirstOrDefault(x => !used.Contains((byte)x));
                    if (temp == 0)
                        return ("Không còn thứ tự tạm trống để hoán đổi an toàn.", 0L, (object?)null);
                    p.ThuTu = (byte)temp;
                    await _db.SaveChangesAsync();
                    other.ThuTu = oldOrder;
                    await _db.SaveChangesAsync();
                    p.ThuTu = vm.ThuTu;
                }
            }
            return (null, p.Id, (object?)new
            {
                tenCu = oldName, tenMoi = ten,
                thuTuCu = oldOrder, thuTuMoi = vm.ThuTu
            });
        });

    public Task<Uc2KetQua> XoaThanhPhanAsync(long id, long actorId) =>
        GhiAsync(actorId, "Xóa thành phần đánh giá chưa sử dụng", "thanh_phan_danh_gia", async () =>
        {
            var p = await _db.ThanhPhanDanhGias.FindAsync(id);
            if (p == null) return ("Không tìm thấy thành phần.", 0L, (object?)null);
            if (await _db.ChiTietKetQuaDanhGias.AnyAsync(x => x.ThanhPhanDanhGiaId == id))
                return ("Thành phần đã có điểm: chỉ được sửa tên, thứ tự; không được xóa.", 0L, (object?)null);
            _db.ThanhPhanDanhGias.Remove(p);
            return (null, id, (object?)new { p.ChuongTrinhId, p.MaThanhPhan, p.TenThanhPhan });
        });

    public Task<Uc2KetQua> TaoBaiHocAsync(Uc2BaiHocVm vm, long actorId) =>
        GhiAsync(actorId, "Tạo bài học", "bai_hoc", async () =>
        {
            var check = await KiemTraBaiHocAsync(vm, null);
            if (check != null) return (check, 0L, (object?)null);
            var b = new BaiHoc { TrinhDoId = vm.TrinhDoId, KyNangId = vm.KyNangId,
                SoThuTu = vm.SoThuTu, TenBai = S(vm.TenBai),
                NoiDungChuan = S(vm.NoiDungChuan) is { Length: > 0 } nd ? nd : null,
                CreatedAt = _testClock.BusinessNowVn };
            _db.BaiHocs.Add(b);
            await _db.SaveChangesAsync();
            return (null, b.Id, (object?)new { b.TrinhDoId, b.KyNangId, b.SoThuTu, b.TenBai });
        });

    public Task<Uc2KetQua> SuaBaiHocAsync(Uc2BaiHocVm vm, long actorId) =>
        GhiAsync(actorId, "Sửa bài học", "bai_hoc", async () =>
        {
            var b = await _db.BaiHocs.FindAsync(vm.Id);
            if (b == null) return ("Không tìm thấy bài học.", 0L, (object?)null);
            var check = await KiemTraBaiHocAsync(vm, vm.Id);
            if (check != null) return (check, 0L, (object?)null);
            // Bai da gan vao buoi hoac luot hoc bu: khoa trinh do/ky nang/so thu tu,
            // de lich su va bai muc tieu khong bi thay doi ngu nghia.
            bool daDung = await _db.BuoiHocs.IgnoreQueryFilters().AnyAsync(x => x.BaiHocId == b.Id) ||
                await _db.LuotThamDus.IgnoreQueryFilters().AnyAsync(x => x.BaiHocMucTieuId == b.Id);
            if (daDung && (b.TrinhDoId != vm.TrinhDoId || b.KyNangId != vm.KyNangId || b.SoThuTu != vm.SoThuTu))
                return ("Bài đã được sử dụng: chỉ sửa tên hoặc nội dung chuẩn.", 0L, (object?)null);
            var cu = new { b.TrinhDoId, b.KyNangId, b.SoThuTu, b.TenBai, b.NoiDungChuan };
            b.TrinhDoId = vm.TrinhDoId;
            b.KyNangId = vm.KyNangId;
            b.SoThuTu = vm.SoThuTu;
            b.TenBai = S(vm.TenBai);
            b.NoiDungChuan = S(vm.NoiDungChuan) is { Length: > 0 } nd ? nd : null;
            b.UpdatedAt = _testClock.BusinessNowVn;
            return (null, b.Id, (object?)new { cu, moi = new { b.TrinhDoId, b.KyNangId, b.SoThuTu, b.TenBai, b.NoiDungChuan } });
        });

    public Task<Uc2KetQua> XoaMemBaiHocAsync(long id, long actorId) =>
        GhiAsync(actorId, "Xóa mềm bài học chưa sử dụng", "bai_hoc", async () =>
        {
            var b = await _db.BaiHocs.FindAsync(id);
            if (b == null) return ("Không tìm thấy bài học.", 0L, (object?)null);
            if (await _db.BuoiHocs.IgnoreQueryFilters().AnyAsync(x => x.BaiHocId == id) ||
                await _db.LuotThamDus.IgnoreQueryFilters().AnyAsync(x => x.BaiHocMucTieuId == id))
                return ("Bài đã liên kết với buổi/lượt học: không được xóa mềm.", 0L, (object?)null);
            b.DeletedAt = _testClock.BusinessNowVn;
            b.UpdatedAt = _testClock.BusinessNowVn;
            return (null, b.Id, (object?)new { b.TrinhDoId, b.KyNangId, b.SoThuTu, b.TenBai });
        });

    private async Task<string?> KiemTraBaiHocAsync(Uc2BaiHocVm vm, long? exceptId)
    {
        var t = await _db.TrinhDos.AsNoTracking().SingleOrDefaultAsync(x => x.Id == vm.TrinhDoId);
        var k = await _db.KyNangs.AsNoTracking().SingleOrDefaultAsync(x => x.Id == vm.KyNangId);
        if (t == null || k == null) return "Trình độ hoặc kỹ năng không tồn tại.";
        if (t.LaTrinhDoCuoi) return "Trình độ cuối (Advanced) không có danh mục bài.";
        if (t.ChuongTrinhId != k.ChuongTrinhId)
            return "Kỹ năng phải thuộc chương trình của trình độ (K25).";
        if (vm.SoThuTu == 0 || vm.SoThuTu > t.SoBuoiChuan)
            return $"Số bài phải từ 1 đến {t.SoBuoiChuan}.";
        if (S(vm.TenBai).Length is 0 or > 200)
            return "Tên bài học phải có 1–200 ký tự.";
        if (await _db.BaiHocs.AnyAsync(x => x.TrinhDoId == vm.TrinhDoId &&
            x.KyNangId == vm.KyNangId && x.SoThuTu == vm.SoThuTu &&
            (!exceptId.HasValue || x.Id != exceptId.Value)))
            return "Đã có bài mang số thứ tự này trong trình độ và kỹ năng.";
        return null;
    }

    // D17 - danh sach bo ba trinh do/ky nang dang thieu bai 1..so_buoi_chuan.
    public async Task<List<Uc2TrinhDoKyNangThieuBaiVm>> D17Async(long? chuongTrinhId = null)
    {
        var trinhDos = await _db.TrinhDos.AsNoTracking()
            .Include(x => x.ChuongTrinh)
            .Where(x => !x.LaTrinhDoCuoi &&
                (!chuongTrinhId.HasValue || x.ChuongTrinhId == chuongTrinhId.Value))
            .OrderBy(x => x.ChuongTrinhId).ThenBy(x => x.ThuTu).ToListAsync();
        var kyNangs = await _db.KyNangs.AsNoTracking()
            .OrderBy(x => x.ThuTu).ThenBy(x => x.MaKyNang).ToListAsync();
        var trinhDoIds = trinhDos.Select(x => x.Id).ToList();
        var daCo = await _db.BaiHocs.AsNoTracking()
            .Where(x => trinhDoIds.Contains(x.TrinhDoId))
            .Select(x => new { x.TrinhDoId, x.KyNangId, x.SoThuTu }).ToListAsync();
        var result = new List<Uc2TrinhDoKyNangThieuBaiVm>();
        foreach (var t in trinhDos)
        foreach (var k in kyNangs.Where(x => x.ChuongTrinhId == t.ChuongTrinhId))
        {
            var co = daCo.Where(x => x.TrinhDoId == t.Id && x.KyNangId == k.Id)
                .Select(x => (int)x.SoThuTu).Where(n => n >= 1 && n <= t.SoBuoiChuan).ToHashSet();
            var thieu = Enumerable.Range(1, t.SoBuoiChuan).Where(n => !co.Contains(n)).ToList();
            result.Add(new Uc2TrinhDoKyNangThieuBaiVm
            {
                TrinhDoId = t.Id, KyNangId = k.Id,
                ChuongTrinh = t.ChuongTrinh.TenChuongTrinh,
                TrinhDo = t.TenTrinhDo, KyNang = k.TenKyNang,
                SoBaiCanCo = t.SoBuoiChuan, SoBaiDaCo = co.Count,
                BaiConThieu = string.Join(", ", thieu)
            });
        }
        return result;
    }
}
