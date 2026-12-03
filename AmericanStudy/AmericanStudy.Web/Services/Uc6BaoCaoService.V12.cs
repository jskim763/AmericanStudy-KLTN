using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AmericanStudy.Web.Models.Entities;
using AmericanStudy.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace AmericanStudy.Web.Services;

// UC6 v1.2 REPORT PROJECTIONS. BR math still belongs to UC2/P4/UC5/UC4/UC9.
// This partial does not mutate the underlying attendance or contract records.
public sealed partial class Uc6BaoCaoService
{
    public async Task<Uc6VanHanhV12Vm> VanHanhV12Async(Uc6BoLocVm filter)
    {
        var bang = await VanHanhAsync(filter);
        // G2: age is derived from the OLDEST OPEN UC5 alert of that type.
        // The UC5 display list is capped at 200; query its underlying open
        // records here solely for earliest creation time, without creating,
        // closing or changing any alert or modifying FR34 counts.
        var ids = bang.Dong.Select(x => x.HocVienId).ToArray();
        var firstOpen = await _db.CanhBaos.AsNoTracking()
            .Where(x => ids.Contains(x.HocVienId) &&
                x.TrangThai == TrangThaiCanhBao.Open &&
                (x.Loai == LoaiCanhBao.Absence || x.Loai == LoaiCanhBao.LowBalance))
            .GroupBy(x => new { x.HocVienId, x.Loai })
            .Select(g => new { g.Key.HocVienId, g.Key.Loai, First = g.Min(x => x.ThoiDiemTao) })
            .ToListAsync();
        var firstByType = firstOpen.ToDictionary(x => (x.HocVienId, x.Loai), x => x.First);
        foreach (var row in bang.Dong)
        {
            if (firstByType.TryGetValue((row.HocVienId, LoaiCanhBao.Absence), out var ngayNghi))
            {
                row.NgayCanhBaoNghi = ngayNghi;
                row.TuoiCanhBaoNghi = Math.Max(0,
                    HomNay.DayNumber - DateOnly.FromDateTime(ngayNghi).DayNumber);
            }
            if (firstByType.TryGetValue((row.HocVienId, LoaiCanhBao.LowBalance), out var ngayDu))
            {
                row.NgayCanhBaoSoDu = ngayDu;
                row.TuoiCanhBaoSoDu = Math.Max(0,
                    HomNay.DayNumber - DateOnly.FromDateTime(ngayDu).DayNumber);
            }
        }
        var tab = filter.Nhom is "so_du" or "nghi_hoc" or "hoc_bu" or "chua_lop"
            ? filter.Nhom : "can_chu_y";
        return new Uc6VanHanhV12Vm
        {
            Bang = bang, Nhom = tab,
            ChuaCoTienDo = bang.Dong.Count(x => !x.CoDuLieuTienDoP4)
        };
    }

