using System.ComponentModel.DataAnnotations;
using AmericanStudy.Web.Models.Entities;

namespace AmericanStudy.Web.ViewModels;

// UC2 / FR07: Chuong trinh moi co it nhat mot ky nang va mot trinh do cuoi
// trong cung mot transaction, khong tao chuong trinh rong.
public class Uc2TaoChuongTrinhVm
{
    [Required(ErrorMessage = "Nhập mã chương trình.")]
    [StringLength(20, ErrorMessage = "Mã tối đa 20 ký tự.")]
    public string MaChuongTrinh { get; set; } = "";

    [Required(ErrorMessage = "Nhập tên chương trình.")]
    [StringLength(100, ErrorMessage = "Tên tối đa 100 ký tự.")]
    public string TenChuongTrinh { get; set; } = "";

    [Required(ErrorMessage = "Nhập mã kỹ năng đầu tiên.")]
    [StringLength(20)]
    public string MaKyNang { get; set; } = "";

    [Required(ErrorMessage = "Nhập tên kỹ năng đầu tiên.")]
    [StringLength(100)]
    public string TenKyNang { get; set; } = "";

    [Range(1, 255)]
    public byte ThuTuKyNang { get; set; } = 1;

    [Required(ErrorMessage = "Nhập tên trình độ đầu tiên.")]
    [StringLength(50)]
    public string TenTrinhDo { get; set; } = "";

    [Range(1, 255)]
    public byte ThuTuTrinhDo { get; set; } = 3;

    [Range(1, 255)]
    public byte SoBuoiChuan { get; set; } = 15;
}

public class Uc2SuaChuongTrinhVm
{
    [Range(1, long.MaxValue)] public long Id { get; set; }
    [Required, StringLength(20)] public string MaChuongTrinh { get; set; } = "";
    [Required, StringLength(100)] public string TenChuongTrinh { get; set; } = "";
}

public class Uc2ThemKyNangVm
{
    [Range(1, long.MaxValue)] public long ChuongTrinhId { get; set; }
    [Required, StringLength(20)] public string MaKyNang { get; set; } = "";
    [Required, StringLength(100)] public string TenKyNang { get; set; } = "";
    [Range(1, 255)] public byte ThuTu { get; set; } = 1;
}

public class Uc2SuaTenKyNangVm
{
    [Range(1, long.MaxValue)] public long Id { get; set; }
    [Range(1, long.MaxValue)] public long ChuongTrinhId { get; set; }
    [Required, StringLength(100)] public string TenKyNang { get; set; } = "";
}

public class Uc2ThemTrinhDoVm
{
    [Range(1, long.MaxValue)] public long ChuongTrinhId { get; set; }
    [Required, StringLength(50)] public string TenTrinhDo { get; set; } = "";
    [Range(1, 255)] public byte ThuTu { get; set; } = 1;
    [Range(1, 255)] public byte SoBuoiChuan { get; set; } = 15;
}

public class Uc2SuaTrinhDoVm : Uc2ThemTrinhDoVm
{
    [Range(1, long.MaxValue)] public long Id { get; set; }
}

public class Uc2ThemThanhPhanVm
{
    [Range(1, long.MaxValue)] public long ChuongTrinhId { get; set; }
    [Required, StringLength(20)] public string MaThanhPhan { get; set; } = "";
    [Required, StringLength(100)] public string TenThanhPhan { get; set; } = "";
    [Range(1, 255)] public byte ThuTu { get; set; } = 1;
}

public class Uc2SuaThanhPhanVm
{
    [Range(1, long.MaxValue)] public long Id { get; set; }
    [Range(1, long.MaxValue)] public long ChuongTrinhId { get; set; }
    [Required, StringLength(100)] public string TenThanhPhan { get; set; } = "";
    [Range(1, 255)] public byte ThuTu { get; set; } = 1;
}

public class Uc2ChiTietChuongTrinhVm
{
    public ChuongTrinh ChuongTrinh { get; set; } = null!;
    public List<KyNang> KyNangs { get; set; } = new();
    public List<TrinhDo> TrinhDos { get; set; } = new();
    public List<ThanhPhanDanhGia> ThanhPhans { get; set; } = new();
    public bool DaCoLop { get; set; }
}

public class Uc2TrinhDoKyNangThieuBaiVm
{
    public long TrinhDoId { get; set; }
    public long KyNangId { get; set; }
    public string ChuongTrinh { get; set; } = "";
    public string TrinhDo { get; set; } = "";
    public string KyNang { get; set; } = "";
    public int SoBaiCanCo { get; set; }
    public int SoBaiDaCo { get; set; }
    public string BaiConThieu { get; set; } = "";
}

public class Uc2BaiHocVm
{
    public long Id { get; set; }
    [Range(1, long.MaxValue, ErrorMessage = "Chọn trình độ.")]
    public long TrinhDoId { get; set; }
    [Range(1, long.MaxValue, ErrorMessage = "Chọn kỹ năng.")]
    public long KyNangId { get; set; }
    [Range(1, 255, ErrorMessage = "Số thứ tự phải lớn hơn 0.")]
    public byte SoThuTu { get; set; } = 1;
    [Required(ErrorMessage = "Nhập tên bài học.")]
    [StringLength(200)] public string TenBai { get; set; } = "";
    public string? NoiDungChuan { get; set; }
}

public class Uc2DanhSachBaiHocVm
{
    public long? ChuongTrinhId { get; set; }
    public long? TrinhDoId { get; set; }
    public long? KyNangId { get; set; }
    public List<ChuongTrinh> ChuongTrinhs { get; set; } = new();
    public List<TrinhDo> TrinhDos { get; set; } = new();
    public List<KyNang> KyNangs { get; set; } = new();
    public List<BaiHoc> BaiHocs { get; set; } = new();
    public List<Uc2TrinhDoKyNangThieuBaiVm> D17 { get; set; } = new();
}
