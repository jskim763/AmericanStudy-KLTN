
using System;

namespace AmericanStudy.Web.Models.Entities;

// Bang thanh_vien_lop
public class ThanhVienLop
{
    // Khoa chinh
    public long Id { get; set; }

    // Hoc vien tham gia lop
    public long HocVienId { get; set; }

    public HocVien HocVien { get; set; } = null!;

    // Lop hoc duoc tham gia
    public long LopHocId { get; set; }

    public LopHoc LopHoc { get; set; } = null!;

    // Ngay bat dau tham gia lop
    public DateOnly NgayVao { get; set; }

    // Ngay ra lop, NULL neu van dang tham gia
    public DateOnly? NgayRa { get; set; }

    // Cot thoi gian ky thuat
    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
