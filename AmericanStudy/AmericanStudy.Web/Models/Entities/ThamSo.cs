
namespace AmericanStudy.Web.Models.Entities;

public static class KhoaThamSo
{
    public const string NguongVangLienTiep = "nguong_vang_lien_tiep";
    public const string NguongSoDuCanhBao = "nguong_so_du_canh_bao";
    public const string NguongSiSoDongLop = "nguong_si_so_dong_lop";
}

public class ThamSo
{
    public string Khoa { get; set; } = string.Empty;

    public string GiaTri { get; set; } = string.Empty;
}
