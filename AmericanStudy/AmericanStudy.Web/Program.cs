
using AmericanStudy.Web.Data;
using AmericanStudy.Web.Models.Entities;
using AmericanStudy.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// 1. Cau hinh MVC
builder.Services.AddControllersWithViews();

// 2. Chuoi ket noi SQL Server
var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Chua cau hinh DefaultConnection trong appsettings.json.");

// v1 UC4/UC2/UC5; v2 one clock for all business services (Test only).
var trainingTestClock = TrainingTestClock.Create(builder.Environment, connectionString);
builder.Services.AddSingleton(trainingTestClock);

// 3. Entity Framework Core
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<TimeTestAuditInterceptor>();
builder.Services.AddDbContext<AmericanStudyDbContext>((sp, options) =>
    options.UseSqlServer(connectionString)
        .AddInterceptors(sp.GetRequiredService<TimeTestAuditInterceptor>()));

// 4. ASP.NET Core Identity
builder.Services
    .AddIdentity<NguoiDung, IdentityRole<long>>(options =>
    {
        options.Stores.MaxLengthForKeys = 128;
        options.User.RequireUniqueEmail = false;

        // Chinh sach mat khau
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = true;
        options.Password.RequiredLength = 8;

        // Khoa tam thoi sau 5 lan sai
        options.Lockout.DefaultLockoutTimeSpan =
            TimeSpan.FromMinutes(15);

        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.AllowedForNewUsers = true;
    })
    .AddSignInManager<AppSignInManager>()
    .AddEntityFrameworkStores<AmericanStudyDbContext>()
    .AddDefaultTokenProviders();

// 5. Kiem tra Security Stamp moi phut
builder.Services.Configure<SecurityStampValidatorOptions>(
    options =>
    {
        options.ValidationInterval =
            TimeSpan.FromMinutes(1);
    });

// 6. Cookie Authentication
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/TaiKhoan/DangNhap";
    options.AccessDeniedPath = "/TaiKhoan/KhongCoQuyen";

    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy =
        CookieSecurePolicy.SameAsRequest;

    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
});
builder.Services.AddScoped<AmericanStudy.Web.Services.ChuyenTrangThaiHocVienService>();
// P6: validate new class dates using the business clock (real or Test v2).
builder.Services.AddScoped<P6ThoiGianLichService>();
// UC9 room inventory, daily assignment and FR60 conversion (no schema changes).
builder.Services.AddScoped<Uc9PhongHocService>();
// UC6 only reads from existing UC2/P4/UC5/UC4 services; never saves report data.
builder.Services.AddScoped<Uc2SoBuoiService>();
builder.Services.AddScoped<P4TienDoHocVienService>();
// UC6 reuses UC5 services with the same business clock as the existing UC5 controllers.
// Never replace the global TimeProvider.System used by Identity/cookies/CSRF.
builder.Services.AddScoped<Uc5CanhBaoService>(sp =>
    new Uc5CanhBaoService(
        sp.GetRequiredService<AmericanStudyDbContext>(),
        sp.GetRequiredService<TrainingTestClock>().BusinessProvider));
builder.Services.AddScoped<Uc5DanhGiaService>(sp =>
    new Uc5DanhGiaService(
        sp.GetRequiredService<AmericanStudyDbContext>(),
        sp.GetRequiredService<TrainingTestClock>().BusinessProvider,
        sp.GetRequiredService<ILogger<Uc5DanhGiaService>>()));
builder.Services.AddScoped<Uc6BaoCaoService>();
// TimeProvider in generic DI stays real for Identity, cookies and UC7.
// Business services explicitly use TrainingTestClock.BusinessProvider in v2.
builder.Services.AddSingleton<TimeProvider>(TimeProvider.System);
// UC4 receives legacy v1/frozen provider; v2 other business services choose BusinessProvider explicitly.
builder.Services.AddScoped<Uc4BuoiHocService>(sp =>
    new Uc4BuoiHocService(
        sp.GetRequiredService<AmericanStudyDbContext>(),
        sp.GetRequiredService<TrainingTestClock>()));
// G2 FR53: read-only weekly teaching timetable; UC4 remains authority for roles.
builder.Services.AddScoped<G2LichDayService>();
var app = builder.Build();

if (trainingTestClock.IsEnabled)
{
    app.Logger.LogWarning(
        "TIME TEST ONLY: DB=AmericanStudy_KyNang_Test; FAKE VN={Time}; " +
        "Business scope={Scope}; Identity/cookie always use real time.",
        trainingTestClock.VietnamTimeLabel, trainingTestClock.Mode);
}

// 7. Xu ly loi
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// 8. Middleware

app.UseHttpsRedirection();

// Phuc vu file CSS, JS, hinh anh tu wwwroot
app.UseStaticFiles();

app.UseRouting();

// Bao ve lop thu nghiem: khi bat clock gia, chi nhan truy cap tu loopback.
// Du Kestrel bi bind nham 0.0.0.0, request ngoai may van bi tu choi.
if (trainingTestClock.IsEnabled)
{
    app.Use(async (context, next) =>
    {
        var remote = context.Connection.RemoteIpAddress;
        if (remote == null || !System.Net.IPAddress.IsLoopback(remote))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsync("Time-test mode: localhost only.");
            return;
        }
        await next();
    });
}

app.UseAuthentication();
app.UseAuthorization();
app.MapStaticAssets();

// 9. Dinh tuyen MVC
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
