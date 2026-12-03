
using System;

namespace AmericanStudy.Web.Models.Entities;

// Bang phan_cong_giang_day
public class PhanCongGiangDay
{
    // Khoa chinh
    public long Id { get; set; }

    // Lop hoc duoc phan cong
    public long LopHocId { get; set; }

    public LopHoc LopHoc { get; set; } = null!;

    // Ky nang duoc phan cong giang day hoac ho tro
    public long KyNangId { get; set; }

    // Dieu huong den ky nang duoc phan cong
    public KyNang KyNang { get; set; } = null!;

    // Giang vien duoc phan cong
    public long GiangVienId { get; set; }

    public GiangVien GiangVien { get; set; } = null!;

    // Vai tro trong lop: teacher / assistant
    public string VaiTro { get; set; } = string.Empty;

    // Ngay bat dau phan cong
    public DateOnly NgayBatDau { get; set; }

    // Ngay ket thuc, NULL neu van duoc phan cong
    public DateOnly? NgayKetThuc { get; set; }

    // Cot thoi gian ky thuat
    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
