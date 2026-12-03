using System.ComponentModel.DataAnnotations;

namespace AmericanStudy.Web.ViewModels;

// P1: Tiep nhan hoc vien da co ho so; hop dong, trinh do va danh gia dau vao (tuy chon).
public sealed class P1HocVienItemVm
{
    public long Id { get; set; }
    public string MaHocVien { get; set; } = "";
    public string HoTen { get; set; } = "";
    public string TrangThai { get; set; } = "";
    public bool CoHopDongMo { get; set; }
    public bool CoLopChinh { get; set; }
}

public sealed class P1IndexVm
{
    public string? TuKhoa { get; set; }
    public List<P1HocVienItemVm> DanhSach { get; set; } = new();
}

public sealed class P1DiemThanhPhanVm
{
    public long ThanhPhanDanhGiaId { get; set; }
    public long ChuongTrinhId { get; set; }
    public string TenThanhPhan { get; set; } = "";
    public byte ThuTu { get; set; }
    public decimal? Diem { get; set; }
    public decimal? DiemToiDa { get; set; }
}

public sealed class P1TiepNhanVm
{
    [Range(1, long.MaxValue)]
    public long HocVienId { get; set; }

    public string MaHocVien { get; set; } = "";
    public string TenHocVien { get; set; } = "";

    [Required(ErrorMessage = "Cần nhập mã hợp đồng do bộ phận Sale cấp.")]
    [StringLength(30, ErrorMessage = "Mã hợp đồng tối đa 30 ký tự.")]
    public string MaHopDong { get; set; } = "";

    [Range(1, long.MaxValue, ErrorMessage = "Vui lòng chọn chương trình.")]
    public long ChuongTrinhId { get; set; }

    [Range(1, long.MaxValue, ErrorMessage = "Vui lòng chọn trình độ bắt đầu.")]
    public long TrinhDoBatDauId { get; set; }

    [Range(1, long.MaxValue, ErrorMessage = "Vui lòng chọn hình thức và loại lớp.")]
    public long HinhThucLoaiLopId { get; set; }

    [Required(ErrorMessage = "Cần chọn ngày bắt đầu hợp đồng.")]
    public DateOnly NgayBatDau { get; set; }

    [Range(1, 32767, ErrorMessage = "Số buổi đăng ký phải nằm trong khoảng 1–32767.")]
    public int SoBuoiDangKy { get; set; } = 30;

    [StringLength(500)]
    public string? GhiChuHopDong { get; set; }

    // Khong bat buoc danh gia dau vao: neu co diem thi phai co diem toi da.
    public decimal? DiemTong { get; set; }
    public decimal? DiemToiDa { get; set; }

    [StringLength(500)]
    public string? NhanXetDauVao { get; set; }

    public List<P1DiemThanhPhanVm> ThanhPhan { get; set; } = new();
}

public sealed class P1LopDeXuatVm
{
    public long LopHocId { get; set; }
    public string MaLop { get; set; } = "";
    public string HinhThuc { get; set; } = "";
    public string LoaiLop { get; set; } = "";
    public DateOnly NgayVaoDeXuat { get; set; }
    public int SiSo { get; set; }
    public int SucChua { get; set; }
    public bool LichRanhKhop { get; set; }
    public bool ConCho { get; set; }
    public int SoBuoiDaChotTruocNgayVao { get; set; }
    public string BaiConThieu { get; set; } = "";
    public List<string> LyDoKhongDat { get; set; } = new();
    public bool DuDieuKien => LyDoKhongDat.Count == 0;
}

public sealed class P1TimLopVm
{
    public long HocVienId { get; set; }
    public string MaHocVien { get; set; } = "";
    public string HoTen { get; set; } = "";
    public string TrangThai { get; set; } = "";
    public string MaHopDong { get; set; } = "";
    public long? TrinhDoId { get; set; }
    public bool TrinhDoKhopHopDong { get; set; }
    public string TenTrinhDo { get; set; } = "";
    public DateOnly? NgayBatDauHopDong { get; set; }
    public bool CoLopChinhDangMo { get; set; }
    public int SoKhungLichRanh { get; set; }
    public DateOnly NgayVaoDuKien { get; set; }
    public List<P1LopDeXuatVm> LopDeXuat { get; set; } = new();
}

public sealed class P1XepLopVm
{
    [Range(1, long.MaxValue)]
    public long HocVienId { get; set; }

    [Range(1, long.MaxValue)]
    public long LopHocId { get; set; }

    [Required(ErrorMessage = "Cần chọn ngày vào lớp.")]
    public DateOnly NgayVao { get; set; }

    public bool XacNhanLichRanh { get; set; }
    public bool XacNhanBaiConThieu { get; set; }
}

public sealed record P1KetQua(bool ThanhCong, string ThongBao, long? Id = null)
{
    public static P1KetQua Dat(string message, long? id = null) => new(true, message, id);
    public static P1KetQua Loi(string message) => new(false, message);
}

public sealed class P1XacNhanTrinhDoVm
{
    [Range(1, long.MaxValue)]
    public long HocVienId { get; set; }

    [Range(1, long.MaxValue, ErrorMessage = "Cần chọn trình độ bắt đầu.")]
    public long TrinhDoBatDauId { get; set; }
}
