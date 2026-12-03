using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace AmericanStudy.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class Them_ChuongTrinh : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "uq_trinh_do_ten_trinh_do",
                schema: "dbo",
                table: "trinh_do");

            migrationBuilder.DropIndex(
                name: "uq_trinh_do_thu_tu",
                schema: "dbo",
                table: "trinh_do");

            migrationBuilder.AddColumn<long>(
                name: "chuong_trinh_id",
                schema: "dbo",
                table: "trinh_do",
                type: "bigint",
                nullable: true);
            
            migrationBuilder.AddColumn<long>(
                name: "chuong_trinh_id",
                schema: "dbo",
                table: "hop_dong",
                type: "bigint",
                nullable: false);

            migrationBuilder.CreateTable(
                name: "chuong_trinh",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ma_chuong_trinh = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    ten_chuong_trinh = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    updated_at = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_chuong_trinh", x => x.id);
                });

            migrationBuilder.InsertData(
                schema: "dbo",
                table: "chuong_trinh",
                columns: new[] { "id", "created_at", "ma_chuong_trinh", "ten_chuong_trinh", "updated_at" },
                values: new object[,]
                {
                    { 1L, null, "IELTS", "IELTS", null },
                    { 2L, null, "SAT", "SAT", null },
                    { 3L, null, "DEBATE", "Debate", null }
                });
            
            migrationBuilder.Sql(
                "EXEC(N'UPDATE [dbo].[trinh_do] SET [chuong_trinh_id] = 1 WHERE [id] IN (1, 2, 3)');");

            migrationBuilder.AlterColumn<long>(
                name: "chuong_trinh_id",
                schema: "dbo",
                table: "trinh_do",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldNullable: true);

            migrationBuilder.InsertData(
                schema: "dbo",
                table: "trinh_do",
                columns: new[] { "id", "chuong_trinh_id", "created_at", "la_trinh_do_cuoi", "so_buoi_chuan", "ten_trinh_do", "thu_tu", "updated_at" },
                values: new object[,]
                {
                    { 4L, 2L, null, false, (byte)15, "Beginner", (byte)1, null },
                    { 5L, 2L, null, false, (byte)15, "Intermediate", (byte)2, null },
                    { 6L, 2L, null, true, (byte)15, "Advanced", (byte)3, null },
                    { 7L, 3L, null, false, (byte)15, "Beginner", (byte)1, null },
                    { 8L, 3L, null, false, (byte)15, "Intermediate", (byte)2, null },
                    { 9L, 3L, null, true, (byte)15, "Advanced", (byte)3, null }
                });

            migrationBuilder.CreateIndex(
                name: "ix_trinh_do_chuong_trinh_id",
                schema: "dbo",
                table: "trinh_do",
                column: "chuong_trinh_id");

            migrationBuilder.CreateIndex(
                name: "uq_trinh_do_chuong_trinh_id_ten_trinh_do",
                schema: "dbo",
                table: "trinh_do",
                columns: new[] { "chuong_trinh_id", "ten_trinh_do" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uq_trinh_do_chuong_trinh_id_thu_tu",
                schema: "dbo",
                table: "trinh_do",
                columns: new[] { "chuong_trinh_id", "thu_tu" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uqf_trinh_do_chuong_trinh_id_cuoi",
                schema: "dbo",
                table: "trinh_do",
                column: "chuong_trinh_id",
                unique: true,
                filter: "[la_trinh_do_cuoi] = 1");

            migrationBuilder.CreateIndex(
                name: "ix_hop_dong_chuong_trinh_id",
                schema: "dbo",
                table: "hop_dong",
                column: "chuong_trinh_id");

            migrationBuilder.CreateIndex(
                name: "uq_chuong_trinh_ma_chuong_trinh",
                schema: "dbo",
                table: "chuong_trinh",
                column: "ma_chuong_trinh",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uq_chuong_trinh_ten_chuong_trinh",
                schema: "dbo",
                table: "chuong_trinh",
                column: "ten_chuong_trinh",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "fk_hop_dong_chuong_trinh_id",
                schema: "dbo",
                table: "hop_dong",
                column: "chuong_trinh_id",
                principalSchema: "dbo",
                principalTable: "chuong_trinh",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_trinh_do_chuong_trinh_id",
                schema: "dbo",
                table: "trinh_do",
                column: "chuong_trinh_id",
                principalSchema: "dbo",
                principalTable: "chuong_trinh",
                principalColumn: "id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_hop_dong_chuong_trinh_id",
                schema: "dbo",
                table: "hop_dong");

            migrationBuilder.DropForeignKey(
                name: "fk_trinh_do_chuong_trinh_id",
                schema: "dbo",
                table: "trinh_do");

            migrationBuilder.DropTable(
                name: "chuong_trinh",
                schema: "dbo");

            migrationBuilder.DropIndex(
                name: "ix_trinh_do_chuong_trinh_id",
                schema: "dbo",
                table: "trinh_do");

            migrationBuilder.DropIndex(
                name: "uq_trinh_do_chuong_trinh_id_ten_trinh_do",
                schema: "dbo",
                table: "trinh_do");

            migrationBuilder.DropIndex(
                name: "uq_trinh_do_chuong_trinh_id_thu_tu",
                schema: "dbo",
                table: "trinh_do");

            migrationBuilder.DropIndex(
                name: "uqf_trinh_do_chuong_trinh_id_cuoi",
                schema: "dbo",
                table: "trinh_do");

            migrationBuilder.DropIndex(
                name: "ix_hop_dong_chuong_trinh_id",
                schema: "dbo",
                table: "hop_dong");

            migrationBuilder.DeleteData(
                schema: "dbo",
                table: "trinh_do",
                keyColumn: "id",
                keyValue: 4L);

            migrationBuilder.DeleteData(
                schema: "dbo",
                table: "trinh_do",
                keyColumn: "id",
                keyValue: 5L);

            migrationBuilder.DeleteData(
                schema: "dbo",
                table: "trinh_do",
                keyColumn: "id",
                keyValue: 6L);

            migrationBuilder.DeleteData(
                schema: "dbo",
                table: "trinh_do",
                keyColumn: "id",
                keyValue: 7L);

            migrationBuilder.DeleteData(
                schema: "dbo",
                table: "trinh_do",
                keyColumn: "id",
                keyValue: 8L);

            migrationBuilder.DeleteData(
                schema: "dbo",
                table: "trinh_do",
                keyColumn: "id",
                keyValue: 9L);

            migrationBuilder.DropColumn(
                name: "chuong_trinh_id",
                schema: "dbo",
                table: "trinh_do");

            migrationBuilder.DropColumn(
                name: "chuong_trinh_id",
                schema: "dbo",
                table: "hop_dong");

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
        }
    }
}
