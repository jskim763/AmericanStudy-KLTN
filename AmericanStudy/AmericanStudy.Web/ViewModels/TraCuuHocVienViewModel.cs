
using System.Collections.Generic;

namespace AmericanStudy.Web.ViewModels;

// ==========================================
// VIEWMODEL MAN HINH TRA CUU HOC VIEN
// UC1 - USE CASE V6
// ==========================================
public class TraCuuHocVienViewModel
{
    // Tim theo ma, ten, so dien thoai, email
    public string TuKhoa { get; set; } = string.Empty;

    // Trang thai loc:
    // studying, paused, quit
    // Rong = tat ca trang thai
    public string TrangThai { get; set; } = string.Empty;

    // Chi hien thi hoc vien dang hoc
    // nhung chua thuoc lop chinh nao
    public bool ChiChuaCoLop { get; set; }

    // Chi hien thi hoc vien do
    // nhan vien dang dang nhap phu trach
    public bool ChiCuaToi { get; set; }

    public long? ChuongTrinhId { get; set; }
    public long? TrinhDoId { get; set; }
    public List<Uc1DanhMucLocVm> ChuongTrinhs { get; set; } = new();
    public List<Uc1TrinhDoLocVm> TrinhDos { get; set; } = new();

    // Ket qua tra cuu tu SQL Server
    public List<HocVienDanhSachItemViewModel> DanhSach
        { get; set; } = new();
}

// ==========================================
// THONG TIN MOT HOC VIEN TRONG DANH SACH
// ==========================================
public class HocVienDanhSachItemViewModel
{
    public long Id { get; set; }

    public string MaHocVien { get; set; }
        = string.Empty;

    public string HoTen { get; set; }
        = string.Empty;

    public string SoDienThoai { get; set; }
        = string.Empty;

    public string Email { get; set; }
        = string.Empty;

    // studying, paused, quit
    public string TrangThai { get; set; }
        = string.Empty;

    // Trinh do hien tai neu da co
    public string TenTrinhDo { get; set; }
        = string.Empty;

    public string TenChuongTrinh { get; set; } = string.Empty;
    public string? LopChinhHienTai { get; set; }

    // Tai khoan nhan vien phu trach
    public string NguoiPhuTrach { get; set; }
        = string.Empty;

    // Tinh tu du lieu thanh_vien_lop
    // Khong luu thanh cot trong CSDL
    public bool ChuaCoLop { get; set; }
}

// Danh muc loc lay tu DB, khong doc tham so truong hop tu client.
public class Uc1DanhMucLocVm
{
    public long Id { get; set; }
    public string Ten { get; set; } = "";
}

public sealed class Uc1TrinhDoLocVm : Uc1DanhMucLocVm
{
    public long ChuongTrinhId { get; set; }
}
