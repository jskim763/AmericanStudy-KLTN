
using System;
using System.Collections.Generic;
namespace AmericanStudy.Web.Models.Entities;

// Bang chuong_trinh
// Danh muc chuong trinh dao tao: IELTS, SAT, Debate
public class ChuongTrinh
{
    // Khoa chinh
    public long Id { get; set; }

    // Ma chuong trinh - duy nhat
    public string MaChuongTrinh { get; set; } = string.Empty;

    // Ten chuong trinh
    public string TenChuongTrinh { get; set; } = string.Empty;

    // Cot thoi gian ky thuat
    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    // Mot chuong trinh co nhieu ky nang
    public ICollection<KyNang> KyNangs { get; set; } = new List<KyNang>();

    // Danh sach thanh phan danh gia cua chuong trinh
    // Khac voi KyNangs: dung de cham diem, khong phai xep lich
    public ICollection<ThanhPhanDanhGia> ThanhPhanDanhGias { get; set; }
        = new List<ThanhPhanDanhGia>();

}