    public async Task<Uc6TienDoV12Vm> TienDoV12Async(Uc6BoLocVm filter)
    {
        // The v1.1 service is the single P4/UC5/UC4 read path for all per-student values.
        var bang = await TienDoAsync(filter);
        var report = new Uc6TienDoV12Vm
        {
            Bang = bang,
            Nhom = filter.NhomTienDo is "advanced" or "tong_hop"
                ? filter.NhomTienDo : "thuong"
        };
        if (bang.Loi != null) return report;

        report.HocViens = bang.Dong.GroupBy(x => x.HocVienId)
            .Select(g =>
            {
                var first = g.First();
                return new Uc6TienDoHocVienV12Vm
                {
                    HocVienId = g.Key, LopHocId = first.LopHocId,
                    TrinhDoId = first.TrinhDoId,
                    MaHocVien = first.MaHocVien, HoTen = first.HoTen,
                    MaLop = first.MaLop, ChuongTrinh = first.ChuongTrinh,
                    TrinhDo = first.TrinhDo, LaAdvanced = first.LaAdvanced,
                    KhongCoDuLieuP4 = first.KhongCoDuLieuP4,
                    // This flag is returned by P4, never rederived from a percentage.
                    Du15MoiKyNang = first.Du15MoiKyNang,
                    KyNangs = g.Where(x => !x.KhongCoDuLieuP4).ToList()
                };
            })
            .OrderBy(x => x.TrinhDo).ThenBy(x => x.MaLop)
            .ThenBy(x => x.MaHocVien).ToList();

        report.TongHops = report.HocViens
            .GroupBy(x => new { x.LopHocId, x.TrinhDoId, x.MaLop,
                x.TrinhDo, x.ChuongTrinh, x.LaAdvanced })
            .Select(g =>
            {
                var percentages = g.Where(x => x.ChuyenCan.HasValue)
                    .Select(x => x.ChuyenCan!.Value).ToList();
                var known = g.Where(x => !x.KhongCoDuLieuP4).ToList();
                return new Uc6TienDoTongHopV12Vm
                {
                    LopHocId = g.Key.LopHocId, MaLop = g.Key.MaLop,
                    ChuongTrinh = g.Key.ChuongTrinh, TrinhDo = g.Key.TrinhDo,
                    LaAdvanced = g.Key.LaAdvanced, SoHocVien = g.Count(),
                    // Advanced has NO BR07 15-lessons completion condition.
                    // If P4 is unavailable for any learner, do not report false 0%.
                    SoDuDieuKien = g.Key.LaAdvanced || known.Count != g.Count()
                        ? null : known.Count(x => x.Du15MoiKyNang),
                    ChuyenCanTrungBinh = percentages.Count == 0 ? null :
                        Math.Round(percentages.Average(), 1)
                };
            })
            .OrderBy(x => x.ChuongTrinh).ThenBy(x => x.TrinhDo)
            .ThenBy(x => x.MaLop).ToList();
        return report;
    }

