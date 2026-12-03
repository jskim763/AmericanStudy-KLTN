
namespace AmericanStudy.Web.ViewModels;

// Du lieu hien thi tren danh sach quan ly tai khoan
public class TaiKhoanItemViewModel
{
    // Ma tai khoan
    public long Id { get; set; }

    // Ten dang nhap
    public string TenDangNhap { get; set; } = string.Empty;

    // Vai tro: staff, teacher, receptionist,
    // student, head, admin
    public string VaiTro { get; set; } = string.Empty;

    // Read-only indicator of the student/teacher profile linked to this account.
    public string HoSoLienKet { get; set; } = string.Empty;

    // Trang thai: active / locked
    public string TrangThai { get; set; } = string.Empty;

    // Thoi diem tao tai khoan
    public DateTime? CreatedAt { get; set; }
}
