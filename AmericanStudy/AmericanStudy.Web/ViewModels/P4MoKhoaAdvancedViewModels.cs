using System.ComponentModel.DataAnnotations;

namespace AmericanStudy.Web.ViewModels;

// P4/BR20: giu nguyen lop Advanced, moi ky nang co 15 buoi theo lich moi.
public sealed class P4AdvancedNhanSuVm
{
    public long Id { get; set; }
    public string HoTen { get; set; } = "";
}

public sealed class P4AdvancedCaMoKhoaVm
{
    public long KyNangId { get; set; }
    public string TenKyNang { get; set; } = "";
    public long CaHocId { get; set; }

    [Range(2, 8)]
    public byte Thu { get; set; }
    public TimeOnly GioBatDau { get; set; }
    public TimeOnly GioKetThuc { get; set; }
    [Range(1, long.MaxValue)]
    public long GiangVienId { get; set; }
    public long? TroGiangId { get; set; }

    public int DaChotDaDienRa { get; set; }
    public int DaHuy { get; set; }
    public int ChuaChot { get; set; }
    public List<P4AdvancedNhanSuVm> GiaoViens { get; set; } = new();
    public List<P4AdvancedNhanSuVm> TroGiangs { get; set; } = new();
}

public sealed class P4MoKhoaAdvancedVm
{
    [Range(1, long.MaxValue)]
    public long LopHocId { get; set; }
    public string MaLop { get; set; } = "";
    public string TenTrinhDo { get; set; } = "";
    public DateOnly NgayDoiChieu { get; set; }
    public int SoKhoaDaHoanTat { get; set; }
    public DateOnly? NgayBuoiTheoLichCuoi { get; set; }
    public DateOnly NgayBatDauSomNhat { get; set; }

    [Required]
    public DateOnly NgayBatDauKhoaMoi { get; set; }
    [Required, StringLength(64, MinimumLength = 64)]
    public string ChuKyDoiChieu { get; set; } = "";
    public bool DaHoanTatChotDanhSach { get; set; }
    public bool DaKiemTraGiangVienVaLich { get; set; }
    // FR51: canh bao ngoai lich ranh khong duoc am tham bo qua.
    public bool DaXacNhanCanhBao { get; set; }
    public bool DaXemTruocCanhBao { get; set; }
    public string ChuKyCanhBao { get; set; } = "";
    public List<string> CanhBaoDoiChieu { get; set; } = new();
    public List<string> CanhBaoCanXacNhan { get; set; } = new();

    public List<P4AdvancedCaMoKhoaVm> CacCa { get; set; } = new();
    public List<string> LyDoChuaTheMo { get; set; } = new();
    public bool DuDieuKien => LyDoChuaTheMo.Count == 0;
}
