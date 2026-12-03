using System;
using System.Globalization;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Hosting;

namespace AmericanStudy.Web.Services;

// v1 = UC4/UC2 So Buoi/UC5 only; v2 = shared BUSINESS clock.
// Identity, cookies, authentication and anti-CSRF always retain real time.
public sealed class TrainingTestClock
{
    public const string UtcEnvironmentVariable = "AS_TRAINING_TEST_UTC";
    public const string ConfirmEnvironmentVariable = "AS_TRAINING_TEST_CONFIRM";
    public const string ScopeEnvironmentVariable = "AS_TRAINING_TEST_SCOPE";
    private const string ExpectedDatabase = "AmericanStudy_KyNang_Test";
    private const string ExpectedServer = "MSI";
    private const string V2Scope = "ALL_BUSINESS";

    private TrainingTestClock(TimeProvider provider, DateTimeOffset? fixedUtc, bool unified)
    {
        Provider = provider;
        FixedUtc = fixedUtc;
        IsUnified = unified;
    }

    // v1 and v2 both use frozen clock in UC4/UC2-SoBuoi/UC5-CanhBao.
    public TimeProvider Provider { get; }
    // All other services use fake time ONLY in v2; v1 stays real.
    public TimeProvider BusinessProvider => IsUnified ? Provider : TimeProvider.System;
    public DateTimeOffset? FixedUtc { get; }
    public bool IsEnabled => FixedUtc.HasValue;
    public bool IsUnified { get; }
    public bool IsLegacyTestMode => IsEnabled && !IsUnified;
    public string Mode => IsUnified ? "v2" : IsEnabled ? "v1" : "off";
    public DateTime BusinessNowUtc => BusinessProvider.GetUtcNow().UtcDateTime;
    public DateTime BusinessNowVn => BusinessProvider.GetUtcNow()
        .ToOffset(TimeSpan.FromHours(7)).DateTime;
    public DateOnly BusinessTodayVn => DateOnly.FromDateTime(BusinessNowVn);

    public string VietnamTimeLabel => FixedUtc.HasValue
        ? FixedUtc.Value.ToOffset(TimeSpan.FromHours(7))
            .ToString("dd/MM/yyyy HH:mm:ss", CultureInfo.InvariantCulture)
        : "Thoi gian thuc";

