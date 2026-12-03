using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace AmericanStudy.Web.ViewModels;

// UC5 / FR27, FR45: ket qua test doc lap voi diem lam bai tren lop (UC4).
public sealed class Uc5HocVienDongVm
{
    public long Id { get; set; }
    public string MaHocVien { get; set; } = "";
    public string HoTen { get; set; } = "";
    public string TrangThai { get; set; } = "";
    public int SoLanDanhGia { get; set; }
}

public sealed class Uc5DanhSachVm
{
    public string? TuKhoa { get; set; }
    public List<Uc5HocVienDongVm> HocViens { get; set; } = new();
}

public sealed class Uc5ChiTietDiemVm
{
    public string TenThanhPhan { get; set; } = "";
    public byte ThuTu { get; set; }
    public decimal? Diem { get; set; }
    public decimal? DiemToiDa { get; set; }
}

public sealed class Uc5PhieuDiemVm
{
    public long Id { get; set; }
    public DateOnly NgayDanhGia { get; set; }
    public string Loai { get; set; } = "";
    public string ChuongTrinh { get; set; } = "";
    public string TrinhDo { get; set; } = "";
    public decimal Diem { get; set; }
    public decimal DiemToiDa { get; set; }
    public string? NhanXet { get; set; }
    public List<Uc5ChiTietDiemVm> ThanhPhan { get; set; } = new();
}

public sealed class Uc5BangDiemVm
{
    public long HocVienId { get; set; }
    public string MaHocVien { get; set; } = "";
    public string HoTen { get; set; } = "";
    public List<Uc5PhieuDiemVm> PhieuDiems { get; set; } = new();
}

public sealed class Uc5TrinhDoChonVm
{
    public long Id { get; set; }
    public long ChuongTrinhId { get; set; }
    public string TenHienThi { get; set; } = "";
}

public sealed class Uc5DiemThanhPhanNhapVm
{
    public long ThanhPhanDanhGiaId { get; set; }
    [ValidateNever] public long ChuongTrinhId { get; set; }
    [ValidateNever] public string TenThanhPhan { get; set; } = "";
    public decimal? Diem { get; set; }
    public decimal? DiemToiDa { get; set; }
}

public sealed class Uc5GhiCuoiKhoaVm
{
    [Range(1, long.MaxValue)]
    public long HocVienId { get; set; }

    [ValidateNever] public string MaHocVien { get; set; } = "";
    [ValidateNever] public string HoTen { get; set; } = "";
    [ValidateNever] public List<Uc5TrinhDoChonVm> TrinhDos { get; set; } = new();

    [Range(1, long.MaxValue, ErrorMessage = "Chọn trình độ được đánh giá.")]
    public long TrinhDoId { get; set; }

    [Required(ErrorMessage = "Nhập ngày đánh giá.")]
    public DateOnly NgayDanhGia { get; set; }

    [Required(ErrorMessage = "Nhập điểm tổng.")]
    public decimal? Diem { get; set; }

    [Required(ErrorMessage = "Nhập điểm tối đa.")]
    public decimal? DiemToiDa { get; set; }

    [StringLength(500, ErrorMessage = "Nhận xét tối đa 500 ký tự.")]
    public string? NhanXet { get; set; }

    public List<Uc5DiemThanhPhanNhapVm> ThanhPhan { get; set; } = new();
}

public sealed record Uc5KetQuaLuu(bool ThanhCong, string ThongBao, long? Id = null)
{
    public static Uc5KetQuaLuu Dat(string message, long id) => new(true, message, id);
    public static Uc5KetQuaLuu Loi(string message) => new(false, message);
}
