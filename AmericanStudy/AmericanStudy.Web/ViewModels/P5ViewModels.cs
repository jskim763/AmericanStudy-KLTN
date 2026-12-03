using System.ComponentModel.DataAnnotations;

namespace AmericanStudy.Web.ViewModels;

// P5 dot 1: chuyen lop va de xuat dong lop (chua ghi trang thai dong lop).
public sealed class P5DanhSachVm
{
    public string? TuKhoa { get; set; }
    public List<P5HocVienItemVm> HocViens { get; set; } = new();
    public List<P5LopDongDeXuatVm> LopDeXuatDong { get; set; } = new();
}

public sealed class P5HocVienItemVm
{
    public long Id { get; set; }
    public string MaHocVien { get; set; } = "";
    public string HoTen { get; set; } = "";
    public string TrangThai { get; set; } = "";
    public string? MaLopChinh { get; set; }
    public DateOnly? NgayVao { get; set; }
    public string? MaHopDong { get; set; }
}

public sealed class P5LopDongDeXuatVm
{
    public long LopHocId { get; set; }
    public string MaLop { get; set; } = "";
    public string LoaiLop { get; set; } = "";
    public string TrangThai { get; set; } = "";
    public int SiSoHienTai { get; set; }
    public bool DeXuatDong { get; set; }
    public string LyDo { get; set; } = "";
}

public sealed class P5ChuyenLopTrangVm
{
    public long HocVienId { get; set; }
    public string MaHocVien { get; set; } = "";
    public string HoTen { get; set; } = "";
    public string TrangThai { get; set; } = "";
    public long? ThanhVienLopCuId { get; set; }
    public long? LopCuId { get; set; }
    public string MaLopCu { get; set; } = "";
    public DateOnly? NgayVaoLopCu { get; set; }
    public string MaHopDong { get; set; } = "";
    public string TenTrinhDo { get; set; } = "";
    public string HinhThucLoai { get; set; } = "";
    public DateOnly NgayChuyenDuKien { get; set; }
    public int SoKhungLichRanh { get; set; }
    public string CanhBao { get; set; } = "";
    public List<P5LopDeXuatVm> LopDeXuat { get; set; } = new();
}

public sealed class P5LopDeXuatVm
{
    public long LopHocId { get; set; }
    public string MaLop { get; set; } = "";
    public DateOnly NgayVao { get; set; }
    public int SiSo { get; set; }
    public int SucChua { get; set; }
    public int BuoiTheoLichDaChot { get; set; }
    public string BaiConThieu { get; set; } = "";
    public List<string> LyDoKhongDat { get; set; } = new();
    public bool DuDieuKien => LyDoKhongDat.Count == 0;
}

public sealed class P5ChuyenLopNhapVm
{
    [Range(1, long.MaxValue)] public long HocVienId { get; set; }
    [Range(1, long.MaxValue)] public long ThanhVienLopCuId { get; set; }
    [Range(1, long.MaxValue)] public long LopMoiId { get; set; }
    [Required] public DateOnly NgayChuyen { get; set; }
    public bool XacNhanLichRanh { get; set; }
    public bool XacNhanBaiConThieu { get; set; }
    public bool XacNhanChuyen { get; set; }
}

public sealed class P5RoiLopNhapVm
{
    [Range(1, long.MaxValue)] public long HocVienId { get; set; }
    [Range(1, long.MaxValue)] public long ThanhVienLopCuId { get; set; }
    [Required] public DateOnly NgayRa { get; set; }
    [Required(ErrorMessage = "Cần ghi rõ vì sao học viên không thể tiếp tục ở lớp cũ.")]
    [StringLength(500, MinimumLength = 10)] public string LyDo { get; set; } = "";
    public bool XacNhanKhongCoLop { get; set; }
}

public sealed record P5KetQua(bool ThanhCong, string ThongBao)
{
    public static P5KetQua Dat(string s) => new(true, s);
    public static P5KetQua Loi(string s) => new(false, s);
}

// P5 dot 2 / BR19: canh bao va xac nhan dong lop; de xuat khong luu DB.
public sealed class P5DongLopTrangVm
{
    public long LopHocId { get; set; }
    public string MaLop { get; set; } = "";
    public string LoaiLop { get; set; } = "";
    public string TrangThai { get; set; } = "";
    public bool DaXacNhanLenTrinhDo { get; set; }
    public DateOnly NgayBatDau { get; set; }
    public DateOnly NgayDong { get; set; }
    public int SiSoHienTai { get; set; }
    public int SoThanhVienTuongLai { get; set; }
    public int SoBuoiSeHuy { get; set; }
    public int SoBuoiP5DaHuy { get; set; }
    public int SoBuoiDaBatDauChuaChot { get; set; }
    public int SoBuoiDaChotTrongTuongLai { get; set; }
    public int SoBuoiCoDiemDanhKhongDuocHuy { get; set; }
    public int SoPhanCongSeKetThuc { get; set; }
    public int SoLuotHocBuCanXepLai { get; set; }
    public string LyDoDeXuat { get; set; } = "";
    public string ChuKyDoiChieu { get; set; } = "";
    // De xuat la nhac viec BR19; KHONG phai dieu kien duoc dong chu dong.
    public bool DuocDeXuat { get; set; }
    public bool LopDaXoaMem { get; set; }
    public List<P5DongLopThanhVienVm> ThanhVienCanXuLy { get; set; } = new();
    public List<P5DongLopBuoiVm> BuoiSeHuy { get; set; } = new();
    public List<P5DongLopBuoiVm> BuoiP5DaHuy { get; set; } = new();
    public List<P5DongLopHocBuVm> LuotHocBuCanXepLai { get; set; } = new();
    // Co the dong ca lop chua tung co HV / chua khai giang, sau khi NVĐT tu tra ma lop.
    // Gioi han an toan: lop active, chua xoa mem, khong con thanh vien va buoi bi chan.
    public bool CoTheXacNhan => TrangThai == "active" && !LopDaXoaMem &&
        SiSoHienTai == 0 && SoThanhVienTuongLai == 0 &&
        SoBuoiDaBatDauChuaChot == 0 && SoBuoiDaChotTrongTuongLai == 0 &&
        SoBuoiCoDiemDanhKhongDuocHuy == 0;
}

public sealed class P5DongLopThanhVienVm
{
    public long HocVienId { get; set; }
    public string MaHocVien { get; set; } = "";
    public string HoTen { get; set; } = "";
    public DateOnly NgayVao { get; set; }
    public DateOnly? NgayRa { get; set; }
}

public sealed class P5DongLopBuoiVm
{
    public long BuoiHocId { get; set; }
    public DateOnly Ngay { get; set; }
    public TimeOnly GioBatDau { get; set; }
    public string LoaiBuoi { get; set; } = "";
}

public sealed class P5DongLopHocBuVm
{
    public long LuotId { get; set; }
    public long BuoiHocId { get; set; }
    public long HocVienId { get; set; }
    public string MaHocVien { get; set; } = "";
    public DateOnly NgayBuoi { get; set; }
}

public sealed class P5DongLopNhapVm
{
    [Range(1, long.MaxValue)] public long LopHocId { get; set; }
    [Required] public DateOnly NgayDong { get; set; }
    [Required, StringLength(64, MinimumLength = 64)]
    public string ChuKyDoiChieu { get; set; } = "";
    public bool XacNhanDaXuLyThanhVien { get; set; }
    public bool XacNhanHuyKhongLuiLich { get; set; }
    public bool XacNhanLuuHocBuDeXepLai { get; set; }
    public bool XacNhanDongLop { get; set; }
}
