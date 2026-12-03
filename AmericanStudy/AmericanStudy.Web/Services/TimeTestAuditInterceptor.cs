using System;
using System.Linq;
using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using AmericanStudy.Web.Models.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace AmericanStudy.Web.Services;

// Time Test v2 only: central audit enrichment in SAME SaveChanges transaction.
// This class does not change Identity clock, cookie expiry or existing schemas.
public sealed class TimeTestAuditInterceptor : SaveChangesInterceptor
{
    private readonly TrainingTestClock _clock;
    private readonly IHttpContextAccessor _http;

    public TimeTestAuditInterceptor(TrainingTestClock clock, IHttpContextAccessor http)
    {
        _clock = clock;
        _http = http;
    }

    private void BeforeSave(DbContext? db)
    {
        if (!_clock.IsUnified || db == null) return;
        var entries = db.ChangeTracker.Entries().ToList();
        // Identity account, roles and login tables deliberately are NOT business mutations.
        var businessChanges = entries.Where(e =>
            (e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted) &&
            e.Entity is not NhatKyThaoTac && e.Entity is not NguoiDung &&
            !IsIdentityInfrastructure(e)).ToList();
        var audits = entries.Where(e => e.Entity is NhatKyThaoTac &&
            e.State == EntityState.Added).Select(e => (NhatKyThaoTac)e.Entity).ToList();
        if (businessChanges.Count == 0 && audits.Count == 0) return;

        // Some existing workflow paths use two SaveChanges calls (data first, then audit).
        // Add a minimal trace for the first call; never omit the business clock anchor.
        if (businessChanges.Count != 0 && audits.Count == 0)
        {
            string? principalId = _http.HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!long.TryParse(principalId, out long actorId) || actorId <= 0)
                throw new InvalidOperationException(
                    "Time Test v2: thao tac nghiep vu khong co tai khoan dang nhap de ghi audit.");
            string[] touched = businessChanges.Select(x => x.Metadata.GetTableName() ?? x.Metadata.ClrType.Name)
                .Distinct().Take(20).ToArray();
            var audit = new NhatKyThaoTac
            {
                NguoiThucHienId = actorId,
                HanhDong = "Time Test v2 - Dấu mốc ghi nghiệp vụ",
                DoiTuong = "time_test",
                MaDoiTuong = "v2",
                ChiTiet = JsonSerializer.Serialize(new { bangThayDoi = touched,
                    soDoiTuong = businessChanges.Count })
            };
            db.Add(audit);
            audits.Add(audit);
        }

        var nowRealUtc = DateTimeOffset.UtcNow.ToString("O");
        var nowVn = _clock.BusinessNowVn;
        string businessStamp = nowVn.ToString("yyyy-MM-dd'T'HH:mm:ss");
        foreach (var audit in audits)
        {
            audit.ThoiDiem = nowVn;
            JsonNode? json;
            try { json = string.IsNullOrWhiteSpace(audit.ChiTiet)
                ? new JsonObject() : JsonNode.Parse(audit.ChiTiet); }
            catch (JsonException) { json = new JsonObject { ["duLieuGoc"] = audit.ChiTiet }; }
            JsonObject body = json as JsonObject ??
                new JsonObject { ["duLieuGoc"] = json?.DeepClone() };
            body["thoiDiemThucUtc"] = nowRealUtc;
            body["thoiDiemNghiepVu"] = businessStamp;
            body["timeTestMode"] = "v2";
            body["kichBanId"] = "TEST-V2";
            audit.ChiTiet = body.ToJsonString();
        }
    }

    private static bool IsIdentityInfrastructure(EntityEntry entry)
    {
        string table = entry.Metadata.GetTableName() ?? "";
        return table.StartsWith("AspNet", StringComparison.OrdinalIgnoreCase) ||
            table.Equals("nguoi_dung", StringComparison.OrdinalIgnoreCase);
    }

    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData, InterceptionResult<int> result)
    {
        BeforeSave(eventData.Context);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        BeforeSave(eventData.Context);
        return new ValueTask<InterceptionResult<int>>(result);
    }
}
