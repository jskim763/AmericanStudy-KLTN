using System;

namespace AmericanStudy.Web.Services;

// P6 / FR12: lịch mới không được bắt đầu trước thời gian nghiệp vụ.
// Luôn chạy ở máy chủ (POST trực tiếp cũng phải qua kiểm tra này).
// So sánh hai DateTime không có Kind theo cùng quy ước GIỜ VIỆT NAM.
public sealed class P6ThoiGianLichService
{
    private readonly TrainingTestClock _clock;

    public P6ThoiGianLichService(TrainingTestClock clock)
    {
        _clock = clock;
    }

    public string? KiemTraTaoLop(DateOnly ngayBatDauLop, DateTime? buoiDauTienVn)
    {
        DateTime hienTaiVn = _clock.BusinessNowVn;
        DateOnly homNay = DateOnly.FromDateTime(hienTaiVn);

        if (ngayBatDauLop < homNay)
            return $"Ngày bắt đầu lớp không được trước hôm nay theo đồng hồ nghiệp vụ ({homNay:dd/MM/yyyy}).";

        if (buoiDauTienVn.HasValue && buoiDauTienVn.Value <= hienTaiVn)
            return "Buổi học đầu tiên phải chưa bắt đầu tại thời điểm tạo lớp. Hãy đổi ngày bắt đầu hoặc ca học.";

        return null;
    }
}
