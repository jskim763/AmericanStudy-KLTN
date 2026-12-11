using System;
using System.Collections.Generic;

namespace AmericanStudy.Web.ViewModels;

public sealed record G6KyNangRow(string TenKyNang, int DaDay, int TheoLich,
    int ChuaChot, int DaHuy, int DaChotTuongLai);
public sealed record G6CaRow(string TenKyNang, byte Thu, TimeOnly BatDau, TimeOnly KetThuc);
public sealed record G6PhanCongRow(string TenKyNang, string VaiTro, string HoTen,
    DateOnly TuNgay, DateOnly? DenNgay, string TrangThai, DateOnly? NgayNgungDay);
public sealed record G6ThanhVienRow(string MaHocVien, string HoTen, DateOnly NgayVao,
    DateOnly? NgayRa, string TrangThaiHocVien, string TrangThaiThanhVien);
public sealed record G6BuoiRow(long Id, DateOnly Ngay, TimeOnly BatDau, TimeOnly KetThuc,
    string TenKyNang, string? BaiHoc, string LoaiBuoi, string TrangThai,
    string GiaoVien, string TroGiang, string DiaDiem);

public sealed class G6LopHocChiTietVm
{
    public long Id { get; init; }
    public string MaLop { get; init; } = "";
    public string ChuongTrinh { get; init; } = "";
    public string TrinhDo { get; init; } = "";
    public string HinhThuc { get; init; } = "";
    public string LoaiLop { get; init; } = "";
    public string TrangThai { get; init; } = "";
    public DateOnly NgayBatDau { get; init; }
    public DateOnly NgayDoiChieu { get; init; }
    public bool LaTrinhDoCuoi { get; init; }
    public int SoBuoiChuan { get; init; }
    public int SucChua { get; init; }
    public int SiSo { get; init; }
    public int ChoNgayVao { get; init; }
    public string Tab { get; init; } = "tong-quan";
    public int Trang { get; set; } = 1;
    public int TongTrang { get; set; } = 1;
    public int TongBuoi { get; set; }
    public List<G6KyNangRow> KyNangs { get; init; } = new();
    public List<G6CaRow> CaHocs { get; set; } = new();
    public List<G6PhanCongRow> PhanCongs { get; set; } = new();
    public List<G6ThanhVienRow> ThanhViens { get; set; } = new();
    public List<G6BuoiRow> BuoiHocs { get; } = new();
}
