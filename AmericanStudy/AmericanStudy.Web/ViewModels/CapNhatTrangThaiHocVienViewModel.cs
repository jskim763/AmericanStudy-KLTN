
using System;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace AmericanStudy.Web.ViewModels;

// UC1 - Cap nhat trang thai hoc vien
// Theo BR09, BR10, BR11, BR21 va FR38
public class CapNhatTrangThaiHocVienViewModel
{
    // ID ho so can thay doi
    [Range(1, long.MaxValue,
        ErrorMessage = "Mã hồ sơ không hợp lệ.")]
    public long HocVienId { get; set; }

    // Thong tin chi hien thi.
    // Controller phai lay lai tu database.
    [ValidateNever]
    public string MaHocVien { get; set; }
        = string.Empty;

    [ValidateNever]
    public string HoTen { get; set; }
        = string.Empty;

    [ValidateNever]
    public string TrangThaiHienTai { get; set; }
        = string.Empty;

    // Trang thai nguoi dung yeu cau
    [Required(
        ErrorMessage = "Vui lòng chọn trạng thái mới.")]
    [RegularExpression(
        "^(studying|paused|quit)$",
        ErrorMessage = "Trạng thái không hợp lệ.")]
    [Display(Name = "Trạng thái mới")]
    public string? TrangThaiMoi { get; set; }

    // Ghi chu khong bat buoc
    [StringLength(500,
        ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    [Display(Name = "Ghi chú")]
    public string? GhiChu { get; set; }

    // Bao ve thao tac co tac dong den
    // lop hoc, hop dong va canh bao.
    // Controller phai kiem tra gia tri true.
    [Display(Name =
        "Tôi đã kiểm tra tác động của việc đổi trạng thái")]
    public bool DaXacNhanTacDong { get; set; }
}
