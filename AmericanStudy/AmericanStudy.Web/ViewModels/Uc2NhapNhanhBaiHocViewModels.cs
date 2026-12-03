using System.ComponentModel.DataAnnotations;

namespace AmericanStudy.Web.ViewModels;

// UC2 / A1: nhap 15 bai trong mot trinh do + ky nang (khong ap dung Advanced).
public sealed class Uc2NhapNhanhBaiHocVm
{
    [Range(1, long.MaxValue, ErrorMessage = "Chọn chương trình.")]
    public long ChuongTrinhId { get; set; }

    [Range(1, long.MaxValue, ErrorMessage = "Chọn trình độ.")]
    public long TrinhDoId { get; set; }

    [Range(1, long.MaxValue, ErrorMessage = "Chọn kỹ năng.")]
    public long KyNangId { get; set; }

    [Required(ErrorMessage = "Dán đủ 15 dòng tên bài.")]
    [StringLength(4000, ErrorMessage = "Danh sách tên bài quá dài.")]
    public string DanhSachTenBai { get; set; } = "";

    public string? TokenXemTruoc { get; set; }
    public string TenBoBa { get; set; } = "";
    public List<Uc2NhapNhanhDongBaiVm> CacDong { get; set; } = new();
    public int SoBaiSeThem => CacDong.Count(x => x.SeThemMoi);
    public bool DaXemTruoc => !string.IsNullOrEmpty(TokenXemTruoc) && CacDong.Count == 15;
}

public sealed class Uc2NhapNhanhDongBaiVm
{
    public int SoThuTu { get; set; }
    public string TenBai { get; set; } = "";
    public bool SeThemMoi { get; set; }
    public string TrangThai { get; set; } = "";
}
