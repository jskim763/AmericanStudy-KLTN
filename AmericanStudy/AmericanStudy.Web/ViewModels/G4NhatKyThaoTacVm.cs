namespace AmericanStudy.Web.ViewModels;

public sealed class G4NhatKyThaoTacDongVm
{
    public DateTime ThoiDiem { get; init; }
    public string NguoiThucHien { get; init; } = "";
    public string HanhDong { get; init; } = "";
    public string DoiTuong { get; init; } = "";
    public string MaDoiTuong { get; init; } = "";
}

public sealed class G4NhatKyThaoTacVm
{
    public string TuNgay { get; set; } = "";
    public string DenNgay { get; set; } = "";
    public string NguoiThucHien { get; set; } = "";
    public string HanhDong { get; set; } = "";
    public string? Loi { get; set; }
    public int TongDong { get; set; }
    public int Trang { get; set; } = 1;
    public int TongTrang { get; set; } = 1;
    public List<G4NhatKyThaoTacDongVm> Dong { get; set; } = new();
}
