namespace AmericanStudy.Web.ViewModels;

// Display-only data. No account IDs, teaching profile IDs or technical fields.
public sealed class G5GiangVienCaNhanVm
{
    public G5HoSoGiangVienVm? HoSo { get; init; }
    public IReadOnlyList<G5LichRanhGiangVienVm> LichRanh { get; init; }
        = Array.Empty<G5LichRanhGiangVienVm>();
}

public sealed class G5HoSoGiangVienVm
{
    public string HoTen { get; init; } = string.Empty;
    public string SoDienThoai { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string Loai { get; init; } = string.Empty;
    public string? TenKyNang { get; init; }
    public string? TenChuongTrinh { get; init; }
    public string? LinkOnline { get; init; }
    public DateOnly? NgayNgungDay { get; init; }
    public bool DangGiangDay { get; init; }
}

public sealed class G5LichRanhGiangVienVm
{
    public byte Thu { get; init; }
    public TimeOnly GioBatDau { get; init; }
    public TimeOnly GioKetThuc { get; init; }
}
