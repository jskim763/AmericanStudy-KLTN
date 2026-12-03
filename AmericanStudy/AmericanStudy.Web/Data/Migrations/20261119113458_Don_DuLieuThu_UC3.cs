using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AmericanStudy.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class Don_DuLieuThu_UC3 : Migration
    {
        // Số dòng dự kiến – đúng kết quả kiểm kê 3.4.2/3.4.3. Dữ liệu đổi trước khi chạy thì migration dừng.
        private const int SoLop = 3, SoCa = 3, SoBuoi = 45, SoPhanCong = 4;

        // Ảnh chụp SỐ DÒNG ngoài phạm vi xóa. Dùng hai lần (trước và sau khi xóa) để kiểm số dòng không đổi.
        // @lop chứa id của 3 lớp; sau khi xóa, các điều kiện "NOT IN @lop" vẫn trả đúng tập ngoài phạm vi.
        private const string AnhChupNgoaiPhamVi = """
            SELECT N'lop_hoc', COUNT_BIG(*) FROM dbo.lop_hoc WHERE id NOT IN (SELECT id FROM @lop)
            UNION ALL SELECT N'ca_hoc', COUNT_BIG(*) FROM dbo.ca_hoc WHERE lop_hoc_id NOT IN (SELECT id FROM @lop)
            UNION ALL SELECT N'buoi_hoc', COUNT_BIG(*) FROM dbo.buoi_hoc WHERE lop_hoc_id NOT IN (SELECT id FROM @lop)
            UNION ALL SELECT N'phan_cong_giang_day', COUNT_BIG(*) FROM dbo.phan_cong_giang_day WHERE lop_hoc_id NOT IN (SELECT id FROM @lop)
            UNION ALL SELECT N'thanh_vien_lop', COUNT_BIG(*) FROM dbo.thanh_vien_lop
            UNION ALL SELECT N'luot_tham_du', COUNT_BIG(*) FROM dbo.luot_tham_du
            UNION ALL SELECT N'canh_bao', COUNT_BIG(*) FROM dbo.canh_bao
            UNION ALL SELECT N'giang_vien', COUNT_BIG(*) FROM dbo.giang_vien
            UNION ALL SELECT N'lich_ranh_giang_vien', COUNT_BIG(*) FROM dbo.lich_ranh_giang_vien
            UNION ALL SELECT N'hoc_vien', COUNT_BIG(*) FROM dbo.hoc_vien
            UNION ALL SELECT N'lich_ranh_hoc_vien', COUNT_BIG(*) FROM dbo.lich_ranh_hoc_vien
            UNION ALL SELECT N'hop_dong', COUNT_BIG(*) FROM dbo.hop_dong
            UNION ALL SELECT N'so_cai_so_buoi', COUNT_BIG(*) FROM dbo.so_cai_so_buoi
            UNION ALL SELECT N'ket_qua_danh_gia', COUNT_BIG(*) FROM dbo.ket_qua_danh_gia
            UNION ALL SELECT N'nhat_ky_thao_tac', COUNT_BIG(*) FROM dbo.nhat_ky_thao_tac
            UNION ALL SELECT N'chuong_trinh', COUNT_BIG(*) FROM dbo.chuong_trinh
            UNION ALL SELECT N'trinh_do', COUNT_BIG(*) FROM dbo.trinh_do
            UNION ALL SELECT N'bai_hoc', COUNT_BIG(*) FROM dbo.bai_hoc
            UNION ALL SELECT N'hinh_thuc_loai_lop', COUNT_BIG(*) FROM dbo.hinh_thuc_loai_lop
            UNION ALL SELECT N'phong_hoc', COUNT_BIG(*) FROM dbo.phong_hoc
            UNION ALL SELECT N'tham_so', COUNT_BIG(*) FROM dbo.tham_so
            UNION ALL SELECT N'nguoi_dung', COUNT_BIG(*) FROM dbo.nguoi_dung
            """;

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // MỘT lệnh Sql duy nhất: biến bảng @lop, @truoc, @sau chỉ sống trong một batch.
            migrationBuilder.Sql($"""
                SET XACT_ABORT ON;

                -- 0. Xác định 3 lớp thử; khóa các dòng lớp tới hết transaction.
                DECLARE @lop TABLE (id BIGINT PRIMARY KEY);
                INSERT INTO @lop (id)
                SELECT id FROM dbo.lop_hoc WITH (UPDLOCK, HOLDLOCK)
                 WHERE ma_lop IN (N'AS-ADV-001', N'AS-ADV-002', N'AS-BEG-001');

                DECLARE @so_lop INT  = (SELECT COUNT(*) FROM @lop);
                DECLARE @so_ca INT   = (SELECT COUNT(*) FROM dbo.ca_hoc WITH (UPDLOCK, HOLDLOCK) WHERE lop_hoc_id IN (SELECT id FROM @lop));
                DECLARE @so_buoi INT = (SELECT COUNT(*) FROM dbo.buoi_hoc WITH (UPDLOCK, HOLDLOCK) WHERE lop_hoc_id IN (SELECT id FROM @lop));
                DECLARE @so_pc INT   = (SELECT COUNT(*) FROM dbo.phan_cong_giang_day WITH (UPDLOCK, HOLDLOCK) WHERE lop_hoc_id IN (SELECT id FROM @lop));

                -- 1. Kiểm điều kiện đầu vào. Sai bất kỳ điều nào thì dừng, không xóa gì.
                IF @so_lop <> {SoLop}
                    THROW 51201, N'Don_DuLieuThu_UC3: không tìm thấy đúng 3 lớp AS-ADV-001, AS-ADV-002, AS-BEG-001', 1;
                IF @so_ca <> {SoCa}
                    THROW 51202, N'Don_DuLieuThu_UC3: số ca học của 3 lớp khác 3 (dữ liệu đã đổi sau kiểm kê)', 1;
                IF @so_buoi <> {SoBuoi}
                    THROW 51203, N'Don_DuLieuThu_UC3: số buổi học của 3 lớp khác 45 (dữ liệu đã đổi sau kiểm kê)', 1;
                IF @so_pc <> {SoPhanCong}
                    THROW 51204, N'Don_DuLieuThu_UC3: số phân công của 3 lớp khác 4 (dữ liệu đã đổi sau kiểm kê)', 1;

                -- 51216: kiểm TỪNG LỚP đúng số đã kiểm kê (tổng đúng nhưng chia lại giữa các lớp vẫn bị chặn).
                -- Không kiểm loai_buoi/trang_thai: kiểm kê chưa đếm hai cột này; buổi đã chốt đã bị 51208 chặn.
                DECLARE @ky_vong TABLE (ma_lop NVARCHAR(20) PRIMARY KEY, so_ca INT NOT NULL, so_buoi INT NOT NULL, so_pc INT NOT NULL);
                INSERT INTO @ky_vong (ma_lop, so_ca, so_buoi, so_pc)
                VALUES (N'AS-ADV-001', 1, 15, 2), (N'AS-ADV-002', 1, 15, 1), (N'AS-BEG-001', 1, 15, 1);
                IF EXISTS (SELECT 1 FROM @ky_vong k LEFT JOIN dbo.lop_hoc l ON l.ma_lop = k.ma_lop
                            WHERE l.id IS NULL
                               OR (SELECT COUNT(*) FROM dbo.ca_hoc c WHERE c.lop_hoc_id = l.id) <> k.so_ca
                               OR (SELECT COUNT(*) FROM dbo.buoi_hoc b WHERE b.lop_hoc_id = l.id) <> k.so_buoi
                               OR (SELECT COUNT(*) FROM dbo.phan_cong_giang_day p WHERE p.lop_hoc_id = l.id) <> k.so_pc)
                    THROW 51216, N'Don_DuLieuThu_UC3: số ca/buổi/phân công của từng lớp khác số đã kiểm kê', 1;
                IF EXISTS (SELECT 1 FROM dbo.thanh_vien_lop WHERE lop_hoc_id IN (SELECT id FROM @lop))
                    THROW 51205, N'Don_DuLieuThu_UC3: 3 lớp đã có thành viên lớp – không còn là dữ liệu thử đã kiểm kê', 1;
                IF EXISTS (SELECT 1 FROM dbo.luot_tham_du t JOIN dbo.buoi_hoc b ON b.id = t.buoi_hoc_id
                            WHERE b.lop_hoc_id IN (SELECT id FROM @lop))
                    THROW 51206, N'Don_DuLieuThu_UC3: buổi của 3 lớp đã có lượt tham dự', 1;
                IF EXISTS (SELECT 1 FROM dbo.canh_bao c JOIN dbo.buoi_hoc b ON b.id = c.buoi_hoc_id
                            WHERE b.lop_hoc_id IN (SELECT id FROM @lop))
                    THROW 51207, N'Don_DuLieuThu_UC3: buổi của 3 lớp đã sinh cảnh báo', 1;
                IF EXISTS (SELECT 1 FROM dbo.buoi_hoc WHERE lop_hoc_id IN (SELECT id FROM @lop)
                              AND (trang_thai = 'locked' OR thoi_diem_chot IS NOT NULL OR nguoi_chot_id IS NOT NULL))
                    THROW 51208, N'Don_DuLieuThu_UC3: 3 lớp có buổi đã chốt', 1;

                -- 2. Ảnh chụp dữ liệu ngoài phạm vi, trước khi xóa.
                DECLARE @truoc TABLE (bang SYSNAME PRIMARY KEY, so_dong BIGINT NOT NULL);
                INSERT INTO @truoc (bang, so_dong)
                {AnhChupNgoaiPhamVi};

                -- 3. Xóa con trước cha; kiểm số dòng xóa ngay sau mỗi lệnh.
                DECLARE @n INT;

                DELETE FROM dbo.buoi_hoc WHERE lop_hoc_id IN (SELECT id FROM @lop);
                SET @n = @@ROWCOUNT;
                IF @n <> @so_buoi THROW 51209, N'Don_DuLieuThu_UC3: số buổi đã xóa khác số đã kiểm', 1;

                DELETE FROM dbo.phan_cong_giang_day WHERE lop_hoc_id IN (SELECT id FROM @lop);
                SET @n = @@ROWCOUNT;
                IF @n <> @so_pc THROW 51210, N'Don_DuLieuThu_UC3: số phân công đã xóa khác số đã kiểm', 1;

                DELETE FROM dbo.ca_hoc WHERE lop_hoc_id IN (SELECT id FROM @lop);
                SET @n = @@ROWCOUNT;
                IF @n <> @so_ca THROW 51211, N'Don_DuLieuThu_UC3: số ca học đã xóa khác số đã kiểm', 1;

                DELETE FROM dbo.lop_hoc WHERE id IN (SELECT id FROM @lop);
                SET @n = @@ROWCOUNT;
                IF @n <> @so_lop THROW 51212, N'Don_DuLieuThu_UC3: số lớp đã xóa khác số đã kiểm', 1;

                -- 4. Kiểm sau khi xóa: không còn dòng nào của 3 lớp …
                IF EXISTS (SELECT 1 FROM dbo.lop_hoc WHERE ma_lop IN (N'AS-ADV-001', N'AS-ADV-002', N'AS-BEG-001'))
                    THROW 51213, N'Don_DuLieuThu_UC3: còn lớp thử sau khi xóa', 1;
                IF EXISTS (SELECT 1 FROM dbo.ca_hoc WHERE lop_hoc_id IN (SELECT id FROM @lop))
                   OR EXISTS (SELECT 1 FROM dbo.buoi_hoc WHERE lop_hoc_id IN (SELECT id FROM @lop))
                   OR EXISTS (SELECT 1 FROM dbo.phan_cong_giang_day WHERE lop_hoc_id IN (SELECT id FROM @lop))
                   OR EXISTS (SELECT 1 FROM dbo.thanh_vien_lop WHERE lop_hoc_id IN (SELECT id FROM @lop))
                    THROW 51214, N'Don_DuLieuThu_UC3: còn dữ liệu phụ thuộc của lớp thử sau khi xóa', 1;

                -- … và dữ liệu ngoài phạm vi không đổi.
                DECLARE @sau TABLE (bang SYSNAME PRIMARY KEY, so_dong BIGINT NOT NULL);
                INSERT INTO @sau (bang, so_dong)
                {AnhChupNgoaiPhamVi};
                IF EXISTS (SELECT 1 FROM @truoc t FULL JOIN @sau s ON s.bang = t.bang
                            WHERE t.bang IS NULL OR s.bang IS NULL OR t.so_dong <> s.so_dong)
                    THROW 51215, N'Don_DuLieuThu_UC3: số dòng ngoài phạm vi bị thay đổi', 1;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Không khôi phục được an toàn các dòng đã xóa (id IDENTITY, ngày giờ, liên kết GV…).
            // Rollback thật = khôi phục bản sao lưu đã kiểm chứng tạo ngay trước khi chạy migration này.
            migrationBuilder.Sql("""
                THROW 51299, N'Don_DuLieuThu_UC3 không có Down(): migration này xóa dữ liệu thử và không khôi phục được. Hãy khôi phục bản sao lưu tạo trước khi chạy.', 1;
                """);
        }
    }
}