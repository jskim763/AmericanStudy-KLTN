using System.ComponentModel.DataAnnotations;

namespace AmericanStudy.Web.ViewModels;

public sealed class Uc9PhongFormVm
{
    public long Id { get; set; }
    [Required(ErrorMessage = "Nhập mã phòng."), StringLength(20)]
    public string MaPhong { get; set; } = "";
    [Required(ErrorMessage = "Nhập tên phòng."), StringLength(100)]
    public string TenPhong { get; set; } = "";
    [Range(1, 500, ErrorMessage = "Sức chứa phải từ 1 đến 500.")]
    public short SucChua { get; set; } = 1;
    [Required]
    public string TrangThai { get; set; } = "active";
}

public sealed class Uc9PhongItemVm
{
    public long Id { get; set; }
    public string MaPhong { get; set; } = "";
    public string TenPhong { get; set; } = "";
    public short SucChua { get; set; }
    public string TrangThai { get; set; } = "";
}

public sealed class Uc9DanhMucVm
{
    public List<Uc9PhongItemVm> Phongs { get; set; } = new();
    public Uc9PhongFormVm Form { get; set; } = new();
}

public sealed class Uc9BuoiVm
{
    public long BuoiId { get; set; }
    public DateOnly Ngay { get; set; }
    public TimeOnly GioBatDau { get; set; }
    public TimeOnly GioKetThuc { get; set; }
    public string MaLop { get; set; } = "";
    public string KyNang { get; set; } = "";
    public string TrangThai { get; set; } = "";
    public int SiSoBuoi { get; set; }
    public long? PhongHocId { get; set; }
    public string? MaPhong { get; set; }
    public short? SucChuaPhong { get; set; }
    public bool PhongNgungDung { get; set; }
    public bool CanXepLai => !PhongHocId.HasValue || PhongNgungDung ||
        (SucChuaPhong.HasValue && SiSoBuoi > SucChuaPhong.Value);
}

public sealed class Uc9PhongGoiYVm
{
    public long Id { get; set; }
    public string MaPhong { get; set; } = "";
    public string TenPhong { get; set; } = "";
    public short SucChua { get; set; }
    public int ChoDu => SucChua - SiSoBuoi;
    public int SiSoBuoi { get; set; }
}

// One row per active physical room in the daily schedule / printable view.
public sealed class Uc9LichPhongVm
{
    public long Id { get; set; }
    public string MaPhong { get; set; } = "";
    public string TenPhong { get; set; } = "";
    public short SucChua { get; set; }
    public List<Uc9BuoiVm> Buois { get; set; } = new();
}

// A different session occupying a room in the target session's time interval.
public sealed class Uc9BuoiChiemPhongVm
{
    public long BuoiId { get; set; }
    public string MaLop { get; set; } = "";
    public string KyNang { get; set; } = "";
    public TimeOnly GioBatDau { get; set; }
    public TimeOnly GioKetThuc { get; set; }
    public int SiSo { get; set; }
    public string TrangThai { get; set; } = "";
    public bool CoTheDoiPhong { get; set; }
}

public sealed class Uc9TinhTrangPhongVm
{
    public long Id { get; set; }
    public string MaPhong { get; set; } = "";
    public string TenPhong { get; set; } = "";
    public short SucChua { get; set; }
    public string TrangThai { get; set; } = "";
    public int SiSoBuoiDangXep { get; set; }
    public bool LaPhongHienTai { get; set; }
    public List<Uc9BuoiChiemPhongVm> BuoiDangChiem { get; set; } = new();
    public bool Ban => BuoiDangChiem.Count != 0;
    public bool ThieuCho => SucChua < SiSoBuoiDangXep;
    public bool CoTheChon => TrangThai == "active" && !Ban && !ThieuCho;
}

public sealed class Uc9LichNgayVm
{
    public DateOnly Ngay { get; set; }
    public List<Uc9BuoiVm> BuoiOffline { get; set; } = new();
    public List<Uc9LichPhongVm> LichTheoPhong { get; set; } = new();
    public int SoCanXep => BuoiOffline.Count(x => x.TrangThai == "pending" && x.CanXepLai);
}

public sealed class Uc9XepPhongVm
{
    public Uc9BuoiVm Buoi { get; set; } = new();
    public List<Uc9PhongGoiYVm> GoiY { get; set; } = new();
    public List<Uc9TinhTrangPhongVm> TinhTrangPhong { get; set; } = new();
    public bool CoPhongPhuHop => GoiY.Count > 0;
}

public readonly record struct Uc9KetQua(bool ThanhCong, string ThongBao);
