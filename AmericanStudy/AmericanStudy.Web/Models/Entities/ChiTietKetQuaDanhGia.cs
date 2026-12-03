
namespace AmericanStudy.Web.Models.Entities;

// Diem tung thanh phan cua mot lan danh gia
// Vi du IELTS: Reading, Writing, Listening, Speaking
public class ChiTietKetQuaDanhGia
{
    // Khoa chinh
    public long Id { get; set; }

    // Ket qua danh gia cha
    public long KetQuaDanhGiaId { get; set; }

    public KetQuaDanhGia KetQuaDanhGia { get; set; } = null!;

    // Thanh phan duoc cham diem
    public long ThanhPhanDanhGiaId { get; set; }

    public ThanhPhanDanhGia ThanhPhanDanhGia { get; set; } = null!;

    // Diem dat duoc
    public decimal Diem { get; set; }

    // Diem toi da theo de danh gia
    public decimal DiemToiDa { get; set; }
}
