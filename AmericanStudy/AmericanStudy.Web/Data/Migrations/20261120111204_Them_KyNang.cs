using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AmericanStudy.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class Them_KyNang : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Pha 6.0: chan du lieu moi truoc khi doi bat ky luoc do nao.

            migrationBuilder.Sql(@"
IF EXISTS (SELECT 1 FROM dbo.lop_hoc) OR EXISTS (SELECT 1 FROM dbo.ca_hoc)
   OR EXISTS (SELECT 1 FROM dbo.buoi_hoc) OR EXISTS (SELECT 1 FROM dbo.phan_cong_giang_day)
   OR EXISTS (SELECT 1 FROM dbo.bai_hoc)
    THROW 51124, N'Them_KyNang: đã có lớp, ca, buổi, phân công hoặc bài học nhập sau khi dọn dữ liệu thử; phải lập phương án ánh xạ trước', 1;
");

            // Pha 6.1: tao 3 bang moi va chi muc cua chung.

            migrationBuilder.CreateTable(
                name: "ky_nang",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    chuong_trinh_id = table.Column<long>(type: "bigint", nullable: false),
                    ma_ky_nang = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    ten_ky_nang = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    thu_tu = table.Column<byte>(type: "tinyint", nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    updated_at = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_ky_nang", x => x.id);
                    table.CheckConstraint("ck_ky_nang_thu_tu", "thu_tu > 0");
                    table.ForeignKey(
                        name: "fk_ky_nang_chuong_trinh_id",
                        column: x => x.chuong_trinh_id,
                        principalSchema: "dbo",
                        principalTable: "chuong_trinh",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "thanh_phan_danh_gia",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    chuong_trinh_id = table.Column<long>(type: "bigint", nullable: false),
                    ma_thanh_phan = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    ten_thanh_phan = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    thu_tu = table.Column<byte>(type: "tinyint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_thanh_phan_danh_gia", x => x.id);
                    table.CheckConstraint("ck_thanh_phan_danh_gia_thu_tu", "thu_tu > 0");
                    table.ForeignKey(
                        name: "fk_thanh_phan_danh_gia_chuong_trinh_id",
                        column: x => x.chuong_trinh_id,
                        principalSchema: "dbo",
                        principalTable: "chuong_trinh",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "chi_tiet_ket_qua_danh_gia",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ket_qua_danh_gia_id = table.Column<long>(type: "bigint", nullable: false),
                    thanh_phan_danh_gia_id = table.Column<long>(type: "bigint", nullable: false),
                    diem = table.Column<decimal>(type: "decimal(6,2)", nullable: false),
                    diem_toi_da = table.Column<decimal>(type: "decimal(6,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_chi_tiet_ket_qua_danh_gia", x => x.id);
                    table.CheckConstraint("ck_chi_tiet_ket_qua_danh_gia_diem", "diem_toi_da > 0 AND diem >= 0 AND diem <= diem_toi_da");
                    table.ForeignKey(
                        name: "fk_chi_tiet_ket_qua_danh_gia_ket_qua_danh_gia_id",
                        column: x => x.ket_qua_danh_gia_id,
                        principalSchema: "dbo",
                        principalTable: "ket_qua_danh_gia",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_chi_tiet_ket_qua_danh_gia_thanh_phan_danh_gia_id",
                        column: x => x.thanh_phan_danh_gia_id,
                        principalSchema: "dbo",
                        principalTable: "thanh_phan_danh_gia",
                        principalColumn: "id");
                });

            migrationBuilder.CreateIndex(
                name: "ix_chi_tiet_ket_qua_danh_gia_thanh_phan_danh_gia_id",
                schema: "dbo",
                table: "chi_tiet_ket_qua_danh_gia",
                column: "thanh_phan_danh_gia_id");

            migrationBuilder.CreateIndex(
                name: "uq_chi_tiet_ket_qua_danh_gia_ket_qua_id_thanh_phan_id",
                schema: "dbo",
                table: "chi_tiet_ket_qua_danh_gia",
                columns: new[] { "ket_qua_danh_gia_id", "thanh_phan_danh_gia_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uq_ky_nang_chuong_trinh_id_ma_ky_nang",
                schema: "dbo",
                table: "ky_nang",
                columns: new[] { "chuong_trinh_id", "ma_ky_nang" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uq_ky_nang_chuong_trinh_id_ten_ky_nang",
                schema: "dbo",
                table: "ky_nang",
                columns: new[] { "chuong_trinh_id", "ten_ky_nang" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uq_thanh_phan_danh_gia_chuong_trinh_id_ma_thanh_phan",
                schema: "dbo",
                table: "thanh_phan_danh_gia",
                columns: new[] { "chuong_trinh_id", "ma_thanh_phan" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uq_thanh_phan_danh_gia_chuong_trinh_id_ten_thanh_phan",
                schema: "dbo",
                table: "thanh_phan_danh_gia",
                columns: new[] { "chuong_trinh_id", "ten_thanh_phan" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uq_thanh_phan_danh_gia_chuong_trinh_id_thu_tu",
                schema: "dbo",
                table: "thanh_phan_danh_gia",
                columns: new[] { "chuong_trinh_id", "thu_tu" },
                unique: true);

            // Pha 6.1: seed theo ma chuong trinh, khong doan IDENTITY.

            migrationBuilder.Sql(@"
INSERT INTO dbo.ky_nang (chuong_trinh_id, ma_ky_nang, ten_ky_nang, thu_tu)
SELECT id, 'RW', N'Reading + Writing', 1 FROM dbo.chuong_trinh WHERE ma_chuong_trinh = 'IELTS' UNION ALL
SELECT id, 'LS', N'Listening + Speaking', 2 FROM dbo.chuong_trinh WHERE ma_chuong_trinh = 'IELTS' UNION ALL
SELECT id, 'MATH', N'Math', 1 FROM dbo.chuong_trinh WHERE ma_chuong_trinh = 'SAT' UNION ALL
SELECT id, 'VERBAL', N'Verbal', 2 FROM dbo.chuong_trinh WHERE ma_chuong_trinh = 'SAT' UNION ALL
SELECT id, 'DEBATE', N'Debate', 1 FROM dbo.chuong_trinh WHERE ma_chuong_trinh = 'DEBATE';
IF (SELECT COUNT_BIG(*) FROM dbo.ky_nang) <> 5
    THROW 51121, N'Them_KyNang: seed 5 ky nang khong day du', 1;
");

            migrationBuilder.Sql(@"
INSERT INTO dbo.thanh_phan_danh_gia (chuong_trinh_id, ma_thanh_phan, ten_thanh_phan, thu_tu)
SELECT id, 'READING',   N'Reading',   1 FROM dbo.chuong_trinh WHERE ma_chuong_trinh = 'IELTS'  UNION ALL
SELECT id, 'WRITING',   N'Writing',   2 FROM dbo.chuong_trinh WHERE ma_chuong_trinh = 'IELTS'  UNION ALL
SELECT id, 'LISTENING', N'Listening', 3 FROM dbo.chuong_trinh WHERE ma_chuong_trinh = 'IELTS'  UNION ALL
SELECT id, 'SPEAKING',  N'Speaking',  4 FROM dbo.chuong_trinh WHERE ma_chuong_trinh = 'IELTS'  UNION ALL
SELECT id, 'MATH',      N'Math',      1 FROM dbo.chuong_trinh WHERE ma_chuong_trinh = 'SAT'    UNION ALL
SELECT id, 'VERBAL',    N'Verbal',    2 FROM dbo.chuong_trinh WHERE ma_chuong_trinh = 'SAT';
");

            // Pha 6.2: them 5 cot theo dang nullable; giu lop_hoc_id cu cho den pha 6.6.

            migrationBuilder.AddColumn<long>(
                name: "ky_nang_id",
                schema: "dbo",
                table: "phan_cong_giang_day",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "ky_nang_id",
                schema: "dbo",
                table: "giang_vien",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "ky_nang_id",
                schema: "dbo",
                table: "ca_hoc",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "ky_nang_id",
                schema: "dbo",
                table: "bai_hoc",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "ca_hoc_id",
                schema: "dbo",
                table: "buoi_hoc",
                type: "bigint",
                nullable: true);

            // Pha 6.2b: drop CHECK truoc khi ALTER decimal(5,2) -> decimal(6,2).

            migrationBuilder.DropCheckConstraint(
                name: "ck_ket_qua_danh_gia_diem",
                schema: "dbo",
                table: "ket_qua_danh_gia");

            migrationBuilder.AlterColumn<decimal>(
                name: "diem",
                schema: "dbo",
                table: "ket_qua_danh_gia",
                type: "decimal(6,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(5,2)");

            migrationBuilder.AlterColumn<decimal>(
                name: "diem_toi_da",
                schema: "dbo",
                table: "ket_qua_danh_gia",
                type: "decimal(6,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(5,2)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_ket_qua_danh_gia_diem",
                schema: "dbo",
                table: "ket_qua_danh_gia",
                sql: "diem_toi_da > 0 AND diem >= 0 AND diem <= diem_toi_da");

            // Pha 6.3: gan ky nang cho GV theo id + ho ten da xac nhan.

            migrationBuilder.Sql(@"
DECLARE @map TABLE (giang_vien_id BIGINT PRIMARY KEY, ho_ten NVARCHAR(100) NOT NULL,
                     ma_chuong_trinh VARCHAR(20) NOT NULL, ma_ky_nang VARCHAR(20) NOT NULL);
INSERT INTO @map (giang_vien_id, ho_ten, ma_chuong_trinh, ma_ky_nang) VALUES
    (1, N'Giáo viên Test 01', 'IELTS', 'RW'),
    (3, N'Giáo viên Test 02', 'SAT',   'MATH'),
    (4, N'Giáo viên Test 03', 'SAT',   'VERBAL'),
    (5, N'Giáo viên Test 04', 'IELTS', 'LS');
UPDATE gv SET gv.ky_nang_id = kn.id
  FROM dbo.giang_vien gv
  JOIN @map m ON m.giang_vien_id = gv.id AND m.ho_ten = gv.ho_ten
  JOIN dbo.chuong_trinh c ON c.ma_chuong_trinh = m.ma_chuong_trinh
  JOIN dbo.ky_nang kn ON kn.chuong_trinh_id = c.id AND kn.ma_ky_nang = m.ma_ky_nang
 WHERE gv.loai = 'teacher' AND gv.ky_nang_id IS NULL;
IF @@ROWCOUNT <> 4
    THROW 51123, N'Them_KyNang: gán chuyên môn khác đúng 4 GV (id hoặc họ tên không khớp bảng đã chốt)', 1;
");

            // Pha 6.4: kiem chung, dem hang khong doi (hien du kien 0,0,0).

            migrationBuilder.Sql(@"
IF EXISTS (SELECT 1 FROM dbo.buoi_hoc WHERE ca_hoc_id IS NULL)
    THROW 51101, N'Them_KyNang: còn buổi chưa có ca gốc', 1;
IF EXISTS (SELECT 1 FROM dbo.buoi_hoc b LEFT JOIN dbo.ca_hoc c ON c.id = b.ca_hoc_id WHERE c.id IS NULL)
    THROW 51102, N'Them_KyNang: buổi trỏ ca không tồn tại', 1;
IF EXISTS (SELECT 1 FROM dbo.buoi_hoc b JOIN dbo.ca_hoc c ON c.id = b.ca_hoc_id WHERE b.lop_hoc_id <> c.lop_hoc_id)
    THROW 51103, N'Them_KyNang: buổi trỏ ca của lớp khác', 1;
IF EXISTS (SELECT 1 FROM dbo.ca_hoc WHERE ky_nang_id IS NULL)
    THROW 51104, N'Them_KyNang: còn ca chưa có kỹ năng', 1;
IF EXISTS (SELECT 1 FROM dbo.ca_hoc c JOIN dbo.lop_hoc lh ON lh.id = c.lop_hoc_id
             JOIN dbo.trinh_do td ON td.id = lh.trinh_do_id
             LEFT JOIN dbo.ky_nang kn ON kn.id = c.ky_nang_id
            WHERE kn.id IS NULL OR kn.chuong_trinh_id <> td.chuong_trinh_id)
    THROW 51105, N'Them_KyNang: kỹ năng của ca không thuộc chương trình của lớp', 1;
IF EXISTS (SELECT 1 FROM dbo.ca_hoc GROUP BY lop_hoc_id, ky_nang_id HAVING COUNT(*) > 1)
    THROW 51106, N'Them_KyNang: lớp có hai ca cùng kỹ năng', 1;
IF EXISTS (SELECT 1 FROM dbo.giang_vien WHERE loai = 'teacher' AND ky_nang_id IS NULL)
    THROW 51107, N'Them_KyNang: GV chưa có kỹ năng chuyên môn', 1;
IF EXISTS (SELECT 1 FROM dbo.giang_vien WHERE loai = 'assistant' AND ky_nang_id IS NOT NULL)
    THROW 51108, N'Them_KyNang: TA có kỹ năng chuyên môn', 1;
IF EXISTS (SELECT 1 FROM dbo.phan_cong_giang_day WHERE ky_nang_id IS NULL)
    THROW 51109, N'Them_KyNang: phân công chưa có kỹ năng', 1;
-- 51110 (bản 5.1, an toàn với NULL): phân công vai trò GV mà người đó không phải GV, hoặc không có / khác kỹ năng
-- chuyên môn. KHÔNG so pc.vai_tro <> g.loai cho mọi dòng: vai trò là ảnh chụp lúc phân công (TL 9.3 ý 23), TA đã nâng
-- lên GV vẫn có phân công TA cũ hợp lệ. Chỉ chặn chiều không có trong nghiệp vụ: vai trò GV mà hồ sơ là TA.
IF EXISTS (SELECT 1 FROM dbo.phan_cong_giang_day pc JOIN dbo.giang_vien g ON g.id = pc.giang_vien_id
            WHERE pc.vai_tro = 'teacher'
              AND (g.loai <> 'teacher' OR g.ky_nang_id IS NULL OR g.ky_nang_id <> pc.ky_nang_id))
    THROW 51110, N'Them_KyNang: phân công GV không đúng loại hoặc khác kỹ năng chuyên môn', 1;
IF EXISTS (SELECT 1 FROM dbo.bai_hoc WHERE ky_nang_id IS NULL)
    THROW 51111, N'Them_KyNang: bài học chưa có kỹ năng', 1;
-- 51113 (K25): kỹ năng của phân công thuộc chương trình của lớp
IF EXISTS (SELECT 1 FROM dbo.phan_cong_giang_day pc JOIN dbo.lop_hoc lh ON lh.id = pc.lop_hoc_id
             JOIN dbo.trinh_do td ON td.id = lh.trinh_do_id
             LEFT JOIN dbo.ky_nang kn ON kn.id = pc.ky_nang_id
            WHERE kn.id IS NULL OR kn.chuong_trinh_id <> td.chuong_trinh_id)
    THROW 51113, N'Them_KyNang: kỹ năng của phân công không thuộc chương trình của lớp', 1;
-- 51114 (K12): GV dạy thay đúng kỹ năng của ca gốc (TA dạy thay không xét)
IF EXISTS (SELECT 1 FROM dbo.buoi_hoc b JOIN dbo.ca_hoc c ON c.id = b.ca_hoc_id
             JOIN dbo.giang_vien g ON g.id = b.gv_day_thay_id
            WHERE g.ky_nang_id IS NULL OR g.ky_nang_id <> c.ky_nang_id)
    THROW 51114, N'Them_KyNang: GV dạy thay khác kỹ năng của buổi', 1;
-- 51115 (K29 vế ""không thiếu""): lớp đang học có đúng một ca cho MỌI kỹ năng của chương trình.
-- Lớp đã đóng không xét (lịch sử). Thiếu thì bảng ánh xạ phải có ca bổ sung SV xác nhận (TL mục 11).
IF EXISTS (SELECT 1 FROM dbo.lop_hoc lh JOIN dbo.trinh_do td ON td.id = lh.trinh_do_id
             JOIN dbo.ky_nang kn ON kn.chuong_trinh_id = td.chuong_trinh_id
            WHERE lh.trang_thai = 'active' AND lh.deleted_at IS NULL
              AND NOT EXISTS (SELECT 1 FROM dbo.ca_hoc c WHERE c.lop_hoc_id = lh.id AND c.ky_nang_id = kn.id))
    THROW 51115, N'Them_KyNang: lớp đang học thiếu ca cho một kỹ năng', 1;
-- 51118 (BR13): lớp đang học có phân công GV còn mở cho MỌI kỹ năng (kể cả phân công danh nghĩa của GV đã ngừng dạy).
IF EXISTS (SELECT 1 FROM dbo.lop_hoc lh JOIN dbo.trinh_do td ON td.id = lh.trinh_do_id
             JOIN dbo.ky_nang kn ON kn.chuong_trinh_id = td.chuong_trinh_id
            WHERE lh.trang_thai = 'active' AND lh.deleted_at IS NULL
              AND NOT EXISTS (SELECT 1 FROM dbo.phan_cong_giang_day pc
                               WHERE pc.lop_hoc_id = lh.id AND pc.ky_nang_id = kn.id
                                 AND pc.vai_tro = 'teacher' AND pc.ngay_ket_thuc IS NULL))
    THROW 51118, N'Them_KyNang: lớp đang học thiếu GV phân công cho một kỹ năng', 1;
-- 51116 (K25, vế bài học): kỹ năng của bài thuộc chương trình của trình độ bài (hiện 0 bài; giữ để an toàn)
IF EXISTS (SELECT 1 FROM dbo.bai_hoc bh JOIN dbo.trinh_do td ON td.id = bh.trinh_do_id
             LEFT JOIN dbo.ky_nang kn ON kn.id = bh.ky_nang_id
            WHERE bh.deleted_at IS NULL AND (kn.id IS NULL OR kn.chuong_trinh_id <> td.chuong_trinh_id))
    THROW 51116, N'Them_KyNang: kỹ năng của bài không thuộc chương trình của trình độ bài', 1;
-- 51117 (K28): bài của buổi cùng kỹ năng với ca gốc
IF EXISTS (SELECT 1 FROM dbo.buoi_hoc b JOIN dbo.ca_hoc c ON c.id = b.ca_hoc_id
             JOIN dbo.bai_hoc bh ON bh.id = b.bai_hoc_id
            WHERE bh.ky_nang_id IS NULL OR bh.ky_nang_id <> c.ky_nang_id)
    THROW 51117, N'Them_KyNang: bài của buổi khác kỹ năng của ca gốc', 1;
-- 51119 (K9, bản 5.2): không có hai phân công cùng lớp, kỹ năng, vai trò chồng khoảng ngày, KỂ CẢ dòng đã đóng
-- (UNIQUE lọc chỉ chặn hai dòng còn mở). Chồng nhau thì D6 lỗi ""Subquery returned more than 1 value"". Ngày kết thúc
-- tính cả ngày đó, như D6. Dòng rỗng (kết thúc = bắt đầu − 1, CHECK cho phép) không xét. Bắt cả dòng TA tách sai
-- (hai TA cùng kỹ năng chồng ngày) và dòng GV mới thêm cho kỹ năng còn lại chồng với dòng cũ của cùng kỹ năng.
IF EXISTS (SELECT 1 FROM dbo.phan_cong_giang_day a JOIN dbo.phan_cong_giang_day p
             ON p.lop_hoc_id = a.lop_hoc_id AND p.ky_nang_id = a.ky_nang_id AND p.vai_tro = a.vai_tro AND p.id > a.id
            WHERE (a.ngay_ket_thuc IS NULL OR a.ngay_ket_thuc >= a.ngay_bat_dau)
              AND (p.ngay_ket_thuc IS NULL OR p.ngay_ket_thuc >= p.ngay_bat_dau)
              AND a.ngay_bat_dau <= COALESCE(p.ngay_ket_thuc, '99991231')
              AND p.ngay_bat_dau <= COALESCE(a.ngay_ket_thuc, '99991231'))
    THROW 51119, N'Them_KyNang: hai phân công cùng lớp, kỹ năng, vai trò chồng khoảng ngày', 1;
-- 51121 (bản 5.3): danh mục thành phần điểm đã nạp đủ ở pha 6.1 (IELTS 4: Reading, Writing, Listening, Speaking;
-- SAT 2: Math, Verbal). Chi tiết điểm còn trống sau migration nên K31 tự đạt; D14 dò khi đã có dữ liệu.
IF (SELECT COUNT(*) FROM dbo.thanh_phan_danh_gia t JOIN dbo.chuong_trinh c ON c.id = t.chuong_trinh_id
     WHERE c.ma_chuong_trinh = 'IELTS' AND t.ma_thanh_phan IN ('READING', 'WRITING', 'LISTENING', 'SPEAKING')) <> 4
   OR (SELECT COUNT(*) FROM dbo.thanh_phan_danh_gia t JOIN dbo.chuong_trinh c ON c.id = t.chuong_trinh_id
     WHERE c.ma_chuong_trinh = 'SAT' AND t.ma_thanh_phan IN ('MATH', 'VERBAL')) <> 2
    THROW 51121, N'Them_KyNang: danh mục thành phần điểm (IELTS 4, SAT 2) chưa nạp đủ', 1;
-- 51112: số dòng không đổi. Ba hằng số SV ĐIỀN từ kết quả 1.1 ngay trước khi chạy (để -1 thì migration luôn dừng,
-- buộc phải điền). Sau Don_DuLieuThu_UC3 dự kiến 0, 0, 0 – vẫn phải chạy 1.1 để xác nhận rồi mới điền. Chạy lại cùng khối này sau pha 6.6 (bỏ cột lop_hoc_id) nếu muốn kiểm hai lần.
DECLARE @so_buoi_truoc BIGINT = 0, @so_luot_truoc BIGINT = 0, @so_canh_bao_truoc BIGINT = 0;
IF (SELECT COUNT_BIG(*) FROM dbo.buoi_hoc) <> @so_buoi_truoc
   OR (SELECT COUNT_BIG(*) FROM dbo.luot_tham_du) <> @so_luot_truoc
   OR (SELECT COUNT_BIG(*) FROM dbo.canh_bao) <> @so_canh_bao_truoc
    THROW 51112, N'Them_KyNang: số dòng buổi, lượt tham dự hoặc cảnh báo khác trước migration', 1;
");

            // Pha 6.5: sau khi kiem chung moi ep NOT NULL, tao FK/index/trigger.

            migrationBuilder.AlterColumn<long>(
                name: "ky_nang_id",
                schema: "dbo",
                table: "phan_cong_giang_day",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldNullable: true);

            migrationBuilder.AlterColumn<long>(
                name: "ky_nang_id",
                schema: "dbo",
                table: "ca_hoc",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldNullable: true);

            migrationBuilder.AlterColumn<long>(
                name: "ky_nang_id",
                schema: "dbo",
                table: "bai_hoc",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldNullable: true);

            migrationBuilder.AlterColumn<long>(
                name: "ca_hoc_id",
                schema: "dbo",
                table: "buoi_hoc",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldNullable: true);

            migrationBuilder.DropIndex(
                name: "uqf_phan_cong_giang_day_lop_hoc_id_vai_tro",
                schema: "dbo",
                table: "phan_cong_giang_day");

            migrationBuilder.DropIndex(
                name: "uqf_bai_hoc_trinh_do_id_so_thu_tu",
                schema: "dbo",
                table: "bai_hoc");

            migrationBuilder.CreateIndex(
                name: "ix_phan_cong_giang_day_ky_nang_id",
                schema: "dbo",
                table: "phan_cong_giang_day",
                column: "ky_nang_id");

            migrationBuilder.CreateIndex(
                name: "uqf_phan_cong_giang_day_lop_hoc_id_ky_nang_id_vai_tro",
                schema: "dbo",
                table: "phan_cong_giang_day",
                columns: new[] { "lop_hoc_id", "ky_nang_id", "vai_tro" },
                unique: true,
                filter: "[ngay_ket_thuc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_giang_vien_ky_nang_id",
                schema: "dbo",
                table: "giang_vien",
                column: "ky_nang_id");

            migrationBuilder.AddCheckConstraint(
                name: "ck_giang_vien_ky_nang",
                schema: "dbo",
                table: "giang_vien",
                sql: "(loai = 'teacher' AND ky_nang_id IS NOT NULL) OR (loai = 'assistant' AND ky_nang_id IS NULL)");

            migrationBuilder.CreateIndex(
                name: "ix_ca_hoc_ky_nang_id",
                schema: "dbo",
                table: "ca_hoc",
                column: "ky_nang_id");

            migrationBuilder.CreateIndex(
                name: "uq_ca_hoc_lop_hoc_id_ky_nang_id",
                schema: "dbo",
                table: "ca_hoc",
                columns: new[] { "lop_hoc_id", "ky_nang_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_buoi_hoc_ca_hoc_id_ngay",
                schema: "dbo",
                table: "buoi_hoc",
                columns: new[] { "ca_hoc_id", "ngay" });

            migrationBuilder.CreateIndex(
                name: "ix_bai_hoc_ky_nang_id",
                schema: "dbo",
                table: "bai_hoc",
                column: "ky_nang_id");

            migrationBuilder.CreateIndex(
                name: "uqf_bai_hoc_trinh_do_id_ky_nang_id_so_thu_tu",
                schema: "dbo",
                table: "bai_hoc",
                columns: new[] { "trinh_do_id", "ky_nang_id", "so_thu_tu" },
                unique: true,
                filter: "[deleted_at] IS NULL");

            migrationBuilder.AddForeignKey(
                name: "fk_bai_hoc_ky_nang_id",
                schema: "dbo",
                table: "bai_hoc",
                column: "ky_nang_id",
                principalSchema: "dbo",
                principalTable: "ky_nang",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_buoi_hoc_ca_hoc_id",
                schema: "dbo",
                table: "buoi_hoc",
                column: "ca_hoc_id",
                principalSchema: "dbo",
                principalTable: "ca_hoc",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_ca_hoc_ky_nang_id",
                schema: "dbo",
                table: "ca_hoc",
                column: "ky_nang_id",
                principalSchema: "dbo",
                principalTable: "ky_nang",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_giang_vien_ky_nang_id",
                schema: "dbo",
                table: "giang_vien",
                column: "ky_nang_id",
                principalSchema: "dbo",
                principalTable: "ky_nang",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_phan_cong_giang_day_ky_nang_id",
                schema: "dbo",
                table: "phan_cong_giang_day",
                column: "ky_nang_id",
                principalSchema: "dbo",
                principalTable: "ky_nang",
                principalColumn: "id");

            migrationBuilder.Sql(@"
EXEC sys.sp_executesql N'CREATE TRIGGER dbo.trg_ca_hoc_khoa_ky_nang ON dbo.ca_hoc
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF (UPDATE(ky_nang_id) OR UPDATE(lop_hoc_id)) AND EXISTS (
        SELECT 1
          FROM inserted i
          JOIN deleted d ON d.id = i.id
         WHERE (i.ky_nang_id <> d.ky_nang_id OR i.lop_hoc_id <> d.lop_hoc_id)
           AND EXISTS (SELECT 1 FROM dbo.buoi_hoc b WHERE b.ca_hoc_id = i.id))
        THROW 51010, N''Không đổi kỹ năng hoặc lớp của ca đã có buổi học'', 1;
END;';
");

            // Pha 6.6: thay ham TRUOC khi bo buoi_hoc.lop_hoc_id.

            migrationBuilder.Sql(@"
EXEC sys.sp_executesql N'CREATE OR ALTER FUNCTION dbo.fn_hoc_vien_hop_le_cua_buoi (@buoi_hoc_id BIGINT)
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
      JOIN dbo.ca_hoc c ON c.id = b.ca_hoc_id                          -- bản 5: lớp của buổi qua ca gốc
      JOIN dbo.thanh_vien_lop tv ON tv.lop_hoc_id = c.lop_hoc_id
           AND tv.ngay_vao <= b.ngay AND (tv.ngay_ra IS NULL OR b.ngay < tv.ngay_ra)
      JOIN dbo.hoc_vien hv ON hv.id = tv.hoc_vien_id AND hv.deleted_at IS NULL AND hv.trang_thai = ''studying''
     WHERE b.id = @buoi_hoc_id AND b.trang_thai = ''pending''
       -- bản 4.4: lượt Chính phải khớp hợp đồng hiệu lực tại ngày buổi (BR04, BR18; TL v2.3 bổ sung 5):
       -- trình độ của lớp thuộc chương trình của hợp đồng, cùng hình thức và loại lớp
       AND EXISTS (SELECT 1 FROM dbo.hop_dong hd
                     JOIN dbo.lop_hoc lc ON lc.id = c.lop_hoc_id
                     JOIN dbo.trinh_do tdl ON tdl.id = lc.trinh_do_id
                    WHERE hd.hoc_vien_id = hv.id AND hd.deleted_at IS NULL AND hd.ngay_bat_dau <= b.ngay
                      AND (hd.ngay_ket_thuc IS NULL OR b.ngay <= hd.ngay_ket_thuc)
                      AND tdl.chuong_trinh_id = hd.chuong_trinh_id
                      AND lc.hinh_thuc_loai_lop_id = hd.hinh_thuc_loai_lop_id)
    UNION
    SELECT l.hoc_vien_id, CAST(''makeup'' AS VARCHAR(10)) AS loai
      FROM dbo.luot_tham_du l
      JOIN dbo.buoi_hoc b ON b.id = l.buoi_hoc_id
      JOIN dbo.ca_hoc c ON c.id = b.ca_hoc_id
      JOIN dbo.hoc_vien hv ON hv.id = l.hoc_vien_id AND hv.deleted_at IS NULL AND hv.trang_thai = ''studying''
     WHERE l.buoi_hoc_id = @buoi_hoc_id AND b.trang_thai = ''pending''
       AND l.loai = ''makeup'' AND l.deleted_at IS NULL
       AND ((b.bai_hoc_id IS NULL AND l.bai_hoc_muc_tieu_id IS NULL)
            OR l.bai_hoc_muc_tieu_id = b.bai_hoc_id)
       -- bản 4.2: lượt học bù phải khớp hợp đồng hiệu lực tại ngày buổi (BR04, TL v2.3 bổ sung 3):
       -- cùng chương trình, cùng hình thức, hợp đồng lớp nhóm
       AND EXISTS (SELECT 1 FROM dbo.hop_dong hd
                     JOIN dbo.hinh_thuc_loai_lop hdl ON hdl.id = hd.hinh_thuc_loai_lop_id
                     JOIN dbo.lop_hoc lb ON lb.id = c.lop_hoc_id
                     JOIN dbo.hinh_thuc_loai_lop lbl ON lbl.id = lb.hinh_thuc_loai_lop_id
                     JOIN dbo.trinh_do tdb ON tdb.id = lb.trinh_do_id   -- bản 5: trình độ của buổi = trình độ của lớp (TL 9.2)
                    WHERE hd.hoc_vien_id = hv.id AND hd.deleted_at IS NULL AND hd.ngay_bat_dau <= b.ngay
                      AND (hd.ngay_ket_thuc IS NULL OR b.ngay <= hd.ngay_ket_thuc)
                      AND tdb.chuong_trinh_id = hd.chuong_trinh_id
                      AND lbl.hinh_thuc = hdl.hinh_thuc
                      AND hdl.loai_lop = ''group''
                      AND lbl.loai_lop = ''group'')   -- bản 4.3: lớp đích cũng là lớp nhóm (BR04)
       AND NOT EXISTS (SELECT 1 FROM dbo.thanh_vien_lop tv2
                        WHERE tv2.hoc_vien_id = l.hoc_vien_id AND tv2.lop_hoc_id = c.lop_hoc_id
                          AND tv2.ngay_vao <= b.ngay AND (tv2.ngay_ra IS NULL OR b.ngay < tv2.ngay_ra))
);';
");

            migrationBuilder.DropForeignKey(
                name: "fk_buoi_hoc_lop_hoc_id",
                schema: "dbo",
                table: "buoi_hoc");

            migrationBuilder.DropIndex(
                name: "ix_buoi_hoc_lop_hoc_id",
                schema: "dbo",
                table: "buoi_hoc");

            migrationBuilder.DropColumn(
                name: "lop_hoc_id",
                schema: "dbo",
                table: "buoi_hoc");

            // End Up: tat ca thay doi nam trong migration transaction mac dinh.

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // 5.3.2: No automatic destructive rollback. Restore pre-migration backup instead.
            migrationBuilder.Sql(@"
THROW 51125, N'Them_KyNang: không hỗ trợ Down(); rollback bằng khôi phục bản sao lưu tạo ngay trước khi chạy migration', 1;
");
        }
    }
}
