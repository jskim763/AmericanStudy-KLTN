
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace AmericanStudy.Web.ViewModels;

// ==========================================
// UC3 / P6 - TAO LOP HOC
// American Study
//
// BR05 - Trinh do co dinh theo lop
// BR13 - Bat buoc co giao vien khi tao lop
// BR15 - Suc chua theo hinh thuc/loai lop
// BR25 - Sinh 15 buoi moi ky nang theo ca goc
// BR26 - Kiem tra lich giang vien
// ==========================================

public class TaoLopHocViewModel
{
    // ======================================
    // 1. THONG TIN LOP HOC
    // ======================================

    [Required(
        ErrorMessage = "Vui lòng nhập mã lớp.")]
    [Display(Name = "Mã lớp")]
    public string MaLop { get; set; }
        = string.Empty;

    [Required(
        ErrorMessage = "Vui lòng chọn trình độ.")]
    [Range(
        1,
        long.MaxValue,
        ErrorMessage = "Trình độ không hợp lệ.")]
    [Display(Name = "Trình độ")]
    public long? TrinhDoId { get; set; }
    
    [Required(
        ErrorMessage = "Vui lòng chọn chương trình đào tạo.")]
    [Range(
        1,
        long.MaxValue,
        ErrorMessage = "Chương trình đào tạo không hợp lệ.")]
    [Display(Name = "Chương trình đào tạo")]
    public long? ChuongTrinhId { get; set; }

    [Required(
        ErrorMessage = "Vui lòng chọn hình thức và loại lớp.")]
    [Range(
        1,
        long.MaxValue,
        ErrorMessage = "Hình thức - loại lớp không hợp lệ.")]
    [Display(Name = "Hình thức - loại lớp")]
    public long? HinhThucLoaiLopId { get; set; }

    [Required(
        ErrorMessage = "Vui lòng chọn ngày bắt đầu.")]
    [DataType(DataType.Date)]
    [Display(Name = "Ngày bắt đầu")]
    public DateOnly? NgayBatDau { get; set; }

    // GV/TA duoc phan cong cho TUNG KY NANG trong DanhSachCaHoc.
    // TA ho so khong co chuyen mon co dinh.

    // ======================================
    // 3. DANH SACH CA HOC
    // ======================================

    [MinLength(
        1,
        ErrorMessage = "Lớp phải có ca cho mọi kỹ năng.")]
    public List<CaHocTaoLopViewModel>
        DanhSachCaHoc { get; set; } = new();

    // ======================================
    // LUU Y NGHIEP VU
    // ======================================

    // Khong chon phong hoc tai day.
    // Phong duoc xep cho tung buoi Offline.
    //
    // Khong tao san 15 buoi trong ViewModel.
    // Controller/Service sinh buoi khi luu.
    //
    // Khong tin ID giao vien tu trinh duyet.
    // Controller phai kiem tra lai SQL Server.
}

// ==========================================
// MOT CA HOC TRONG TUAN
// ==========================================

public class CaHocTaoLopViewModel : IValidatableObject
{
    // Ky nang cua ca: 1 ca bat buoc cho moi ky nang (K29)
    [Required(ErrorMessage = "Thiếu kỹ năng của ca học.")]
    [Range(1, long.MaxValue, ErrorMessage = "Kỹ năng không hợp lệ.")]
    public long? KyNangId { get; set; }

    // GV dung chuyen mon cua ky nang (bat buoc)
    [Required(ErrorMessage = "Vui lòng chọn GV cho kỹ năng này.")]
    [Range(1, long.MaxValue, ErrorMessage = "Giáo viên không hợp lệ.")]
    public long? GiangVienId { get; set; }

    // TA ho tro ky nang nay, ho so TA.KyNangId phai NULL
    [Range(1, long.MaxValue, ErrorMessage = "Trợ giảng không hợp lệ.")]
    public long? TroGiangId { get; set; }
    // Thu 2 den Chu nhat.
    // 2 = Thu Hai
    // 3 = Thu Ba
    // 4 = Thu Tu
    // 5 = Thu Nam
    // 6 = Thu Sau
    // 7 = Thu Bay
    // 8 = Chu nhat

    [Required(
        ErrorMessage = "Vui lòng chọn thứ.")]
    [Range(
        2,
        8,
        ErrorMessage = "Thứ trong tuần không hợp lệ.")]
    [Display(Name = "Thứ")]
    public byte? Thu { get; set; }

    // ======================================
    // GIO BAT DAU
    // ======================================

    [Required(
        ErrorMessage = "Vui lòng nhập giờ bắt đầu.")]
    [DataType(DataType.Time)]
    [Display(Name = "Giờ bắt đầu")]
    public TimeOnly? GioBatDau { get; set; }

    // ======================================
    // GIO KET THUC
    // ======================================

    [Required(
        ErrorMessage = "Vui lòng nhập giờ kết thúc.")]
    [DataType(DataType.Time)]
    [Display(Name = "Giờ kết thúc")]
    public TimeOnly? GioKetThuc { get; set; }

    // ======================================
    // KIEM TRA THOI GIAN CUA MOT CA
    // ======================================

    public IEnumerable<ValidationResult> Validate(
        ValidationContext validationContext)
    {
        if (GioBatDau.HasValue &&
            GioKetThuc.HasValue &&
            GioKetThuc.Value <= GioBatDau.Value)
        {
            yield return new ValidationResult(
                "Giờ kết thúc phải sau giờ bắt đầu.",
                new[] { nameof(GioKetThuc) });
        }
    }
}
