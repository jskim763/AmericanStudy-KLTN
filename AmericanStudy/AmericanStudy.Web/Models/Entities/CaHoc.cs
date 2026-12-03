
using System;
using System.Collections.Generic;

namespace AmericanStudy.Web.Models.Entities;

// Bang ca_hoc
public class CaHoc
{
    // Khoa chinh
    public long Id { get; set; }

    // Khoa ngoai den lop_hoc
    public long LopHocId { get; set; }

    // Dieu huong den lop hoc
    public LopHoc LopHoc { get; set; } = null!;

    // Moi ca hoc thuoc dung mot ky nang
    public long KyNangId { get; set; }

    // Dieu huong den ky nang cua ca
    public KyNang KyNang { get; set; } = null!;

    // Moi ca co the sinh nhieu buoi hoc
    public ICollection<BuoiHoc> BuoiHocs { get; set; }
        = new List<BuoiHoc>();

    // Thu trong tuan: 2 den 8
    public byte Thu { get; set; }

    // Gio bat dau
    public TimeOnly GioBatDau { get; set; }

    // Gio ket thuc
    public TimeOnly GioKetThuc { get; set; }

    // Cot thoi gian ky thuat
    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
