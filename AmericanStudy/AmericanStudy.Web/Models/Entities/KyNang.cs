
using System;

namespace AmericanStudy.Web.Models.Entities;

// Danh muc ky nang thuoc chuong trinh dao tao
// IELTS: Reading + Writing, Listening + Speaking
// SAT: Math, Verbal
// Debate: Debate
public class KyNang
{
    // Khoa chinh: BIGINT IDENTITY
    public long Id { get; set; }

    // Chuong trinh so huu ky nang
    public long ChuongTrinhId { get; set; }

    public ChuongTrinh ChuongTrinh { get; set; } = null!;

    // Ma ky nang: RW, LS, MATH, VERBAL, DEBATE
    public string MaKyNang { get; set; } = string.Empty;

    // Ten hien thi cua ky nang
    public string TenKyNang { get; set; } = string.Empty;

    // Thu tu hien thi: TINYINT
    public byte ThuTu { get; set; }

    // Cot thoi gian ky thuat
    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
