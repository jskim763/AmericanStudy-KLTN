using AmericanStudy.Web.ViewModels;

namespace AmericanStudy.Web.ViewModels;

// UC1: tra cuu lich su hoc tap, chi doc (FR06).
public sealed class Uc1LichSuHocTapVm
{
    public long HocVienId { get; set; }
    public string MaHocVien { get; set; } = "";
    public string HoTen { get; set; } = "";
    public string TrangThai { get; set; } = "";
    public List<Uc1GiaiDoanLopVm> GiaiDoanLop { get; set; } = new();
    public List<Uc1LuotHocVm> LuotHoc { get; set; } = new();
    public List<Uc1DanhGiaVm> DanhGia { get; set; } = new();
    public List<Uc1HopDongLichSuVm> HopDong { get; set; } = new();
}

public sealed class Uc1GiaiDoanLopVm
{
    public string MaLop { get; set; } = "";
    public string ChuongTrinh { get; set; } = "";
    public string TrinhDo { get; set; } = "";
    public DateOnly NgayVao { get; set; }
    public DateOnly? NgayRa { get; set; }
    public string TrangThaiLop { get; set; } = "";
}

public sealed class Uc1LuotHocVm
{
    public string MaLop { get; set; } = "";
    public string ChuongTrinh { get; set; } = "";
    public string TrinhDo { get; set; } = "";
    public string KyNang { get; set; } = "";
    public DateOnly Ngay { get; set; }
    public string LoaiLuot { get; set; } = "";
    public string TrangThaiBuoi { get; set; } = "";
    public bool? CoMat { get; set; }
    public bool DaHuyLuot { get; set; }
    public string BaiHoc { get; set; } = "";
}

public sealed class Uc1DanhGiaVm
{
    public DateOnly Ngay { get; set; }
    public string Loai { get; set; } = "";
    public string ChuongTrinh { get; set; } = "";
    public string TrinhDo { get; set; } = "";
    public decimal Diem { get; set; }
    public decimal DiemToiDa { get; set; }
    public string? NhanXet { get; set; }
}

public sealed class Uc1HopDongLichSuVm
{
    public string MaHopDong { get; set; } = "";
    public string ChuongTrinh { get; set; } = "";
    public string HinhThuc { get; set; } = "";
    public string LoaiLop { get; set; } = "";
    public DateOnly NgayBatDau { get; set; }
    public DateOnly? NgayKetThuc { get; set; }
}

// UC1: hoc vien tu xem ho so cua minh qua TaiKhoanId, KHONG nhan ID tren URL.
public sealed class Uc1TuXemHoSoVm
{
    public ChiTietHocVienViewModel? HocVien { get; set; }
    public List<Uc1LichRanhCaNhanVm> LichRanh { get; set; } = new();
}

public sealed class Uc1LichRanhCaNhanVm
{
    public byte Thu { get; set; }
    public TimeOnly GioBatDau { get; set; }
    public TimeOnly GioKetThuc { get; set; }
}
