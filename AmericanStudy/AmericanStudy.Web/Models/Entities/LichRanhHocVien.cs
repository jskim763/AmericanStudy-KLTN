
using System;

namespace AmericanStudy.Web.Models.Entities;

// Bang lich_ranh_hoc_vien
public class LichRanhHocVien
{
    // Khoa chinh
    public long Id { get; set; }

    // Khoa ngoai den hoc_vien
    public long HocVienId { get; set; }

    // Thu trong tuan: 2 den 8
    public byte Thu { get; set; }

    // Gio bat dau va ket thuc
    public TimeOnly GioBatDau { get; set; }

    public TimeOnly GioKetThuc { get; set; }

    // Dieu huong den hoc vien
    public HocVien HocVien { get; set; } = null!;

    // Cot thoi gian ky thuat
    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
