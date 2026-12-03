using System;

namespace AmericanStudy.Web.Ui;

// Presentation only. Never use labels for authorization or state transitions.
public sealed record AsBadgeValue(string Text, string CssClass);

public static class AsBadge
{
    public static AsBadgeValue For(string? raw)
    {
        var value = raw?.Trim() ?? string.Empty;
        return value.ToLowerInvariant() switch
        {
            "active" => new("Đang hoạt động", "as-badge-success"),
            "studying" => new("Đang học", "as-badge-success"),
            "locked" => new("Đã chốt", "as-badge-success"),
            "pending" => new("Chưa chốt", "as-badge-warning"),
            "paused" => new("Tạm dừng", "as-badge-warning"),
            "cancelled" or "canceled" => new("Đã hủy", "as-badge-muted"),
            "closed" => new("Đã đóng", "as-badge-muted"),
            "quit" => new("Nghỉ hẳn", "as-badge-muted"),
            "teacher" => new("Giáo viên", "as-badge-neutral"),
            "assistant" => new("Trợ giảng", "as-badge-neutral"),
            "regular" => new("Theo lịch", "as-badge-neutral"),
            "extra" => new("Bổ sung", "as-badge-neutral"),
            "makeup" => new("Học bù", "as-badge-neutral"),
            "online" => new("Trực tuyến", "as-badge-neutral"),
            "offline" => new("Trực tiếp", "as-badge-neutral"),
            _ => new(string.IsNullOrWhiteSpace(value) ? "—" : value, "as-badge-muted")
        };
    }

    public static AsBadgeValue ForSessionLabel(string? label)
    {
        return label?.Trim() switch
        {
            "Đã chốt" => new("Đã chốt", "as-badge-success"),
            "Đang diễn ra" => new("Đang diễn ra", "as-badge-neutral"),
            "Chờ chốt" or "Chưa chốt" => new("Chờ chốt", "as-badge-warning"),
            "Đã hủy" => new("Đã hủy", "as-badge-muted"),
            "Chưa diễn ra" => new("Chưa diễn ra", "as-badge-muted"),
            _ => new(label ?? "—", "as-badge-muted")
        };
    }
}