    public static TrainingTestClock Create(IHostEnvironment environment, string connectionString)
    {
        var configuredUtc = Environment.GetEnvironmentVariable(UtcEnvironmentVariable);
        var confirmation = Environment.GetEnvironmentVariable(ConfirmEnvironmentVariable);
        var scope = Environment.GetEnvironmentVariable(ScopeEnvironmentVariable);
        bool unified = string.Equals(scope, V2Scope, StringComparison.Ordinal);
        if (!string.IsNullOrWhiteSpace(scope) && !unified)
            throw new InvalidOperationException("Time Test: AS_TRAINING_TEST_SCOPE phai la ALL_BUSINESS hoac bo bien nay.");
        if (string.IsNullOrWhiteSpace(configuredUtc))
        {
            if (!string.IsNullOrWhiteSpace(confirmation) || !string.IsNullOrWhiteSpace(scope))
                throw new InvalidOperationException("Time Test: cau hinh do dang. Goi bo ca UTC, CONFIRM, SCOPE de tat.");
            return new TrainingTestClock(TimeProvider.System, null, false);
        }
        if (!environment.IsDevelopment())
            throw new InvalidOperationException("Time Test TU CHOI: chi moi truong Development.");
        if (!string.Equals(confirmation, ExpectedDatabase, StringComparison.Ordinal))
            throw new InvalidOperationException("Time Test TU CHOI: AS_TRAINING_TEST_CONFIRM phai la AmericanStudy_KyNang_Test.");

        SqlConnectionStringBuilder cs;
        try { cs = new SqlConnectionStringBuilder(connectionString); }
        catch (ArgumentException ex) { throw new InvalidOperationException("Time Test: connection string khong hop le.", ex); }
        if (!string.Equals(cs.InitialCatalog, ExpectedDatabase, StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(cs.DataSource, ExpectedServer, StringComparison.OrdinalIgnoreCase) ||
            !cs.IntegratedSecurity || !string.IsNullOrWhiteSpace(cs.AttachDBFilename))
            throw new InvalidOperationException("Time Test TU CHOI: phai dung Server=MSI;Database=AmericanStudy_KyNang_Test;Integrated Security=True.");

        if (!DateTime.TryParseExact(configuredUtc,
            "yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
            out var parsedUtc) || parsedUtc.Year < 2026 || parsedUtc.Year > 2030)
            throw new InvalidOperationException("Time Test: UTC phai theo yyyy-MM-ddTHH:mm:ssZ, nam 2026-2030.");

        // Fail closed if physical SQL connection points to the wrong DB.
        using (var db = new SqlConnection(connectionString))
        {
            db.Open();
            using (var cmd = db.CreateCommand())
            {
                cmd.CommandText = "SELECT DB_NAME();";
                cmd.CommandTimeout = 10;
                var actual = cmd.ExecuteScalar() as string;
                if (!string.Equals(actual, ExpectedDatabase, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Time Test TU CHOI: SELECT DB_NAME() khong phai Test.");
            }
            if (unified)
                ValidateMonotonicStart(db, parsedUtc.AddHours(7));
        }
        var frozen = new DateTimeOffset(DateTime.SpecifyKind(parsedUtc, DateTimeKind.Utc));
        return new TrainingTestClock(new FrozenUtcTimeProvider(frozen), frozen, unified);
    }

    // All stored DATETIME2 timestamps are compared as Vietnam wall-clock values.
    // NEVER use pending (future scheduled) sessions as history lower bound.
    private static void ValidateMonotonicStart(SqlConnection db, DateTime newVn)
    {
        using var cmd = db.CreateCommand();
        cmd.CommandTimeout = 15;
        cmd.CommandText = @"
SELECT
    (SELECT MAX(thoi_diem) FROM dbo.nhat_ky_thao_tac) AS audit_max,
    (SELECT MAX(thoi_diem_chot) FROM dbo.buoi_hoc
      WHERE trang_thai = 'locked') AS locked_time_max,
    (SELECT MAX(DATEADD(SECOND, DATEDIFF(SECOND, CONVERT(time(0), '00:00:00'), gio_ket_thuc),
                 CONVERT(datetime2(0), ngay)))
      FROM dbo.buoi_hoc WHERE trang_thai = 'locked') AS locked_end_max;";
        using var reader = cmd.ExecuteReader();
        if (!reader.Read()) throw new InvalidOperationException("Time Test v2: khong doc duoc moc database.");
        DateTime? bound = null;
        string? source = null;
        string[] labels = { "nhat_ky_thao_tac.thoi_diem", "buoi_hoc.thoi_diem_chot",
            "buoi_hoc.ngay+gio_ket_thuc (locked)" };
        for (int i = 0; i < 3; i++)
        {
            if (reader.IsDBNull(i)) continue;
            var stamp = reader.GetDateTime(i);
            if (!bound.HasValue || stamp > bound.Value) { bound = stamp; source = labels[i]; }
        }
        if (bound.HasValue && newVn < bound.Value)
            throw new InvalidOperationException(
                $"Time Test v2 TU CHOI LUI GIO: gio VN moi {newVn:dd/MM/yyyy HH:mm:ss} < " +
                $"moc DB {bound.Value:dd/MM/yyyy HH:mm:ss} (nguon {source}). " +
                "Dat AS_TRAINING_TEST_UTC >= moc, hoac restore DB Test da backup.");
    }

    private sealed class FrozenUtcTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _utc;
        public FrozenUtcTimeProvider(DateTimeOffset utc) => _utc = utc;
        public override DateTimeOffset GetUtcNow() => _utc;
        public override TimeZoneInfo LocalTimeZone =>
            TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");
    }
}
