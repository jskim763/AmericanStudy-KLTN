using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using AmericanStudy.Web.Models.Entities;
using AmericanStudy.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace AmericanStudy.Web.Services;

// P2 / FR55 (only 1-1 scheduled sessions), FR42 (non-attendance edits after lock).
// FR60 belongs to UC9. Attendance corrections after lock remain out of scope.
public sealed partial class Uc4BuoiHocService
{
    private async Task KhoaLopChoP2Async(long lopId)
    {
        string resource = $"p1:lop:{lopId}";
        await _db.Database.ExecuteSqlInterpolatedAsync($@"
DECLARE @result int;
EXEC @result = sys.sp_getapplock @Resource = {resource},
    @LockMode = N'Exclusive', @LockOwner = N'Transaction', @LockTimeout = 10000;
IF @result < 0 THROW 51141, N'Khong khoa duoc lop de doi gio FR55.', 1;");
    }

    public async Task<Uc4KetQua> DoiGioMotMotAsync(long id, DateOnly ngayMoi,
        TimeOnly gioBatDauMoi, TimeOnly gioKetThucMoi, long actorId)
    {
        if (id <= 0 || ngayMoi.Year < 2020 || gioBatDauMoi >= gioKetThucMoi ||
            ngayMoi.ToDateTime(gioBatDauMoi) <= LucNayVN())
            return Uc4KetQua.Loi("Ngày và giờ mới phải hợp lệ, chưa bắt đầu và không ở trong quá khứ.");
        try
        {
            await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            await KhoaLichUC4Async();
            var pre = await LayBuoiAsync(id);
            if (pre == null) return Uc4KetQua.Loi("Không tìm thấy buổi học.");
            // The P1/P5/P4 class lock protects membership changes during the decision.
            await KhoaLopChoP2Async(pre.CaGoc.LopHocId);
            await KhoaBuoiAsync(id);
            var b = await LayBuoiAsync(id, theoDoi: true);
            if (b == null || b.TrangThai != TrangThaiBuoiHoc.Pending || DaBatDau(b) ||
                b.CaGoc.LopHoc.TrangThai != TrangThaiLopHoc.Active ||
                b.CaGoc.LopHoc.DeletedAt != null ||
                b.CaGoc.LopHoc.HinhThucLoaiLop.Loai != LoaiLop.OneOnOne ||
                b.LoaiBuoi != LoaiBuoiHoc.Regular)
                return Uc4KetQua.Loi("FR55 chỉ cho buổi theo lịch chưa chốt, chưa bắt đầu của lớp 1-1 đang hoạt động. Lớp nhóm bị chặn ở máy chủ.");
            if (ngayMoi < b.CaGoc.LopHoc.NgayBatDau)
                return Uc4KetQua.Loi("Ngày mới không được trước ngày bắt đầu lớp.");
            if (b.Ngay == ngayMoi && b.GioBatDau == gioBatDauMoi && b.GioKetThuc == gioKetThucMoi)
                return Uc4KetQua.Loi("Ngày/giờ không thay đổi.");
            if (await _db.LuotThamDus.AsNoTracking().AnyAsync(x =>
                x.BuoiHocId == id && x.CoMat.HasValue))
                return Uc4KetQua.Loi("Buổi đã có điểm danh; không được đổi ngày/giờ.");

            var oldDate = b.Ngay;
            var oldStart = b.GioBatDau;
            var oldEnd = b.GioKetThuc;
            long? oldRoom = b.PhongHocId;
            long lopId = b.CaGoc.LopHocId;
            // Exactly one *same* main student must belong to this class on both dates.
            var members = await _db.ThanhVienLops.AsNoTracking()
                .Include(m => m.HocVien)
                .Where(m => m.LopHocId == lopId &&
                    ((m.NgayVao <= oldDate && (!m.NgayRa.HasValue || m.NgayRa.Value > oldDate)) ||
                     (m.NgayVao <= ngayMoi && (!m.NgayRa.HasValue || m.NgayRa.Value > ngayMoi))))
                .ToListAsync();
            var oldMembers = members.Where(m => m.NgayVao <= oldDate &&
                (!m.NgayRa.HasValue || m.NgayRa.Value > oldDate)).ToList();
            var newMembers = members.Where(m => m.NgayVao <= ngayMoi &&
                (!m.NgayRa.HasValue || m.NgayRa.Value > ngayMoi)).ToList();
            if (oldMembers.Count != 1 || newMembers.Count != 1 ||
                oldMembers[0].HocVienId != newMembers[0].HocVienId ||
                oldMembers[0].Id != newMembers[0].Id ||
                newMembers[0].HocVien.DeletedAt != null ||
                newMembers[0].HocVien.TrangThai != TrangThaiHocVien.Studying)
                return Uc4KetQua.Loi("Ngày mới phải thuộc cùng giai đoạn thành viên của đúng một học viên lớp 1-1. Kiểm tra P5 và trạng thái học viên.");
            // The same matching contract must cover BOTH dates; do not move a lesson
            // past a P3 effective-date boundary even when a replacement contract exists.
            var minDate = oldDate < ngayMoi ? oldDate : ngayMoi;
            var maxDate = oldDate > ngayMoi ? oldDate : ngayMoi;
            var contracts = await _db.HopDongs.AsNoTracking()
                .Where(h => h.HocVienId == newMembers[0].HocVienId && h.DeletedAt == null &&
                    h.ChuongTrinhId == b.CaGoc.LopHoc.TrinhDo.ChuongTrinhId &&
                    h.HinhThucLoaiLopId == b.CaGoc.LopHoc.HinhThucLoaiLopId &&
                    h.NgayBatDau <= minDate && (!h.NgayKetThuc.HasValue || h.NgayKetThuc.Value >= maxDate))
                .ToListAsync();
            if (contracts.Count != 1)
                return Uc4KetQua.Loi("Không có đúng một hợp đồng phù hợp bao phủ cả ngày cũ và ngày mới. Không được vượt mốc đổi hợp đồng P3.");
            // Independent safety gate: on the new date, there must not be any
            // additional effective contract for this student.
            var activeContracts = await _db.HopDongs.AsNoTracking().CountAsync(h =>
                h.HocVienId == newMembers[0].HocVienId && h.DeletedAt == null &&
                h.NgayBatDau <= ngayMoi && (!h.NgayKetThuc.HasValue || h.NgayKetThuc.Value >= ngayMoi));
            if (activeContracts != 1)
                return Uc4KetQua.Loi("Học viên có hợp đồng hiệu lực không duy nhất tại ngày mới.");

            b.Ngay = ngayMoi;
            b.GioBatDau = gioBatDauMoi;
            b.GioKetThuc = gioKetThucMoi;
            // A room assignment is specific to the old date/time. Reception will reassign.
            b.PhongHocId = null;
            if (!(await LayNguoiDayThucTeAsync(b)).GvId.HasValue)
                return Uc4KetQua.Loi("Ngày mới không có GV thực tế hợp lệ, đúng chuyên môn và còn dạy.");
            // Includes regular, postponed and extra sessions of the SAME class.
            var conflict = await KiemTraTrungLichAsync(b, boQuaId: id);
            if (conflict != null)
                return Uc4KetQua.Loi("Không đổi ngày/giờ được: " + conflict);
            var warning = await CanhBaoNgoaiLichRanhAsync(b);
            var makeup = await _db.LuotThamDus.AsNoTracking()
                .Where(x => x.BuoiHocId == id && x.Loai == LoaiLuotThamDu.Makeup && x.DeletedAt == null)
                .OrderBy(x => x.HocVien.MaHocVien)
                .Select(x => new { x.HocVienId, x.HocVien.MaHocVien, x.BaiHocMucTieuId })
                .ToListAsync();
            b.UpdatedAt = LucNayVN();
            GhiAudit(actorId, "FR55 - Đổi ngày giờ buổi 1-1", id, new
            {
                Truoc = new { Ngay = oldDate, GioBatDau = oldStart, GioKetThuc = oldEnd, PhongHocId = oldRoom },
                Sau = new { b.Ngay, b.GioBatDau, b.GioKetThuc, b.PhongHocId },
                HocVienChinhId = newMembers[0].HocVienId,
                HopDongId = contracts[0].Id,
                HocVienHocBu = makeup
            });
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            string makeupNotice = makeup.Count == 0 ? "Không có học viên học bù cần báo." :
                $"Có {makeup.Count} học viên học bù cần báo giờ mới: " +
                string.Join(", ", makeup.Take(20).Select(x => x.MaHocVien)) +
                (makeup.Count > 20 ? " (xem thêm trong trang điều hành)" : "") + ".";
            return Uc4KetQua.Dat("Đã đổi ngày/giờ buổi 1-1; giữ ca gốc, bài và lượt học bù. " +
                (oldRoom.HasValue ? "Đã bỏ phòng cũ để lễ tân xếp lại. " : "") + makeupNotice +
                (warning == null ? "" : " Cảnh báo lịch rảnh GV/TA: " + warning + "."));
        }
        catch (Exception ex) when (ex is DbUpdateException or InvalidOperationException or
            System.Data.Common.DbException or ArgumentOutOfRangeException)
        {
            return Uc4KetQua.Loi("Không đổi được ngày/giờ do dữ liệu thay đổi hoặc lỗi ràng buộc; không có thay đổi được cam kết.");
        }
    }

    private static string AnhChupSauChot(BuoiHoc b, IReadOnlyList<LuotThamDu> rows)
    {
        var text = JsonSerializer.Serialize(new
        {
            b.Id, b.TrangThai, b.GhiChu, b.ThoiDiemChot, b.UpdatedAt,
            Luot = rows.OrderBy(x => x.Id).Select(x => new
            {
                x.Id, x.HocVienId, x.Loai, x.CoMat, x.NhanXet, x.DiemLamBai, x.UpdatedAt
            }).ToList()
        });
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
    }

    public async Task<Uc4SuaSauChotVm?> XemSuaSauChotAsync(long id)
    {
        var b = await LayBuoiAsync(id);
        if (b == null || b.TrangThai != TrangThaiBuoiHoc.Locked) return null;
        var luot = await _db.LuotThamDus.AsNoTracking()
            .Include(x => x.HocVien)
            .Where(x => x.BuoiHocId == id && x.DeletedAt == null && x.CoMat.HasValue)
            .OrderBy(x => x.Id).ToListAsync();
        if (luot.Count == 0) return null;
        return new Uc4SuaSauChotVm
        {
            BuoiHocId = id,
            MaLop = b.CaGoc.LopHoc.MaLop,
            Ngay = b.Ngay,
            GhiChuBuoi = b.GhiChu,
            AnhChup = AnhChupSauChot(b, luot),
            DanhSach = luot.Select(x => new Uc4SuaSauChotDongVm
            {
                LuotId = x.Id, MaHocVien = x.HocVien.MaHocVien,
                HoTen = x.HocVien.HoTen, CoMat = x.CoMat,
                NhanXet = x.NhanXet, DiemLamBai = x.DiemLamBai
            }).ToList()
        };
    }

    public async Task<Uc4KetQua> SuaSauChotAsync(Uc4SuaSauChotVm vm, long actorId)
    {
        var reason = vm.LyDo?.Trim();
        if (vm.BuoiHocId <= 0 || string.IsNullOrWhiteSpace(reason) ||
            reason.Length < 10 || reason.Length > 255 || vm.GhiChuBuoi?.Length > 500 ||
            vm.DanhSach == null || vm.DanhSach.Count == 0 || vm.DanhSach.Count > 300 ||
            string.IsNullOrWhiteSpace(vm.AnhChup))
            return Uc4KetQua.Loi("Cần lý do từ 10–255 ký tự, ghi chú tối đa 500 và danh sách hợp lệ.");
        if (vm.DanhSach.Any(x => x.NhanXet?.Length > 1000 ||
            (x.DiemLamBai.HasValue &&
             (x.DiemLamBai.Value < 0 || x.DiemLamBai.Value > 999.99m ||
              decimal.Round(x.DiemLamBai.Value, 2) != x.DiemLamBai.Value))))
            return Uc4KetQua.Loi("Nhận xét tối đa 1000 ký tự; điểm từ 0–999,99, tối đa 2 chữ số thập phân.");
        try
        {
            await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            await KhoaBuoiAsync(vm.BuoiHocId);
            var b = await LayBuoiAsync(vm.BuoiHocId, theoDoi: true);
            if (b == null || b.TrangThai != TrangThaiBuoiHoc.Locked)
                return Uc4KetQua.Loi("FR42 chỉ cho NVĐT sửa ghi chú/nhận xét/điểm của buổi đã chốt.");
            var luot = await _db.LuotThamDus
                .Where(x => x.BuoiHocId == b.Id && x.DeletedAt == null && x.CoMat.HasValue)
                .OrderBy(x => x.Id).ToListAsync();
            var expectedIds = luot.Select(x => x.Id).ToArray();
            var providedIds = vm.DanhSach.Select(x => x.LuotId).OrderBy(x => x).ToArray();
            if (!expectedIds.SequenceEqual(providedIds) ||
                !StringComparer.Ordinal.Equals(AnhChupSauChot(b, luot), vm.AnhChup))
                return Uc4KetQua.Loi("Dữ liệu buổi hoặc danh sách đã thay đổi; tải lại biểu mẫu trước khi sửa.");
            var before = luot.Select(x => new
            {
                x.Id, x.HocVienId, x.CoMat, x.NhanXet, x.DiemLamBai
            }).ToList();
            var beforeNote = b.GhiChu;
            bool changed = false;
            foreach (var row in luot)
            {
                var input = vm.DanhSach.Single(x => x.LuotId == row.Id);
                var comment = string.IsNullOrWhiteSpace(input.NhanXet) ? null : input.NhanXet.Trim();
                if (comment != row.NhanXet || input.DiemLamBai != row.DiemLamBai)
                {
                    changed = true;
                    row.NhanXet = comment;
                    row.DiemLamBai = input.DiemLamBai;
                    row.UpdatedAt = LucNayVN();
                }
                // Intentionally NEVER assign CoMat, Loai, BaiHocMucTieuId.
            }
            var newNote = string.IsNullOrWhiteSpace(vm.GhiChuBuoi) ? null : vm.GhiChuBuoi.Trim();
            if (newNote != b.GhiChu)
            {
                changed = true;
                b.GhiChu = newNote;
                b.UpdatedAt = LucNayVN();
            }
            if (!changed) return Uc4KetQua.Loi("Không có nội dung thay đổi để ghi nhật ký.");
            GhiAudit(actorId, "FR42 - Sửa ghi chú/nhận xét/điểm sau chốt", b.Id, new
            {
                LyDo = reason, GhiChuTruoc = beforeNote, GhiChuSau = b.GhiChu,
                Truoc = before,
                Sau = luot.Select(x => new { x.Id, x.HocVienId, x.CoMat, x.NhanXet, x.DiemLamBai }).ToList()
            });
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return Uc4KetQua.Dat("Đã lưu hiệu chỉnh sau chốt và lý do vào nhật ký. Không thay điểm danh, số dư hoặc cảnh báo.");
        }
        catch (Exception ex) when (ex is DbUpdateException or InvalidOperationException or System.Data.Common.DbException)
        {
            return Uc4KetQua.Loi("Không lưu được hiệu chỉnh sau chốt do dữ liệu thay đổi hoặc lỗi ràng buộc.");
        }
    }
}
