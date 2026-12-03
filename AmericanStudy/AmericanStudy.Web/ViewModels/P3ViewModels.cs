using System.ComponentModel.DataAnnotations;

namespace AmericanStudy.Web.ViewModels;

// P3 - BR23: doi chuong trinh/hinh thuc/loai lop luc gia han, khong phai UC2 Extend.
public sealed class P3HocVienDongVm
{
    public long HocVienId { get; set; }
    public string MaHocVien { get; set; } = "";
    public string HoTen { get; set; } = "";
    public string TrangThai { get; set; } = "";
    public string? MaHopDongMo { get; set; }
}

public sealed class P3DanhSachVm
{
    public string? TuKhoa { get; set; }
    public List<P3HocVienDongVm> DanhSach { get; set; } = new();
}

public sealed class P3DiemThanhPhanVm
{
    public long ThanhPhanDanhGiaId { get; set; }
    public long ChuongTrinhId { get; set; }
    public string TenThanhPhan { get; set; } = "";
    public byte ThuTu { get; set; }
    public decimal? Diem { get; set; }
    public decimal? DiemToiDa { get; set; }
}

public sealed class P3DoiHopDongVm
{
    [Range(1, long.MaxValue)]
    public long HocVienId { get; set; }

    [Range(1, long.MaxValue)]
    public long HopDongCuId { get; set; }

    // Gia tri xem tren man hinh; POST gui lai de kiem tra optimistic snapshot.
    public int SoDuCuXacNhan { get; set; }
    // Ma hoa co chu ky de khong cho gia mao so du/HD/ngay da hien tren form.
    public string ChuKyDoiChieu { get; set; } = "";
    public int SoDuCuHienThi { get; set; }
    public int TongSoCaiCu { get; set; }
    public int DaHocCu { get; set; }

    public string MaHocVien { get; set; } = "";
    public string HoTen { get; set; } = "";
    public string TrangThai { get; set; } = "";
    public string MaHopDongCu { get; set; } = "";
    public string TenChuongTrinhCu { get; set; } = "";
    public string TenTrinhDoCu { get; set; } = "";
    public string TenHinhThucCu { get; set; } = "";
    public long ChuongTrinhCuId { get; set; }
    public long HinhThucLoaiLopCuId { get; set; }
    public DateOnly NgayDoiDuKien { get; set; }
    // Snapshot ngay nguoi dung da xem: neu qua dem phai tai lai form.
    public DateOnly NgayDoiXacNhan { get; set; }
    public string? MaLopHienTai { get; set; }
    public DateOnly? NgayVaoLopHienTai { get; set; }

    [Required(ErrorMessage = "Mã hợp đồng mới do Sale cấp là bắt buộc.")]
    [StringLength(30)]
    public string MaHopDongMoi { get; set; } = "";

    [Range(1, long.MaxValue, ErrorMessage = "Hãy chọn chương trình.")]
    public long ChuongTrinhMoiId { get; set; }

    [Range(1, long.MaxValue, ErrorMessage = "Hãy chọn hình thức và loại lớp.")]
    public long HinhThucLoaiLopMoiId { get; set; }

    [Range(1, short.MaxValue, ErrorMessage = "Số buổi đăng ký phải trong khoảng 1–32767.")]
    public int SoBuoiDangKy { get; set; } = 15;

    // So du quy doi do NV Dao tao tinh ngoai he thong, co the am neu con no buoi.
    [Range(short.MinValue, short.MaxValue)]
    public int SoBuoiQuyDoi { get; set; }

    [StringLength(500)]
    public string? CanCuQuyDoi { get; set; }

    [StringLength(500)]
    public string? GhiChu { get; set; }

    // Chi bat buoc khi doi chuong trinh; doi hinh thuc/loai lop thi giu trinh do.
    public long? TrinhDoBatDauMoiId { get; set; }

    public decimal? DiemTong { get; set; }
    public decimal? DiemToiDa { get; set; }

    [StringLength(500)]
    public string? NhanXetDauVao { get; set; }

    public List<P3DiemThanhPhanVm> ThanhPhan { get; set; } = new();

    // Checked on the server in P3Controller and P3DoiHopDongService.
    // Do not use a boolean RangeAttribute: jQuery range validation is not suitable for checkboxes.
    public bool XacNhan { get; set; }
}

public sealed record P3KetQua(bool ThanhCong, string ThongBao, long? HopDongMoiId = null)
{
    public static P3KetQua Dat(string message, long? id = null) => new(true, message, id);
    public static P3KetQua Loi(string message) => new(false, message);
}