    public async Task<Uc6NguonLucV12Vm> NguonLucV12Async(Uc6BoLocVm filter)
    {
        // The search term applies to the CURRENT row unit (class/teacher/room),
        // not to class names before resolving the other two types of aggregates.
        var keyword = TimKiem(filter.TuKhoa);
        filter.TuKhoa = null;
        var bang = await NguonLucAsync(filter);
        filter.TuKhoa = keyword;
        bang.Loc.TuKhoa = keyword;
        var report = new Uc6NguonLucV12Vm
        {
            Bang = bang,
            Nhom = filter.NhomNguonLuc is "gv" or "phong"
                ? filter.NhomNguonLuc : "lop"
        };
        if (bang.Loi != null) return report;
        var periodStart = filter.TuNgay!.Value;
        var periodEnd = filter.DenNgay!.Value;
        for (var day = DauTuan(periodStart); day <= periodEnd;)
        {
            report.Tuans.Add(day);
            if (day.DayNumber > DateOnly.MaxValue.DayNumber - 7) break;
            day = day.AddDays(7);
        }

        var scoped = bang.Dong.Where(x => !filter.AnLopDaDong ||
            x.TrangThai != TrangThaiLopHoc.Closed).ToList();
        var lopIds = scoped.Select(x => x.LopId).Distinct().ToArray();

        // Shared scoped session set, one row per physical buoi_hoc. Do not duplicate
        // counts from different teachers, students, or booked makeups.
        var sessions = await _db.BuoiHocs.AsNoTracking()
            .Where(b => lopIds.Contains(b.CaGoc.LopHocId) &&
                b.Ngay >= periodStart && b.Ngay <= periodEnd)
            .Select(b => new
            {
                b.Id, b.Ngay, b.TrangThai, b.GvDayThayId, b.TaDayThayId,
                b.PhongHocId, b.HocOnlineThay,
                LopId = b.CaGoc.LopHocId,
                HinhThuc = b.CaGoc.LopHoc.HinhThucLoaiLop.HinhThuc
            }).ToListAsync();
        var byClass = sessions.ToLookup(x => x.LopId);
        report.Lops = scoped.Where(x => filter.HienKhongHoatDong ||
                byClass[x.LopId].Any())
            .Where(x => KhopTuKhoa(keyword, x.MaLop, x.TrinhDo, x.ChuongTrinh))
            .Select(x => new Uc6LopV12Vm
            {
                LopId = x.LopId, MaLop = x.MaLop,
                ChuongTrinh = x.ChuongTrinh, TrinhDo = x.TrinhDo,
                HinhThucLoaiLop = x.HinhThucLoaiLop, TrangThai = x.TrangThai,
                SiSo = x.SiSoHienTai, SucChua = x.SucChua,
                BuoiDaChot = x.BuoiDaChot, BuoiDaHuy = x.BuoiDaHuy,
                BuoiChuaHuy = byClass[x.LopId].Count(b =>
                    b.TrangThai != TrangThaiBuoiHoc.Cancelled),
                CoMatTrongKy = x.CoMatChinhTrongKy,
                DiemDanhTrongKy = x.DiemDanhChinhTrongKy
            }).OrderBy(x => x.ChuongTrinh).ThenBy(x => x.TrinhDo)
              .ThenByDescending(x => x.ChuyenCan ?? -1)
              .ThenBy(x => x.MaLop).ToList();

        var assignments = await _db.PhanCongGiangDays.AsNoTracking()
            .Where(p => lopIds.Contains(p.LopHocId) && p.NgayBatDau <= HomNay &&
                (!p.NgayKetThuc.HasValue || p.NgayKetThuc.Value >= HomNay))
            .Select(p => new { p.GiangVienId, p.VaiTro, p.LopHocId, p.KyNangId })
            .ToListAsync();
        var members = await _db.ThanhVienLops.AsNoTracking()
            .Where(t => lopIds.Contains(t.LopHocId) && t.NgayVao <= HomNay &&
                (!t.NgayRa.HasValue || t.NgayRa.Value > HomNay))
            .Select(t => new { t.LopHocId, t.HocVienId }).ToListAsync();
        var membersByClass = members.ToLookup(x => x.LopHocId, x => x.HocVienId);

        // UC4 resolves the actual GV/TA for each session; no new precedence rule.
        var actualBySession = new Dictionary<long, (long? GvId, string TenGv, long? TaId, string TenTa)>();
        foreach (var buoi in sessions)
            actualBySession[buoi.Id] = await _buoiHoc.LayNguoiDayThucTeBaoCaoAsync(buoi.Id);

        var assignedIds = assignments.Select(x => x.GiangVienId);
        var actualIds = actualBySession.Values
            .SelectMany(v => new long?[] { v.GvId, v.TaId })
            .Where(id => id.HasValue).Select(id => id!.Value);
        var personnelIds = assignedIds.Concat(actualIds).Distinct().ToArray();
        var personnel = await _db.GiangViens.AsNoTracking()
            .Include(x => x.KyNang)
            .Where(x => personnelIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id);
        var teacherRows = new Dictionary<(long Id, string Role), Uc6GvV12Vm>();
        Uc6GvV12Vm FindPerson(long id, string role, string fallbackName)
        {
            var key = (id, role);
            if (!teacherRows.TryGetValue(key, out var row))
            {
                personnel.TryGetValue(id, out var person);
                row = new Uc6GvV12Vm
                {
                    GiangVienId = id, Loai = role,
                    Ten = person?.HoTen ?? fallbackName,
                    KyNang = role == LoaiGiangVien.Assistant ? "Hỗ trợ các kỹ năng" :
                        person?.KyNang?.TenKyNang ?? "Chưa xác định"
                };
                teacherRows.Add(key, row);
            }
            return row;
        }
        foreach (var group in assignments.GroupBy(a => new { a.GiangVienId, a.VaiTro }))
        {
            var row = FindPerson(group.Key.GiangVienId, group.Key.VaiTro, "Chưa có hồ sơ");
            var classes = group.Select(x => x.LopHocId).Distinct().ToArray();
            row.SoLop = classes.Length;
            row.SoHocVien = classes.SelectMany(c => membersByClass[c]).Distinct().Count();
        }
        foreach (var session in sessions)
        {
            var actual = actualBySession[session.Id];
            void AddSession(long? personId, string type, string name, bool substitute)
            {
                if (!personId.HasValue) return;
                var row = FindPerson(personId.Value, type, name);
                bool cancelled = session.TrangThai == TrangThaiBuoiHoc.Cancelled;
                if (cancelled) row.SoBuoiHuy++;
                else
                {
                    var week = DauTuan(session.Ngay);
                    row.SoBuoiTheoTuan[week] = row.SoBuoiTheoTuan.GetValueOrDefault(week) + 1;
                    if (substitute) row.SoBuoiDayThay++;
                }
                row.Buois.Add((session.Id, session.Ngay,
                    scoped.First(x => x.LopId == session.LopId).MaLop, cancelled));
            }
            AddSession(actual.GvId, LoaiGiangVien.Teacher, actual.TenGv,
                session.GvDayThayId.HasValue);
            AddSession(actual.TaId, LoaiGiangVien.Assistant, actual.TenTa,
                session.TaDayThayId.HasValue);
            if (session.TrangThai != TrangThaiBuoiHoc.Cancelled && actual.GvId.HasValue)
                report.BuoiCoGvThucTe++;
        }
        report.GiangViens = teacherRows.Values
            .Where(x => filter.HienKhongHoatDong || x.TongBuoi > 0 || x.SoBuoiHuy > 0)
            .Where(x => KhopTuKhoa(keyword, x.Ten, x.KyNang))
            .OrderByDescending(x => x.TongBuoi).ThenByDescending(x => x.SoBuoiDayThay)
            .ThenBy(x => x.Ten).ToList();

        // BR27 room roster is delegated back to UC9: members at the session
        // date + pre-booked makeup students, counted once per session.
        var roomSessions = sessions.Where(x =>
            x.PhongHocId.HasValue && !x.HocOnlineThay &&
            x.HinhThuc == HinhThucHoc.Offline &&
            x.TrangThai != TrangThaiBuoiHoc.Cancelled).ToList();
        var roomIds = roomSessions.Select(x => x.PhongHocId!.Value).Distinct().ToArray();
        var rooms = await _db.PhongHocs.AsNoTracking()
            .Where(p => p.TrangThai == TrangThaiPhongHoc.Active || roomIds.Contains(p.Id))
            .OrderBy(p => p.MaPhong).ToListAsync();
        var rosters = await _phongHoc.LaySiSoBuoiBaoCaoAsync(
            roomSessions.Select(x => x.Id).ToArray());
        report.Phongs = rooms.Select(p =>
        {
            var use = roomSessions.Where(s => s.PhongHocId == p.Id).ToList();
            return new Uc6PhongV12Vm
            {
                PhongId = p.Id, MaPhong = p.MaPhong, TenPhong = p.TenPhong,
                TrangThai = p.TrangThai, SucChua = p.SucChua,
                LuotDung = use.Count, SoNgaySuDung = use.Select(x => x.Ngay).Distinct().Count(),
                NgayGanNhat = use.Count == 0 ? null : use.Max(x => x.Ngay),
                SiSoTrungBinh = use.Count == 0 ? null :
                    Math.Round((decimal)use.Sum(x => rosters.GetValueOrDefault(x.Id)) / use.Count, 1)
            };
        }).Where(x => filter.HienKhongHoatDong || x.LuotDung > 0)
          .Where(x => KhopTuKhoa(keyword, x.MaPhong, x.TenPhong))
          .OrderByDescending(x => x.LuotDung).ThenBy(x => x.MaPhong).ToList();
        report.BuoiCoPhong = report.Phongs.Sum(x => x.LuotDung);
        return report;
    }
}
