using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace AmericanStudy.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class KhoiTao_CSDL : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "dbo");

            migrationBuilder.CreateTable(
                name: "AspNetRoles",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "hinh_thuc_loai_lop",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    hinh_thuc = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    loai_lop = table.Column<string>(type: "varchar(12)", unicode: false, maxLength: 12, nullable: false),
                    suc_chua = table.Column<byte>(type: "tinyint", nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    updated_at = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_hinh_thuc_loai_lop", x => x.id);
                    table.CheckConstraint("ck_hinh_thuc_loai_lop_hinh_thuc", "hinh_thuc IN ('online', 'offline')");
                    table.CheckConstraint("ck_hinh_thuc_loai_lop_loai_lop", "loai_lop IN ('group', 'one_on_one')");
                    table.CheckConstraint("ck_hinh_thuc_loai_lop_suc_chua", "suc_chua > 0");
                });

            migrationBuilder.CreateTable(
                name: "nguoi_dung",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    trang_thai = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false, defaultValue: "active"),
                    created_at = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    updated_at = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    ten_dang_nhap = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    normalized_user_name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    normalized_email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    email_confirmed = table.Column<bool>(type: "bit", nullable: false),
                    mat_khau = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    security_stamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    concurrency_stamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    phone_number = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: true),
                    phone_number_confirmed = table.Column<bool>(type: "bit", nullable: false),
                    two_factor_enabled = table.Column<bool>(type: "bit", nullable: false),
                    lockout_end = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", nullable: true),
                    lockout_enabled = table.Column<bool>(type: "bit", nullable: false),
                    access_failed_count = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_nguoi_dung", x => x.id);
                    table.CheckConstraint("ck_nguoi_dung_trang_thai", "trang_thai IN ('active', 'locked')");
                });

            migrationBuilder.CreateTable(
                name: "phong_hoc",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ma_phong = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ten_phong = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    suc_chua = table.Column<short>(type: "smallint", nullable: false),
                    trang_thai = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false, defaultValue: "active"),
                    deleted_at = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    created_at = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    updated_at = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_phong_hoc", x => x.id);
                    table.CheckConstraint("ck_phong_hoc_suc_chua", "suc_chua > 0");
                    table.CheckConstraint("ck_phong_hoc_trang_thai", "trang_thai IN ('active', 'inactive')");
                });

            migrationBuilder.CreateTable(
                name: "tham_so",
                schema: "dbo",
                columns: table => new
                {
                    khoa = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: false),
                    gia_tri = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_tham_so", x => x.khoa);
                });

            migrationBuilder.CreateTable(
                name: "trinh_do",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ten_trinh_do = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    thu_tu = table.Column<byte>(type: "tinyint", nullable: false),
                    so_buoi_chuan = table.Column<byte>(type: "tinyint", nullable: false),
                    la_trinh_do_cuoi = table.Column<bool>(type: "bit", nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    updated_at = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_trinh_do", x => x.id);
                    table.CheckConstraint("ck_trinh_do_so_buoi_chuan", "so_buoi_chuan > 0");
                    table.CheckConstraint("ck_trinh_do_thu_tu", "thu_tu > 0");
                });

            migrationBuilder.CreateTable(
                name: "AspNetRoleClaims",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RoleId = table.Column<long>(type: "bigint", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoleClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetRoleClaims_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalSchema: "dbo",
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserClaims",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<long>(type: "bigint", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetUserClaims_nguoi_dung_UserId",
                        column: x => x.UserId,
                        principalSchema: "dbo",
                        principalTable: "nguoi_dung",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserLogins",
                schema: "dbo",
                columns: table => new
                {
                    LoginProvider = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    ProviderKey = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    ProviderDisplayName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UserId = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserLogins", x => new { x.LoginProvider, x.ProviderKey });
                    table.ForeignKey(
                        name: "FK_AspNetUserLogins_nguoi_dung_UserId",
                        column: x => x.UserId,
                        principalSchema: "dbo",
                        principalTable: "nguoi_dung",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserRoles",
                schema: "dbo",
                columns: table => new
                {
                    UserId = table.Column<long>(type: "bigint", nullable: false),
                    RoleId = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserRoles", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalSchema: "dbo",
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_nguoi_dung_UserId",
                        column: x => x.UserId,
                        principalSchema: "dbo",
                        principalTable: "nguoi_dung",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserTokens",
                schema: "dbo",
                columns: table => new
                {
                    UserId = table.Column<long>(type: "bigint", nullable: false),
                    LoginProvider = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Value = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserTokens", x => new { x.UserId, x.LoginProvider, x.Name });
                    table.ForeignKey(
                        name: "FK_AspNetUserTokens_nguoi_dung_UserId",
                        column: x => x.UserId,
                        principalSchema: "dbo",
                        principalTable: "nguoi_dung",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "giang_vien",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ho_ten = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    so_dien_thoai = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    email = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    loai = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    link_online = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    ngay_ngung_day = table.Column<DateOnly>(type: "date", nullable: true),
                    tai_khoan_id = table.Column<long>(type: "bigint", nullable: true),
                    deleted_at = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    created_at = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    updated_at = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_giang_vien", x => x.id);
                    table.CheckConstraint("ck_giang_vien_loai", "loai IN ('teacher', 'assistant')");
                    table.ForeignKey(
                        name: "fk_giang_vien_tai_khoan_id",
                        column: x => x.tai_khoan_id,
                        principalSchema: "dbo",
                        principalTable: "nguoi_dung",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "nhat_ky_thao_tac",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    nguoi_thuc_hien_id = table.Column<long>(type: "bigint", nullable: false),
                    hanh_dong = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    doi_tuong = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: false),
                    ma_doi_tuong = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    thoi_diem = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSDATETIME()"),
                    chi_tiet = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_nhat_ky_thao_tac", x => x.id);
                    table.CheckConstraint("ck_nhat_ky_thao_tac_chi_tiet", "chi_tiet IS NULL OR ISJSON(chi_tiet) = 1");
                    table.ForeignKey(
                        name: "fk_nhat_ky_thao_tac_nguoi_thuc_hien_id",
                        column: x => x.nguoi_thuc_hien_id,
                        principalSchema: "dbo",
                        principalTable: "nguoi_dung",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "bai_hoc",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    trinh_do_id = table.Column<long>(type: "bigint", nullable: false),
                    so_thu_tu = table.Column<byte>(type: "tinyint", nullable: false),
                    ten_bai = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    noi_dung_chuan = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    deleted_at = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    created_at = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    updated_at = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bai_hoc", x => x.id);
                    table.CheckConstraint("ck_bai_hoc_so_thu_tu", "so_thu_tu > 0");
                    table.ForeignKey(
                        name: "fk_bai_hoc_trinh_do_id",
                        column: x => x.trinh_do_id,
                        principalSchema: "dbo",
                        principalTable: "trinh_do",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "hoc_vien",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ma_hoc_vien = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ho_ten = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ngay_sinh = table.Column<DateOnly>(type: "date", nullable: true),
                    gioi_tinh = table.Column<string>(type: "varchar(6)", unicode: false, maxLength: 6, nullable: true),
                    so_dien_thoai = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    email = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ho_ten_phu_huynh = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    sdt_phu_huynh = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: true),
                    trang_thai = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false, defaultValue: "studying"),
                    ngay_nghi_han = table.Column<DateOnly>(type: "date", nullable: true),
                    nguoi_phu_trach_id = table.Column<long>(type: "bigint", nullable: false),
                    tai_khoan_id = table.Column<long>(type: "bigint", nullable: true),
                    trinh_do_id = table.Column<long>(type: "bigint", nullable: true),
                    deleted_at = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    created_at = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    updated_at = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_hoc_vien", x => x.id);
                    table.CheckConstraint("ck_hoc_vien_gioi_tinh", "gioi_tinh IN ('male', 'female')");
                    table.CheckConstraint("ck_hoc_vien_nghi_han", "trang_thai <> 'quit' OR ngay_nghi_han IS NOT NULL");
                    table.CheckConstraint("ck_hoc_vien_trang_thai", "trang_thai IN ('studying', 'paused', 'quit')");
                    table.ForeignKey(
                        name: "fk_hoc_vien_nguoi_phu_trach_id",
                        column: x => x.nguoi_phu_trach_id,
                        principalSchema: "dbo",
                        principalTable: "nguoi_dung",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_hoc_vien_tai_khoan_id",
                        column: x => x.tai_khoan_id,
                        principalSchema: "dbo",
                        principalTable: "nguoi_dung",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_hoc_vien_trinh_do_id",
                        column: x => x.trinh_do_id,
                        principalSchema: "dbo",
                        principalTable: "trinh_do",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "lop_hoc",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ma_lop = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    trinh_do_id = table.Column<long>(type: "bigint", nullable: false),
                    hinh_thuc_loai_lop_id = table.Column<long>(type: "bigint", nullable: false),
                    ngay_bat_dau = table.Column<DateOnly>(type: "date", nullable: false),
                    trang_thai = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false, defaultValue: "active"),
                    ngay_xac_nhan_len_trinh_do = table.Column<DateOnly>(type: "date", nullable: true),
                    deleted_at = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    created_at = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    updated_at = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_lop_hoc", x => x.id);
                    table.CheckConstraint("ck_lop_hoc_trang_thai", "trang_thai IN ('active', 'closed')");
                    table.ForeignKey(
                        name: "fk_lop_hoc_hinh_thuc_loai_lop_id",
                        column: x => x.hinh_thuc_loai_lop_id,
                        principalSchema: "dbo",
                        principalTable: "hinh_thuc_loai_lop",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_lop_hoc_trinh_do_id",
                        column: x => x.trinh_do_id,
                        principalSchema: "dbo",
                        principalTable: "trinh_do",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "lich_ranh_giang_vien",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    giang_vien_id = table.Column<long>(type: "bigint", nullable: false),
                    thu = table.Column<byte>(type: "tinyint", nullable: false),
                    gio_bat_dau = table.Column<TimeOnly>(type: "time(0)", nullable: false),
                    gio_ket_thuc = table.Column<TimeOnly>(type: "time(0)", nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    updated_at = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_lich_ranh_giang_vien", x => x.id);
                    table.CheckConstraint("ck_lich_ranh_giang_vien_gio", "gio_ket_thuc > gio_bat_dau");
                    table.CheckConstraint("ck_lich_ranh_giang_vien_thu", "thu BETWEEN 2 AND 8");
                    table.ForeignKey(
                        name: "fk_lich_ranh_giang_vien_giang_vien_id",
                        column: x => x.giang_vien_id,
                        principalSchema: "dbo",
                        principalTable: "giang_vien",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "hop_dong",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ma_hop_dong = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    hoc_vien_id = table.Column<long>(type: "bigint", nullable: false),
                    hinh_thuc_loai_lop_id = table.Column<long>(type: "bigint", nullable: false),
                    ngay_bat_dau = table.Column<DateOnly>(type: "date", nullable: false),
                    ngay_ket_thuc = table.Column<DateOnly>(type: "date", nullable: true),
                    deleted_at = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    created_at = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    updated_at = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_hop_dong", x => x.id);
                    table.CheckConstraint("ck_hop_dong_ngay", "ngay_ket_thuc IS NULL OR ngay_ket_thuc >= DATEADD(DAY, -1, ngay_bat_dau)");
                    table.ForeignKey(
                        name: "fk_hop_dong_hinh_thuc_loai_lop_id",
                        column: x => x.hinh_thuc_loai_lop_id,
                        principalSchema: "dbo",
                        principalTable: "hinh_thuc_loai_lop",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_hop_dong_hoc_vien_id",
                        column: x => x.hoc_vien_id,
                        principalSchema: "dbo",
                        principalTable: "hoc_vien",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "ket_qua_danh_gia",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    hoc_vien_id = table.Column<long>(type: "bigint", nullable: false),
                    trinh_do_id = table.Column<long>(type: "bigint", nullable: false),
                    nguoi_ghi_id = table.Column<long>(type: "bigint", nullable: false),
                    loai = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    ngay_danh_gia = table.Column<DateOnly>(type: "date", nullable: false),
                    diem = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    diem_toi_da = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    nhan_xet = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    created_at = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    updated_at = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_ket_qua_danh_gia", x => x.id);
                    table.CheckConstraint("ck_ket_qua_danh_gia_diem", "diem_toi_da > 0 AND diem >= 0 AND diem <= diem_toi_da");
                    table.CheckConstraint("ck_ket_qua_danh_gia_loai", "loai IN ('entry', 'final')");
                    table.ForeignKey(
                        name: "fk_ket_qua_danh_gia_hoc_vien_id",
                        column: x => x.hoc_vien_id,
                        principalSchema: "dbo",
                        principalTable: "hoc_vien",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_ket_qua_danh_gia_nguoi_ghi_id",
                        column: x => x.nguoi_ghi_id,
                        principalSchema: "dbo",
                        principalTable: "nguoi_dung",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_ket_qua_danh_gia_trinh_do_id",
                        column: x => x.trinh_do_id,
                        principalSchema: "dbo",
                        principalTable: "trinh_do",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "lich_ranh_hoc_vien",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    hoc_vien_id = table.Column<long>(type: "bigint", nullable: false),
                    thu = table.Column<byte>(type: "tinyint", nullable: false),
                    gio_bat_dau = table.Column<TimeOnly>(type: "time(0)", nullable: false),
                    gio_ket_thuc = table.Column<TimeOnly>(type: "time(0)", nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    updated_at = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_lich_ranh_hoc_vien", x => x.id);
                    table.CheckConstraint("ck_lich_ranh_hoc_vien_gio", "gio_ket_thuc > gio_bat_dau");
                    table.CheckConstraint("ck_lich_ranh_hoc_vien_thu", "thu BETWEEN 2 AND 8");
                    table.ForeignKey(
                        name: "fk_lich_ranh_hoc_vien_hoc_vien_id",
                        column: x => x.hoc_vien_id,
                        principalSchema: "dbo",
                        principalTable: "hoc_vien",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "buoi_hoc",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    lop_hoc_id = table.Column<long>(type: "bigint", nullable: false),
                    bai_hoc_id = table.Column<long>(type: "bigint", nullable: true),
                    phong_hoc_id = table.Column<long>(type: "bigint", nullable: true),
                    gv_day_thay_id = table.Column<long>(type: "bigint", nullable: true),
                    ta_day_thay_id = table.Column<long>(type: "bigint", nullable: true),
                    nguoi_chot_id = table.Column<long>(type: "bigint", nullable: true),
                    ngay = table.Column<DateOnly>(type: "date", nullable: false),
                    gio_bat_dau = table.Column<TimeOnly>(type: "time(0)", nullable: false),
                    gio_ket_thuc = table.Column<TimeOnly>(type: "time(0)", nullable: false),
                    loai_buoi = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    trang_thai = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false, defaultValue: "pending"),
                    ly_do_huy = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    hoc_online_thay = table.Column<bool>(type: "bit", nullable: false),
                    ghi_chu = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    thoi_diem_chot = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    created_at = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    updated_at = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_buoi_hoc", x => x.id);
                    table.CheckConstraint("ck_buoi_hoc_chot", "((trang_thai = 'locked' AND thoi_diem_chot IS NOT NULL AND nguoi_chot_id IS NOT NULL) OR (trang_thai <> 'locked' AND thoi_diem_chot IS NULL AND nguoi_chot_id IS NULL))");
                    table.CheckConstraint("ck_buoi_hoc_day_thay", "gv_day_thay_id IS NULL OR ta_day_thay_id IS NULL OR gv_day_thay_id <> ta_day_thay_id");
                    table.CheckConstraint("ck_buoi_hoc_gio", "gio_ket_thuc > gio_bat_dau");
                    table.CheckConstraint("ck_buoi_hoc_huy", "((trang_thai = 'cancelled' AND ly_do_huy IS NOT NULL AND LEN(LTRIM(RTRIM(ly_do_huy))) > 0) OR (trang_thai <> 'cancelled' AND ly_do_huy IS NULL))");
                    table.CheckConstraint("ck_buoi_hoc_loai_buoi", "loai_buoi IN ('regular', 'extra')");
                    table.CheckConstraint("ck_buoi_hoc_online_thay", "hoc_online_thay = 0 OR phong_hoc_id IS NULL");
                    table.CheckConstraint("ck_buoi_hoc_trang_thai", "trang_thai IN ('pending', 'locked', 'cancelled')");
                    table.ForeignKey(
                        name: "fk_buoi_hoc_bai_hoc_id",
                        column: x => x.bai_hoc_id,
                        principalSchema: "dbo",
                        principalTable: "bai_hoc",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_buoi_hoc_gv_day_thay_id",
                        column: x => x.gv_day_thay_id,
                        principalSchema: "dbo",
                        principalTable: "giang_vien",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_buoi_hoc_lop_hoc_id",
                        column: x => x.lop_hoc_id,
                        principalSchema: "dbo",
                        principalTable: "lop_hoc",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_buoi_hoc_nguoi_chot_id",
                        column: x => x.nguoi_chot_id,
                        principalSchema: "dbo",
                        principalTable: "nguoi_dung",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_buoi_hoc_phong_hoc_id",
                        column: x => x.phong_hoc_id,
                        principalSchema: "dbo",
                        principalTable: "phong_hoc",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_buoi_hoc_ta_day_thay_id",
                        column: x => x.ta_day_thay_id,
                        principalSchema: "dbo",
                        principalTable: "giang_vien",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "ca_hoc",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    lop_hoc_id = table.Column<long>(type: "bigint", nullable: false),
                    thu = table.Column<byte>(type: "tinyint", nullable: false),
                    gio_bat_dau = table.Column<TimeOnly>(type: "time(0)", nullable: false),
                    gio_ket_thuc = table.Column<TimeOnly>(type: "time(0)", nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    updated_at = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_ca_hoc", x => x.id);
                    table.CheckConstraint("ck_ca_hoc_gio", "gio_ket_thuc > gio_bat_dau");
                    table.CheckConstraint("ck_ca_hoc_thu", "thu BETWEEN 2 AND 8");
                    table.ForeignKey(
                        name: "fk_ca_hoc_lop_hoc_id",
                        column: x => x.lop_hoc_id,
                        principalSchema: "dbo",
                        principalTable: "lop_hoc",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "phan_cong_giang_day",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    lop_hoc_id = table.Column<long>(type: "bigint", nullable: false),
                    giang_vien_id = table.Column<long>(type: "bigint", nullable: false),
                    vai_tro = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    ngay_bat_dau = table.Column<DateOnly>(type: "date", nullable: false),
                    ngay_ket_thuc = table.Column<DateOnly>(type: "date", nullable: true),
                    created_at = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    updated_at = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_phan_cong_giang_day", x => x.id);
                    table.CheckConstraint("ck_phan_cong_giang_day_ngay", "ngay_ket_thuc IS NULL OR ngay_ket_thuc >= DATEADD(DAY, -1, ngay_bat_dau)");
                    table.CheckConstraint("ck_phan_cong_giang_day_vai_tro", "vai_tro IN ('teacher', 'assistant')");
                    table.ForeignKey(
                        name: "fk_phan_cong_giang_day_giang_vien_id",
                        column: x => x.giang_vien_id,
                        principalSchema: "dbo",
                        principalTable: "giang_vien",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_phan_cong_giang_day_lop_hoc_id",
                        column: x => x.lop_hoc_id,
                        principalSchema: "dbo",
                        principalTable: "lop_hoc",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "thanh_vien_lop",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    hoc_vien_id = table.Column<long>(type: "bigint", nullable: false),
                    lop_hoc_id = table.Column<long>(type: "bigint", nullable: false),
                    ngay_vao = table.Column<DateOnly>(type: "date", nullable: false),
                    ngay_ra = table.Column<DateOnly>(type: "date", nullable: true),
                    created_at = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    updated_at = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_thanh_vien_lop", x => x.id);
                    table.CheckConstraint("ck_thanh_vien_lop_ngay", "ngay_ra IS NULL OR ngay_ra > ngay_vao");
                    table.ForeignKey(
                        name: "fk_thanh_vien_lop_hoc_vien_id",
                        column: x => x.hoc_vien_id,
                        principalSchema: "dbo",
                        principalTable: "hoc_vien",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_thanh_vien_lop_lop_hoc_id",
                        column: x => x.lop_hoc_id,
                        principalSchema: "dbo",
                        principalTable: "lop_hoc",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "so_cai_so_buoi",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    hop_dong_id = table.Column<long>(type: "bigint", nullable: false),
                    nguoi_ghi_id = table.Column<long>(type: "bigint", nullable: false),
                    loai_dong = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    so_buoi = table.Column<short>(type: "smallint", nullable: false),
                    ngay_ghi = table.Column<DateOnly>(type: "date", nullable: false),
                    ghi_chu = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    created_at = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    updated_at = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_so_cai_so_buoi", x => x.id);
                    table.CheckConstraint("ck_so_cai_so_buoi_loai_dong", "loai_dong IN ('register', 'extend', 'adjust')");
                    table.CheckConstraint("ck_so_cai_so_buoi_ly_do", "loai_dong <> 'adjust' OR (ghi_chu IS NOT NULL AND LEN(LTRIM(RTRIM(ghi_chu))) > 0)");
                    table.CheckConstraint("ck_so_cai_so_buoi_so_buoi", "((loai_dong IN ('register', 'extend') AND so_buoi > 0) OR (loai_dong = 'adjust' AND so_buoi <> 0))");
                    table.ForeignKey(
                        name: "fk_so_cai_so_buoi_hop_dong_id",
                        column: x => x.hop_dong_id,
                        principalSchema: "dbo",
                        principalTable: "hop_dong",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_so_cai_so_buoi_nguoi_ghi_id",
                        column: x => x.nguoi_ghi_id,
                        principalSchema: "dbo",
                        principalTable: "nguoi_dung",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "canh_bao",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    hoc_vien_id = table.Column<long>(type: "bigint", nullable: false),
                    buoi_hoc_id = table.Column<long>(type: "bigint", nullable: false),
                    nguoi_xu_ly_id = table.Column<long>(type: "bigint", nullable: true),
                    loai = table.Column<string>(type: "varchar(12)", unicode: false, maxLength: 12, nullable: false),
                    trang_thai = table.Column<string>(type: "varchar(12)", unicode: false, maxLength: 12, nullable: false, defaultValue: "open"),
                    thoi_diem_tao = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSDATETIME()"),
                    thoi_diem_xu_ly = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    created_at = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    updated_at = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_canh_bao", x => x.id);
                    table.CheckConstraint("ck_canh_bao_loai", "loai IN ('absence', 'low_balance')");
                    table.CheckConstraint("ck_canh_bao_thoi_diem", "(((trang_thai = 'open') AND (thoi_diem_xu_ly IS NULL)) OR (NOT (trang_thai = 'open') AND NOT (thoi_diem_xu_ly IS NULL)))");
                    table.CheckConstraint("ck_canh_bao_trang_thai", "trang_thai IN ('open', 'handled', 'auto_closed')");
                    table.CheckConstraint("ck_canh_bao_xu_ly", "(((trang_thai = 'handled') AND (nguoi_xu_ly_id IS NOT NULL)) OR (NOT (trang_thai = 'handled') AND NOT (nguoi_xu_ly_id IS NOT NULL)))");
                    table.ForeignKey(
                        name: "fk_canh_bao_buoi_hoc_id",
                        column: x => x.buoi_hoc_id,
                        principalSchema: "dbo",
                        principalTable: "buoi_hoc",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_canh_bao_hoc_vien_id",
                        column: x => x.hoc_vien_id,
                        principalSchema: "dbo",
                        principalTable: "hoc_vien",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_canh_bao_nguoi_xu_ly_id",
                        column: x => x.nguoi_xu_ly_id,
                        principalSchema: "dbo",
                        principalTable: "nguoi_dung",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "luot_tham_du",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    hoc_vien_id = table.Column<long>(type: "bigint", nullable: false),
                    buoi_hoc_id = table.Column<long>(type: "bigint", nullable: false),
                    bai_hoc_muc_tieu_id = table.Column<long>(type: "bigint", nullable: true),
                    loai = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    co_mat = table.Column<bool>(type: "bit", nullable: true),
                    nhan_xet = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    diem_lam_bai = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    deleted_at = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    created_at = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    updated_at = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_luot_tham_du", x => x.id);
                    table.CheckConstraint("ck_luot_tham_du_bai_muc_tieu", "loai = 'makeup' OR bai_hoc_muc_tieu_id IS NULL");
                    table.CheckConstraint("ck_luot_tham_du_diem", "diem_lam_bai IS NULL OR diem_lam_bai >= 0");
                    table.CheckConstraint("ck_luot_tham_du_huy", "deleted_at IS NULL OR (loai = 'makeup' AND co_mat IS NULL)");
                    table.CheckConstraint("ck_luot_tham_du_loai", "loai IN ('main', 'makeup')");
                    table.ForeignKey(
                        name: "fk_luot_tham_du_bai_hoc_muc_tieu_id",
                        column: x => x.bai_hoc_muc_tieu_id,
                        principalSchema: "dbo",
                        principalTable: "bai_hoc",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_luot_tham_du_buoi_hoc_id",
                        column: x => x.buoi_hoc_id,
                        principalSchema: "dbo",
                        principalTable: "buoi_hoc",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_luot_tham_du_hoc_vien_id",
                        column: x => x.hoc_vien_id,
                        principalSchema: "dbo",
                        principalTable: "hoc_vien",
                        principalColumn: "id");
                });

            migrationBuilder.InsertData(
                schema: "dbo",
                table: "AspNetRoles",
                columns: new[] { "Id", "ConcurrencyStamp", "Name", "NormalizedName" },
                values: new object[,]
                {
                    { 1L, "role-staff", "staff", "STAFF" },
                    { 2L, "role-teacher", "teacher", "TEACHER" },
                    { 3L, "role-receptionist", "receptionist", "RECEPTIONIST" },
                    { 4L, "role-student", "student", "STUDENT" },
                    { 5L, "role-head", "head", "HEAD" },
                    { 6L, "role-admin", "admin", "ADMIN" }
                });

            migrationBuilder.InsertData(
                schema: "dbo",
                table: "hinh_thuc_loai_lop",
                columns: new[] { "id", "created_at", "hinh_thuc", "loai_lop", "suc_chua", "updated_at" },
                values: new object[,]
                {
                    { 1L, null, "online", "group", (byte)15, null },
                    { 2L, null, "offline", "group", (byte)8, null },
                    { 3L, null, "online", "one_on_one", (byte)1, null },
                    { 4L, null, "offline", "one_on_one", (byte)1, null }
                });

            migrationBuilder.InsertData(
                schema: "dbo",
                table: "tham_so",
                columns: new[] { "khoa", "gia_tri" },
                values: new object[,]
                {
                    { "nguong_si_so_dong_lop", "3" },
                    { "nguong_so_du_canh_bao", "3" },
                    { "nguong_vang_lien_tiep", "3" }
                });

            migrationBuilder.InsertData(
                schema: "dbo",
                table: "trinh_do",
                columns: new[] { "id", "created_at", "la_trinh_do_cuoi", "so_buoi_chuan", "ten_trinh_do", "thu_tu", "updated_at" },
                values: new object[,]
                {
                    { 1L, null, false, (byte)15, "Beginner", (byte)1, null },
                    { 2L, null, false, (byte)15, "Intermediate", (byte)2, null },
                    { 3L, null, true, (byte)15, "Advanced", (byte)3, null }
                });

            migrationBuilder.CreateIndex(
                name: "IX_AspNetRoleClaims_RoleId",
                schema: "dbo",
                table: "AspNetRoleClaims",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                schema: "dbo",
                table: "AspNetRoles",
                column: "NormalizedName",
                unique: true,
                filter: "[NormalizedName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserClaims_UserId",
                schema: "dbo",
                table: "AspNetUserClaims",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserLogins_UserId",
                schema: "dbo",
                table: "AspNetUserLogins",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserRoles_RoleId",
                schema: "dbo",
                table: "AspNetUserRoles",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "uq_AspNetUserRoles_UserId",
                schema: "dbo",
                table: "AspNetUserRoles",
                column: "UserId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_bai_hoc_trinh_do_id",
                schema: "dbo",
                table: "bai_hoc",
                column: "trinh_do_id");

            migrationBuilder.CreateIndex(
                name: "uqf_bai_hoc_trinh_do_id_so_thu_tu",
                schema: "dbo",
                table: "bai_hoc",
                columns: new[] { "trinh_do_id", "so_thu_tu" },
                unique: true,
                filter: "[deleted_at] IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_buoi_hoc_bai_hoc_id",
                schema: "dbo",
                table: "buoi_hoc",
                column: "bai_hoc_id");

            migrationBuilder.CreateIndex(
                name: "ix_buoi_hoc_gv_day_thay_id",
                schema: "dbo",
                table: "buoi_hoc",
                column: "gv_day_thay_id");

            migrationBuilder.CreateIndex(
                name: "ix_buoi_hoc_lop_hoc_id",
                schema: "dbo",
                table: "buoi_hoc",
                column: "lop_hoc_id");

            migrationBuilder.CreateIndex(
                name: "ix_buoi_hoc_nguoi_chot_id",
                schema: "dbo",
                table: "buoi_hoc",
                column: "nguoi_chot_id");

            migrationBuilder.CreateIndex(
                name: "ix_buoi_hoc_phong_hoc_id",
                schema: "dbo",
                table: "buoi_hoc",
                column: "phong_hoc_id");

            migrationBuilder.CreateIndex(
                name: "ix_buoi_hoc_ta_day_thay_id",
                schema: "dbo",
                table: "buoi_hoc",
                column: "ta_day_thay_id");

            migrationBuilder.CreateIndex(
                name: "uq_ca_hoc_lop_hoc_id_thu_gio_bat_dau",
                schema: "dbo",
                table: "ca_hoc",
                columns: new[] { "lop_hoc_id", "thu", "gio_bat_dau" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_canh_bao_buoi_hoc_id",
                schema: "dbo",
                table: "canh_bao",
                column: "buoi_hoc_id");

            migrationBuilder.CreateIndex(
                name: "ix_canh_bao_hoc_vien_id",
                schema: "dbo",
                table: "canh_bao",
                column: "hoc_vien_id");

            migrationBuilder.CreateIndex(
                name: "ix_canh_bao_nguoi_xu_ly_id",
                schema: "dbo",
                table: "canh_bao",
                column: "nguoi_xu_ly_id");

            migrationBuilder.CreateIndex(
                name: "ix_giang_vien_tai_khoan_id",
                schema: "dbo",
                table: "giang_vien",
                column: "tai_khoan_id");

            migrationBuilder.CreateIndex(
                name: "uqf_giang_vien_tai_khoan_id",
                schema: "dbo",
                table: "giang_vien",
                column: "tai_khoan_id",
                unique: true,
                filter: "[tai_khoan_id] IS NOT NULL AND [deleted_at] IS NULL");

            migrationBuilder.CreateIndex(
                name: "uq_hinh_thuc_loai_lop_hinh_thuc_loai_lop",
                schema: "dbo",
                table: "hinh_thuc_loai_lop",
                columns: new[] { "hinh_thuc", "loai_lop" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_hoc_vien_nguoi_phu_trach_id",
                schema: "dbo",
                table: "hoc_vien",
                column: "nguoi_phu_trach_id");

            migrationBuilder.CreateIndex(
                name: "ix_hoc_vien_tai_khoan_id",
                schema: "dbo",
                table: "hoc_vien",
                column: "tai_khoan_id");

            migrationBuilder.CreateIndex(
                name: "ix_hoc_vien_trinh_do_id",
                schema: "dbo",
                table: "hoc_vien",
                column: "trinh_do_id");

            migrationBuilder.CreateIndex(
                name: "uq_hoc_vien_ma_hoc_vien",
                schema: "dbo",
                table: "hoc_vien",
                column: "ma_hoc_vien",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uqf_hoc_vien_tai_khoan_id",
                schema: "dbo",
                table: "hoc_vien",
                column: "tai_khoan_id",
                unique: true,
                filter: "[tai_khoan_id] IS NOT NULL AND [deleted_at] IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_hop_dong_hinh_thuc_loai_lop_id",
                schema: "dbo",
                table: "hop_dong",
                column: "hinh_thuc_loai_lop_id");

            migrationBuilder.CreateIndex(
                name: "ix_hop_dong_hoc_vien_id",
                schema: "dbo",
                table: "hop_dong",
                column: "hoc_vien_id");

            migrationBuilder.CreateIndex(
                name: "uq_hop_dong_ma_hop_dong",
                schema: "dbo",
                table: "hop_dong",
                column: "ma_hop_dong",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uqf_hop_dong_hoc_vien_id",
                schema: "dbo",
                table: "hop_dong",
                column: "hoc_vien_id",
                unique: true,
                filter: "[ngay_ket_thuc] IS NULL AND [deleted_at] IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_ket_qua_danh_gia_hoc_vien_id",
                schema: "dbo",
                table: "ket_qua_danh_gia",
                column: "hoc_vien_id");

            migrationBuilder.CreateIndex(
                name: "ix_ket_qua_danh_gia_nguoi_ghi_id",
                schema: "dbo",
                table: "ket_qua_danh_gia",
                column: "nguoi_ghi_id");

            migrationBuilder.CreateIndex(
                name: "ix_ket_qua_danh_gia_trinh_do_id",
                schema: "dbo",
                table: "ket_qua_danh_gia",
                column: "trinh_do_id");

            migrationBuilder.CreateIndex(
                name: "uq_lich_ranh_giang_vien_giang_vien_id_thu_gio_bat_dau",
                schema: "dbo",
                table: "lich_ranh_giang_vien",
                columns: new[] { "giang_vien_id", "thu", "gio_bat_dau" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uq_lich_ranh_hoc_vien_hoc_vien_id_thu_gio_bat_dau",
                schema: "dbo",
                table: "lich_ranh_hoc_vien",
                columns: new[] { "hoc_vien_id", "thu", "gio_bat_dau" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_lop_hoc_hinh_thuc_loai_lop_id",
                schema: "dbo",
                table: "lop_hoc",
                column: "hinh_thuc_loai_lop_id");

            migrationBuilder.CreateIndex(
                name: "ix_lop_hoc_trinh_do_id",
                schema: "dbo",
                table: "lop_hoc",
                column: "trinh_do_id");

            migrationBuilder.CreateIndex(
                name: "uq_lop_hoc_ma_lop",
                schema: "dbo",
                table: "lop_hoc",
                column: "ma_lop",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_luot_tham_du_bai_hoc_muc_tieu_id",
                schema: "dbo",
                table: "luot_tham_du",
                column: "bai_hoc_muc_tieu_id");

            migrationBuilder.CreateIndex(
                name: "ix_luot_tham_du_buoi_hoc_id",
                schema: "dbo",
                table: "luot_tham_du",
                column: "buoi_hoc_id");

            migrationBuilder.CreateIndex(
                name: "ix_luot_tham_du_hoc_vien_id",
                schema: "dbo",
                table: "luot_tham_du",
                column: "hoc_vien_id");

            migrationBuilder.CreateIndex(
                name: "uqf_luot_tham_du_hoc_vien_id_buoi_hoc_id",
                schema: "dbo",
                table: "luot_tham_du",
                columns: new[] { "hoc_vien_id", "buoi_hoc_id" },
                unique: true,
                filter: "[deleted_at] IS NULL");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                schema: "dbo",
                table: "nguoi_dung",
                column: "normalized_email");

            migrationBuilder.CreateIndex(
                name: "uq_nguoi_dung_ten_dang_nhap",
                schema: "dbo",
                table: "nguoi_dung",
                column: "ten_dang_nhap",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uqf_nguoi_dung_normalized_user_name",
                schema: "dbo",
                table: "nguoi_dung",
                column: "normalized_user_name",
                unique: true,
                filter: "[normalized_user_name] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_nhat_ky_thao_tac_nguoi_thuc_hien_id",
                schema: "dbo",
                table: "nhat_ky_thao_tac",
                column: "nguoi_thuc_hien_id");

            migrationBuilder.CreateIndex(
                name: "ix_phan_cong_giang_day_giang_vien_id",
                schema: "dbo",
                table: "phan_cong_giang_day",
                column: "giang_vien_id");

            migrationBuilder.CreateIndex(
                name: "ix_phan_cong_giang_day_lop_hoc_id",
                schema: "dbo",
                table: "phan_cong_giang_day",
                column: "lop_hoc_id");

            migrationBuilder.CreateIndex(
                name: "uqf_phan_cong_giang_day_lop_hoc_id_vai_tro",
                schema: "dbo",
                table: "phan_cong_giang_day",
                columns: new[] { "lop_hoc_id", "vai_tro" },
                unique: true,
                filter: "[ngay_ket_thuc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "uq_phong_hoc_ma_phong",
                schema: "dbo",
                table: "phong_hoc",
                column: "ma_phong",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_so_cai_so_buoi_hop_dong_id",
                schema: "dbo",
                table: "so_cai_so_buoi",
                column: "hop_dong_id");

            migrationBuilder.CreateIndex(
                name: "ix_so_cai_so_buoi_nguoi_ghi_id",
                schema: "dbo",
                table: "so_cai_so_buoi",
                column: "nguoi_ghi_id");

            migrationBuilder.CreateIndex(
                name: "ix_thanh_vien_lop_lop_hoc_id",
                schema: "dbo",
                table: "thanh_vien_lop",
                column: "lop_hoc_id");

            migrationBuilder.CreateIndex(
                name: "uq_thanh_vien_lop_hoc_vien_id_ngay_vao",
                schema: "dbo",
                table: "thanh_vien_lop",
                columns: new[] { "hoc_vien_id", "ngay_vao" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uqf_thanh_vien_lop_hoc_vien_id",
                schema: "dbo",
                table: "thanh_vien_lop",
                column: "hoc_vien_id",
                unique: true,
                filter: "[ngay_ra] IS NULL");

            migrationBuilder.CreateIndex(
                name: "uq_trinh_do_ten_trinh_do",
                schema: "dbo",
                table: "trinh_do",
                column: "ten_trinh_do",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uq_trinh_do_thu_tu",
                schema: "dbo",
                table: "trinh_do",
                column: "thu_tu",
                unique: true);
            // Objects below are raw SQL, not generated by HasTrigger/HasQueryFilter.
            // Keep each CREATE TRIGGER/FUNCTION as its own SQL batch.
            migrationBuilder.Sql(@"EXEC(N'CREATE TRIGGER dbo.trg_so_cai_so_buoi_chi_them ON dbo.so_cai_so_buoi
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    THROW 50001, N''Bảng so_cai_so_buoi chỉ được thêm dòng; sai thì ghi dòng điều chỉnh.'', 1;
END;')");

            migrationBuilder.Sql(@"EXEC(N'CREATE TRIGGER dbo.trg_nhat_ky_thao_tac_chi_them ON dbo.nhat_ky_thao_tac
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    THROW 50001, N''Bảng nhat_ky_thao_tac chỉ được thêm dòng; sai thì ghi dòng điều chỉnh.'', 1;
END;')");

            migrationBuilder.Sql(@"EXEC(N'CREATE FUNCTION dbo.fn_hoc_vien_hop_le_cua_buoi (@buoi_hoc_id BIGINT)
RETURNS TABLE
AS
RETURN (
    SELECT l.hoc_vien_id, l.loai
      FROM dbo.luot_tham_du l
      JOIN dbo.buoi_hoc b ON b.id = l.buoi_hoc_id
     WHERE l.buoi_hoc_id = @buoi_hoc_id AND b.trang_thai = ''locked''
       AND l.deleted_at IS NULL AND l.co_mat IS NOT NULL
    UNION
    SELECT tv.hoc_vien_id, CAST(''main'' AS VARCHAR(10)) AS loai
      FROM dbo.buoi_hoc b
      JOIN dbo.thanh_vien_lop tv ON tv.lop_hoc_id = b.lop_hoc_id
           AND tv.ngay_vao <= b.ngay AND (tv.ngay_ra IS NULL OR b.ngay < tv.ngay_ra)
      JOIN dbo.hoc_vien hv ON hv.id = tv.hoc_vien_id AND hv.deleted_at IS NULL AND hv.trang_thai = ''studying''
     WHERE b.id = @buoi_hoc_id AND b.trang_thai = ''pending''
       AND EXISTS (SELECT 1 FROM dbo.hop_dong hd
                    WHERE hd.hoc_vien_id = hv.id AND hd.deleted_at IS NULL AND hd.ngay_bat_dau <= b.ngay
                      AND (hd.ngay_ket_thuc IS NULL OR b.ngay <= hd.ngay_ket_thuc))
    UNION
    SELECT l.hoc_vien_id, CAST(''makeup'' AS VARCHAR(10)) AS loai
      FROM dbo.luot_tham_du l
      JOIN dbo.buoi_hoc b ON b.id = l.buoi_hoc_id
      JOIN dbo.hoc_vien hv ON hv.id = l.hoc_vien_id AND hv.deleted_at IS NULL AND hv.trang_thai = ''studying''
     WHERE l.buoi_hoc_id = @buoi_hoc_id AND b.trang_thai = ''pending''
       AND l.loai = ''makeup'' AND l.deleted_at IS NULL
       AND (l.bai_hoc_muc_tieu_id IS NULL OR l.bai_hoc_muc_tieu_id = b.bai_hoc_id)
       AND EXISTS (SELECT 1 FROM dbo.hop_dong hd
                    WHERE hd.hoc_vien_id = hv.id AND hd.deleted_at IS NULL AND hd.ngay_bat_dau <= b.ngay
                      AND (hd.ngay_ket_thuc IS NULL OR b.ngay <= hd.ngay_ket_thuc))
       AND NOT EXISTS (SELECT 1 FROM dbo.thanh_vien_lop tv2
                        WHERE tv2.hoc_vien_id = l.hoc_vien_id AND tv2.lop_hoc_id = b.lop_hoc_id
                          AND tv2.ngay_vao <= b.ngay AND (tv2.ngay_ra IS NULL OR b.ngay < tv2.ngay_ra))
);')");

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Remove raw SQL objects before dropping their tables.
            migrationBuilder.Sql("DROP FUNCTION IF EXISTS dbo.fn_hoc_vien_hop_le_cua_buoi;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS dbo.trg_nhat_ky_thao_tac_chi_them;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS dbo.trg_so_cai_so_buoi_chi_them;");

            migrationBuilder.DropTable(
                name: "AspNetRoleClaims",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "AspNetUserClaims",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "AspNetUserLogins",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "AspNetUserRoles",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "AspNetUserTokens",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "ca_hoc",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "canh_bao",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "ket_qua_danh_gia",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "lich_ranh_giang_vien",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "lich_ranh_hoc_vien",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "luot_tham_du",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "nhat_ky_thao_tac",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "phan_cong_giang_day",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "so_cai_so_buoi",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "tham_so",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "thanh_vien_lop",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "AspNetRoles",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "buoi_hoc",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "hop_dong",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "bai_hoc",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "giang_vien",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "lop_hoc",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "phong_hoc",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "hoc_vien",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "hinh_thuc_loai_lop",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "nguoi_dung",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "trinh_do",
                schema: "dbo");
        }
    }
}
