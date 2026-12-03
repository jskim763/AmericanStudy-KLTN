
using System;
using System.Collections.Generic;
namespace AmericanStudy.Web.Models.Entities;

// Danh muc thanh phan danh gia cua chuong trinh
// IELTS: Reading, Writing, Listening, Speaking
// SAT: Math, Verbal
// Debate: chua co thanh phan danh gia
public class ThanhPhanDanhGia
{
    // Khoa chinh
    public long Id { get; set; }

    // Chuong trinh so huu thanh phan
    public long ChuongTrinhId { get; set; }

    public ChuongTrinh ChuongTrinh { get; set; } = null!;

    // Ma thanh phan trong chuong trinh
    public string MaThanhPhan { get; set; } = string.Empty;

    // Ten thanh phan hien thi
    public string TenThanhPhan { get; set; } = string.Empty;

    // Thu tu hien thi tren phieu diem
    public byte ThuTu { get; set; }

    // Danh sach diem da ghi cho thanh phan nay
    public ICollection<ChiTietKetQuaDanhGia> ChiTietKetQuaDanhGias { get; set; }
        = new List<ChiTietKetQuaDanhGia>();

}
