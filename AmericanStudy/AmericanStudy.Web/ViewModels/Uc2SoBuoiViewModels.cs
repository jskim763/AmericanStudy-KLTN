using System.ComponentModel.DataAnnotations;

namespace AmericanStudy.Web.ViewModels;

// UC2 dot 2: Dang ky, gia han, dieu chinh don le, tra cuu so du.
// KHONG trien khai doi hop dong (P3 / BR23).
public sealed class Uc2HocVienSoBuoiItemVm
{
    public long Id { get; set; }
    public string MaHocVien { get; set; } = "";
    public string HoTen { get; set; } = "";
    public string TrangThai { get; set; } = "";
    public int SoHopDong { get; set; }
}

public sealed class Uc2SoBuoiIndexVm
{
    public string? TuKhoa { get; set; }
    public List<Uc2HocVienSoBuoiItemVm> HocViens { get; set; } = new();
}

public sealed class Uc2SoCaiItemVm
{
    public long Id { get; set; }
    public string LoaiDong { get; set; } = "";
    public short SoBuoi { get; set; }
    public DateOnly NgayGhi { get; set; }
    public string? GhiChu { get; set; }
    public string NguoiGhi { get; set; } = "";
}

public sealed class Uc2HopDongSoBuoiItemVm
{
    public long Id { get; set; }
    public string MaHopDong { get; set; } = "";
    public string ChuongTrinh { get; set; } = "";
    public string HinhThuc { get; set; } = "";
    public string LoaiLop { get; set; } = "";
    public DateOnly NgayBatDau { get; set; }
    public DateOnly? NgayKetThuc { get; set; }
    public bool HieuLucHomNay { get; set; }
    public int TongSoCai { get; set; }
    public int DaHoc { get; set; }
    public int SoDu => TongSoCai - DaHoc;
    public List<Uc2SoCaiItemVm> LichSu { get; set; } = new();
}

public sealed class Uc2ChiTietSoBuoiVm
{
    public long HocVienId { get; set; }
    public string MaHocVien { get; set; } = "";
    public string HoTen { get; set; } = "";
    public string TrangThai { get; set; } = "";
    public bool CoHopDongMo { get; set; }
    public List<Uc2HopDongSoBuoiItemVm> HopDongs { get; set; } = new();
}

public sealed class Uc2DangKySoBuoiVm
{
    [Range(1, long.MaxValue, ErrorMessage = "Chưa chọn học viên.")]
    public long HocVienId { get; set; }

    [Required(ErrorMessage = "Cần nhập mã hợp đồng.")]
    [StringLength(30, ErrorMessage = "Mã hợp đồng tối đa 30 ký tự.")]
    public string MaHopDong { get; set; } = "";

    [Range(1, long.MaxValue, ErrorMessage = "Cần chọn chương trình.")]
    public long ChuongTrinhId { get; set; }

    [Range(1, long.MaxValue, ErrorMessage = "Cần chọn hình thức và loại lớp.")]
    public long HinhThucLoaiLopId { get; set; }

    [Required(ErrorMessage = "Cần chọn ngày bắt đầu.")]
    public DateOnly NgayBatDau { get; set; }

    [Range(1, 32767, ErrorMessage = "Số buổi phải từ 1 đến 32767.")]
    public int SoBuoiDangKy { get; set; }

    [StringLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    public string? GhiChu { get; set; }
}

public sealed class Uc2GiaHanSoBuoiVm
{
    [Range(1, long.MaxValue)]
    public long HopDongId { get; set; }

    [Range(1, 32767, ErrorMessage = "Số buổi gia hạn phải từ 1 đến 32767.")]
    public int SoBuoiGiaHan { get; set; }

    [StringLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    public string? GhiChu { get; set; }
}

public sealed class Uc2DieuChinhSoBuoiVm
{
    [Range(1, long.MaxValue)]
    public long HopDongId { get; set; }

    // Can cho phep so am (tru buoi nhap sai), nhung khong cho bang 0.
    [Range(-32768, 32767, ErrorMessage = "Số điều chỉnh phải nằm trong giới hạn SMALLINT.")]
    public int SoBuoiDieuChinh { get; set; }

    [Required(ErrorMessage = "Phải nhập lý do điều chỉnh.")]
    [StringLength(500, MinimumLength = 3, ErrorMessage = "Lý do phải có từ 3 đến 500 ký tự.")]
    public string LyDo { get; set; } = "";
}
