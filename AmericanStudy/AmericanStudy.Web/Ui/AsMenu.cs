using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;

namespace AmericanStudy.Web.Ui;

// UI-only navigation: links to GET workspaces already defined in controllers.
// TraceCode is for the thesis export; never render it in HTML.
public sealed record AsMenuItem(
    string Group, string Label, string Icon, string Controller,
    string Action, string Roles, string TraceCode);

public static class AsMenu
{
    public static readonly IReadOnlyList<AsMenuItem> Items = new List<AsMenuItem>
    {
        new("", "Trang chủ", "home", "Home", "Index", "admin,staff,teacher,receptionist,student,head", "Home"),
        new("Học viên", "Danh sách học viên", "users", "HocVien", "Index", "staff", "UC1"),
        new("Học viên", "Tiếp nhận & xếp lớp", "user-plus", "P1", "Index", "staff", "P1"),
        new("Hợp đồng", "Hợp đồng & số buổi", "file-text", "SoBuoi", "Index", "staff", "UC2"),
        new("Hợp đồng", "Gia hạn / đổi hợp đồng", "refresh-cw", "P3", "Index", "staff", "P3"),
        new("Lớp học", "Danh sách lớp", "school", "LopHoc", "Index", "staff", "UC3"),
        new("Lớp học", "Lên trình độ", "trending-up", "P4", "Index", "staff", "P4"),
        new("Lớp học", "Chuyển lớp & đóng lớp", "arrow-right-left", "P5", "Index", "staff", "P5"),
        new("Lịch & buổi học", "Lịch buổi học", "calendar-days", "BuoiHoc", "Index", "staff", "UC4"),
        new("Lịch & buổi học", "Lịch dạy", "calendar-check", "LichDay", "Index", "staff", "FR53"),
        new("Đánh giá & cảnh báo", "Cảnh báo học viên", "alert-triangle", "CanhBao", "Index", "staff", "UC5"),
        new("Đánh giá & cảnh báo", "Phiếu điểm", "clipboard-check", "KetQuaDanhGia", "Index", "staff", "UC5"),
        new("Báo cáo", "Báo cáo vận hành", "chart-column", "BaoCao", "VanHanh", "staff,head", "UC6"),
        new("Báo cáo", "Báo cáo tiến độ và kết quả", "trending-up", "BaoCao", "TienDo", "staff,head", "UC6"),
        new("Báo cáo", "Báo cáo lớp học và nguồn lực", "school", "BaoCao", "NguonLuc", "staff,head", "UC6"),
        new("Danh mục", "Chương trình & trình độ", "book-open", "DanhMucDaoTao", "Index", "staff", "UC2"),
        new("Danh mục", "Bài học", "clipboard-list", "BaiHoc", "Index", "staff", "UC2"),
        new("Danh mục", "Giảng viên", "users", "GiangVien", "Index", "staff", "UC8"),
        new("Danh mục", "Lịch phòng học", "building", "PhongHoc", "LichNgay", "staff", "UC9"),
        new("Giảng dạy", "Lịch dạy của tôi", "calendar-check", "LichDay", "Index", "teacher", "FR53"),
        new("Giảng dạy", "Buổi học được phân công", "clipboard-check", "BuoiHoc", "Index", "teacher", "UC4"),
        new("Của tôi", "Thông tin cá nhân", "user", "GiangVienCaNhan", "Index", "teacher", "UC8; FR61"),
        new("Của tôi", "Thông tin cá nhân", "user", "ThongTinCaNhan", "Index", "student", "UC1"),
        new("Của tôi", "Buổi học của tôi", "calendar-days", "BuoiHocCuaToi", "Index", "student", "FR44"),
        new("Của tôi", "Kết quả đánh giá", "clipboard-check", "KetQuaCuaToi", "Index", "student", "UC5"),
        new("Phòng học", "Danh mục phòng học", "building", "PhongHoc", "Index", "receptionist", "UC9"),
        new("Phòng học", "Lịch phòng học", "calendar-days", "PhongHoc", "LichNgay", "receptionist", "UC9"),
        new("Quản trị", "Quản lý tài khoản", "users", "QuanLyTaiKhoan", "Index", "admin", "UC7"),
        new("Quản trị", "Nhật ký thao tác", "clipboard-list", "NhatKyThaoTac", "Index", "admin", "UC7; FR03"),
    };

    public static IReadOnlyList<AsMenuItem> For(ClaimsPrincipal principal)
    {
        if (principal.Identity?.IsAuthenticated != true)
            return Array.Empty<AsMenuItem>();
        return Items.Where(item => item.Roles.Split(',').Any(principal.IsInRole)).ToArray();
    }
}
