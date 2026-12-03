using System;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using AmericanStudy.Web.Data;
using Microsoft.EntityFrameworkCore;

namespace AmericanStudy.Web.Services;

// SQL-tho INSERT nhat ky khong di qua EF SaveChangesInterceptor.
// V2 chi Test: tham so hoa gio nghiep vu va bo sung hai dong ho vao JSON.
// Tat/v1: giu nguyen SYSDATETIME() cua SQL Server, khong doi hanh vi cu.
public static class TimeTestDirectSqlAudit
{
    public static Task<int> GhiAsync(
        AmericanStudyDbContext db,
        TrainingTestClock clock,
        long actorId,
        string hanhDong,
        string doiTuong,
        string maDoiTuong,
        string? chiTiet)
    {
        if (!clock.IsUnified)
        {
            return db.Database.ExecuteSqlInterpolatedAsync($@"
                INSERT INTO dbo.nhat_ky_thao_tac
                    (nguoi_thuc_hien_id, hanh_dong, doi_tuong,
                     ma_doi_tuong, thoi_diem, chi_tiet)
                VALUES
                    ({actorId}, {hanhDong}, {doiTuong},
                     {maDoiTuong}, SYSDATETIME(), {chiTiet})");
        }

        // Thoi diem nghiep vu la gio VN (DATETIME2(0) khong luu offset).
        // Khong dung DateTime.UtcNow cho quyet dinh nghiep vu.
        var thoiDiemNghiepVu = clock.BusinessNowVn;
        var chiTietHaiDongHo = BoSungHaiDongHo(chiTiet, thoiDiemNghiepVu);
        return db.Database.ExecuteSqlInterpolatedAsync($@"
            INSERT INTO dbo.nhat_ky_thao_tac
                (nguoi_thuc_hien_id, hanh_dong, doi_tuong,
                 ma_doi_tuong, thoi_diem, chi_tiet)
            VALUES
                ({actorId}, {hanhDong}, {doiTuong},
                 {maDoiTuong}, {thoiDiemNghiepVu}, {chiTietHaiDongHo})");
    }

    private static string BoSungHaiDongHo(string? chiTiet, DateTime nowVn)
    {
        JsonNode? json;
        try
        {
            json = string.IsNullOrWhiteSpace(chiTiet)
                ? new JsonObject() : JsonNode.Parse(chiTiet);
        }
        catch (JsonException)
        {
            json = new JsonObject { ["duLieuGoc"] = chiTiet };
        }

        var body = json as JsonObject ??
            new JsonObject { ["duLieuGoc"] = json?.DeepClone() };
        body["thoiDiemThucUtc"] = DateTimeOffset.UtcNow.ToString("O");
        body["thoiDiemNghiepVu"] = nowVn.ToString("yyyy-MM-dd'T'HH:mm:ss");
        body["timeTestMode"] = "v2";
        body["kichBanId"] = "TEST-V2";
        return body.ToJsonString();
    }
}
