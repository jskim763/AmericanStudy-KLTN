
using System;

namespace AmericanStudy.Web.Models.Entities;

// Bang nhat_ky_thao_tac
public class NhatKyThaoTac
{
    // Khoa chinh
    public long Id { get; set; }

    // Tai khoan thuc hien thao tac
    public long NguoiThucHienId { get; set; }

    public NguoiDung NguoiThucHien { get; set; } = null!;

    // Ten hanh dong da thuc hien
    public string HanhDong { get; set; } = string.Empty;

    // Loai doi tuong bi tac dong
    public string DoiTuong { get; set; } = string.Empty;

    // Ma doi tuong bi tac dong
    public string MaDoiTuong { get; set; } = string.Empty;

    // Thoi diem thuc hien
    public DateTime ThoiDiem { get; set; }

    // Chi tiet thay doi dang JSON, co the NULL
    public string? ChiTiet { get; set; }
}
