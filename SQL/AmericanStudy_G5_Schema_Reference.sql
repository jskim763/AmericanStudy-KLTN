-- AMERICAN STUDY - G5 FINAL
-- Phu luc: ma SQL tham chieu cau truc co so du lieu (schema only).
-- Nguon: Create_Database_American_Study.sql, xuat tu SSMS ngay 29/11/2026.
-- Da bo phan CREATE/ALTER DATABASE, USE va duong dan MDF/LDF rieng cua may.
-- Giu nguyen cac dinh nghia bang, ham, chi muc, rang buoc va trigger.
-- CHI DE DOC/DOI CHIEU. KHONG CHAY TREN CO SO DU LIEU DANG SU DUNG.
-- Khong chua du lieu demo. Khong thay the backup/migration khi cai dat.

/****** Object:  Table [dbo].[lop_hoc]    Script Date: 29/11/2026 7:39:05 SA ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[lop_hoc](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[ma_lop] [nvarchar](20) NOT NULL,
	[trinh_do_id] [bigint] NOT NULL,
	[hinh_thuc_loai_lop_id] [bigint] NOT NULL,
	[ngay_bat_dau] [date] NOT NULL,
	[trang_thai] [varchar](10) NOT NULL,
	[ngay_xac_nhan_len_trinh_do] [date] NULL,
	[deleted_at] [datetime2](0) NULL,
	[created_at] [datetime2](0) NULL,
	[updated_at] [datetime2](0) NULL,
 CONSTRAINT [pk_lop_hoc] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[hop_dong]    Script Date: 29/11/2026 7:39:05 SA ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[hop_dong](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[ma_hop_dong] [nvarchar](30) NOT NULL,
	[hoc_vien_id] [bigint] NOT NULL,
	[hinh_thuc_loai_lop_id] [bigint] NOT NULL,
	[ngay_bat_dau] [date] NOT NULL,
	[ngay_ket_thuc] [date] NULL,
	[deleted_at] [datetime2](0) NULL,
	[created_at] [datetime2](0) NULL,
	[updated_at] [datetime2](0) NULL,
	[chuong_trinh_id] [bigint] NOT NULL,
 CONSTRAINT [pk_hop_dong] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[buoi_hoc]    Script Date: 29/11/2026 7:39:05 SA ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[buoi_hoc](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[bai_hoc_id] [bigint] NULL,
	[phong_hoc_id] [bigint] NULL,
	[gv_day_thay_id] [bigint] NULL,
	[ta_day_thay_id] [bigint] NULL,
	[nguoi_chot_id] [bigint] NULL,
	[ngay] [date] NOT NULL,
	[gio_bat_dau] [time](0) NOT NULL,
	[gio_ket_thuc] [time](0) NOT NULL,
	[loai_buoi] [varchar](10) NOT NULL,
	[trang_thai] [varchar](10) NOT NULL,
	[ly_do_huy] [nvarchar](255) NULL,
	[hoc_online_thay] [bit] NOT NULL,
	[ghi_chu] [nvarchar](500) NULL,
	[thoi_diem_chot] [datetime2](0) NULL,
	[created_at] [datetime2](0) NULL,
	[updated_at] [datetime2](0) NULL,
	[ca_hoc_id] [bigint] NOT NULL,
 CONSTRAINT [pk_buoi_hoc] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[ca_hoc]    Script Date: 29/11/2026 7:39:05 SA ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[ca_hoc](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[lop_hoc_id] [bigint] NOT NULL,
	[thu] [tinyint] NOT NULL,
	[gio_bat_dau] [time](0) NOT NULL,
	[gio_ket_thuc] [time](0) NOT NULL,
	[created_at] [datetime2](0) NULL,
	[updated_at] [datetime2](0) NULL,
	[ky_nang_id] [bigint] NOT NULL,
 CONSTRAINT [pk_ca_hoc] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[thanh_vien_lop]    Script Date: 29/11/2026 7:39:05 SA ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[thanh_vien_lop](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[hoc_vien_id] [bigint] NOT NULL,
	[lop_hoc_id] [bigint] NOT NULL,
	[ngay_vao] [date] NOT NULL,
	[ngay_ra] [date] NULL,
	[created_at] [datetime2](0) NULL,
	[updated_at] [datetime2](0) NULL,
 CONSTRAINT [pk_thanh_vien_lop] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[hinh_thuc_loai_lop]    Script Date: 29/11/2026 7:39:05 SA ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[hinh_thuc_loai_lop](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[hinh_thuc] [varchar](10) NOT NULL,
	[loai_lop] [varchar](12) NOT NULL,
	[suc_chua] [tinyint] NOT NULL,
	[created_at] [datetime2](0) NULL,
	[updated_at] [datetime2](0) NULL,
 CONSTRAINT [pk_hinh_thuc_loai_lop] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[luot_tham_du]    Script Date: 29/11/2026 7:39:05 SA ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[luot_tham_du](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[hoc_vien_id] [bigint] NOT NULL,
	[buoi_hoc_id] [bigint] NOT NULL,
	[bai_hoc_muc_tieu_id] [bigint] NULL,
	[loai] [varchar](10) NOT NULL,
	[co_mat] [bit] NULL,
	[nhan_xet] [nvarchar](1000) NULL,
	[diem_lam_bai] [decimal](5, 2) NULL,
	[deleted_at] [datetime2](0) NULL,
	[created_at] [datetime2](0) NULL,
	[updated_at] [datetime2](0) NULL,
 CONSTRAINT [pk_luot_tham_du] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[trinh_do]    Script Date: 29/11/2026 7:39:05 SA ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[trinh_do](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[ten_trinh_do] [nvarchar](50) NOT NULL,
	[thu_tu] [tinyint] NOT NULL,
	[so_buoi_chuan] [tinyint] NOT NULL,
	[la_trinh_do_cuoi] [bit] NOT NULL,
	[created_at] [datetime2](0) NULL,
	[updated_at] [datetime2](0) NULL,
	[chuong_trinh_id] [bigint] NOT NULL,
 CONSTRAINT [pk_trinh_do] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[hoc_vien]    Script Date: 29/11/2026 7:39:05 SA ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[hoc_vien](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[ma_hoc_vien] [nvarchar](20) NOT NULL,
	[ho_ten] [nvarchar](100) NOT NULL,
	[ngay_sinh] [date] NULL,
	[gioi_tinh] [varchar](6) NULL,
	[so_dien_thoai] [varchar](15) NOT NULL,
	[email] [nvarchar](100) NOT NULL,
	[ho_ten_phu_huynh] [nvarchar](100) NULL,
	[sdt_phu_huynh] [varchar](15) NULL,
	[trang_thai] [varchar](10) NOT NULL,
	[ngay_nghi_han] [date] NULL,
	[nguoi_phu_trach_id] [bigint] NOT NULL,
	[tai_khoan_id] [bigint] NULL,
	[trinh_do_id] [bigint] NULL,
	[deleted_at] [datetime2](0) NULL,
	[created_at] [datetime2](0) NULL,
	[updated_at] [datetime2](0) NULL,
 CONSTRAINT [pk_hoc_vien] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  UserDefinedFunction [dbo].[fn_hoc_vien_hop_le_cua_buoi]    Script Date: 29/11/2026 7:39:05 SA ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE   FUNCTION [dbo].[fn_hoc_vien_hop_le_cua_buoi] (@buoi_hoc_id BIGINT)
RETURNS TABLE
AS
RETURN (
    SELECT l.hoc_vien_id, l.loai
      FROM dbo.luot_tham_du l
      JOIN dbo.buoi_hoc b ON b.id = l.buoi_hoc_id
     WHERE l.buoi_hoc_id = @buoi_hoc_id AND b.trang_thai = 'locked'
       AND l.deleted_at IS NULL AND l.co_mat IS NOT NULL
    UNION
    SELECT tv.hoc_vien_id, CAST('main' AS VARCHAR(10)) AS loai
      FROM dbo.buoi_hoc b
      JOIN dbo.ca_hoc c ON c.id = b.ca_hoc_id                          -- bản 5: lớp của buổi qua ca gốc
      JOIN dbo.thanh_vien_lop tv ON tv.lop_hoc_id = c.lop_hoc_id
           AND tv.ngay_vao <= b.ngay AND (tv.ngay_ra IS NULL OR b.ngay < tv.ngay_ra)
      JOIN dbo.hoc_vien hv ON hv.id = tv.hoc_vien_id AND hv.deleted_at IS NULL AND hv.trang_thai = 'studying'
     WHERE b.id = @buoi_hoc_id AND b.trang_thai = 'pending'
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
    SELECT l.hoc_vien_id, CAST('makeup' AS VARCHAR(10)) AS loai
      FROM dbo.luot_tham_du l
      JOIN dbo.buoi_hoc b ON b.id = l.buoi_hoc_id
      JOIN dbo.ca_hoc c ON c.id = b.ca_hoc_id
      JOIN dbo.hoc_vien hv ON hv.id = l.hoc_vien_id AND hv.deleted_at IS NULL AND hv.trang_thai = 'studying'
     WHERE l.buoi_hoc_id = @buoi_hoc_id AND b.trang_thai = 'pending'
       AND l.loai = 'makeup' AND l.deleted_at IS NULL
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
                      AND hdl.loai_lop = 'group'
                      AND lbl.loai_lop = 'group')   -- bản 4.3: lớp đích cũng là lớp nhóm (BR04)
       AND NOT EXISTS (SELECT 1 FROM dbo.thanh_vien_lop tv2
                        WHERE tv2.hoc_vien_id = l.hoc_vien_id AND tv2.lop_hoc_id = c.lop_hoc_id
                          AND tv2.ngay_vao <= b.ngay AND (tv2.ngay_ra IS NULL OR b.ngay < tv2.ngay_ra))
);
GO
/****** Object:  Table [dbo].[__EFMigrationsHistory]    Script Date: 29/11/2026 7:39:05 SA ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[__EFMigrationsHistory](
	[MigrationId] [nvarchar](150) NOT NULL,
	[ProductVersion] [nvarchar](32) NOT NULL,
 CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY CLUSTERED 
(
	[MigrationId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[AspNetRoleClaims]    Script Date: 29/11/2026 7:39:05 SA ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[AspNetRoleClaims](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[RoleId] [bigint] NOT NULL,
	[ClaimType] [nvarchar](max) NULL,
	[ClaimValue] [nvarchar](max) NULL,
 CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
/****** Object:  Table [dbo].[AspNetRoles]    Script Date: 29/11/2026 7:39:05 SA ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[AspNetRoles](
	[Id] [bigint] IDENTITY(1,1) NOT NULL,
	[Name] [nvarchar](256) NULL,
	[NormalizedName] [nvarchar](256) NULL,
	[ConcurrencyStamp] [nvarchar](max) NULL,
 CONSTRAINT [PK_AspNetRoles] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
/****** Object:  Table [dbo].[AspNetUserClaims]    Script Date: 29/11/2026 7:39:05 SA ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[AspNetUserClaims](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[UserId] [bigint] NOT NULL,
	[ClaimType] [nvarchar](max) NULL,
	[ClaimValue] [nvarchar](max) NULL,
 CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
/****** Object:  Table [dbo].[AspNetUserLogins]    Script Date: 29/11/2026 7:39:05 SA ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[AspNetUserLogins](
	[LoginProvider] [nvarchar](128) NOT NULL,
	[ProviderKey] [nvarchar](128) NOT NULL,
	[ProviderDisplayName] [nvarchar](max) NULL,
	[UserId] [bigint] NOT NULL,
 CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY CLUSTERED 
(
	[LoginProvider] ASC,
	[ProviderKey] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
/****** Object:  Table [dbo].[AspNetUserRoles]    Script Date: 29/11/2026 7:39:05 SA ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[AspNetUserRoles](
	[UserId] [bigint] NOT NULL,
	[RoleId] [bigint] NOT NULL,
 CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY CLUSTERED 
(
	[UserId] ASC,
	[RoleId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[AspNetUserTokens]    Script Date: 29/11/2026 7:39:05 SA ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[AspNetUserTokens](
	[UserId] [bigint] NOT NULL,
	[LoginProvider] [nvarchar](128) NOT NULL,
	[Name] [nvarchar](128) NOT NULL,
	[Value] [nvarchar](max) NULL,
 CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY CLUSTERED 
(
	[UserId] ASC,
	[LoginProvider] ASC,
	[Name] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
/****** Object:  Table [dbo].[bai_hoc]    Script Date: 29/11/2026 7:39:05 SA ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[bai_hoc](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[trinh_do_id] [bigint] NOT NULL,
	[so_thu_tu] [tinyint] NOT NULL,
	[ten_bai] [nvarchar](200) NOT NULL,
	[noi_dung_chuan] [nvarchar](max) NULL,
	[deleted_at] [datetime2](0) NULL,
	[created_at] [datetime2](0) NULL,
	[updated_at] [datetime2](0) NULL,
	[ky_nang_id] [bigint] NOT NULL,
 CONSTRAINT [pk_bai_hoc] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
/****** Object:  Table [dbo].[canh_bao]    Script Date: 29/11/2026 7:39:05 SA ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[canh_bao](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[hoc_vien_id] [bigint] NOT NULL,
	[buoi_hoc_id] [bigint] NOT NULL,
	[nguoi_xu_ly_id] [bigint] NULL,
	[loai] [varchar](12) NOT NULL,
	[trang_thai] [varchar](12) NOT NULL,
	[thoi_diem_tao] [datetime2](0) NOT NULL,
	[thoi_diem_xu_ly] [datetime2](0) NULL,
	[created_at] [datetime2](0) NULL,
	[updated_at] [datetime2](0) NULL,
 CONSTRAINT [pk_canh_bao] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[chi_tiet_ket_qua_danh_gia]    Script Date: 29/11/2026 7:39:05 SA ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[chi_tiet_ket_qua_danh_gia](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[ket_qua_danh_gia_id] [bigint] NOT NULL,
	[thanh_phan_danh_gia_id] [bigint] NOT NULL,
	[diem] [decimal](6, 2) NOT NULL,
	[diem_toi_da] [decimal](6, 2) NOT NULL,
 CONSTRAINT [pk_chi_tiet_ket_qua_danh_gia] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[chuong_trinh]    Script Date: 29/11/2026 7:39:05 SA ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[chuong_trinh](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[ma_chuong_trinh] [varchar](20) NOT NULL,
	[ten_chuong_trinh] [nvarchar](100) NOT NULL,
	[created_at] [datetime2](0) NULL,
	[updated_at] [datetime2](0) NULL,
 CONSTRAINT [pk_chuong_trinh] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[giang_vien]    Script Date: 29/11/2026 7:39:05 SA ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[giang_vien](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[ho_ten] [nvarchar](100) NOT NULL,
	[so_dien_thoai] [varchar](15) NOT NULL,
	[email] [nvarchar](100) NOT NULL,
	[loai] [varchar](10) NOT NULL,
	[link_online] [nvarchar](255) NULL,
	[ngay_ngung_day] [date] NULL,
	[tai_khoan_id] [bigint] NULL,
	[deleted_at] [datetime2](0) NULL,
	[created_at] [datetime2](0) NULL,
	[updated_at] [datetime2](0) NULL,
	[ky_nang_id] [bigint] NULL,
 CONSTRAINT [pk_giang_vien] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[ket_qua_danh_gia]    Script Date: 29/11/2026 7:39:05 SA ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[ket_qua_danh_gia](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[hoc_vien_id] [bigint] NOT NULL,
	[trinh_do_id] [bigint] NOT NULL,
	[nguoi_ghi_id] [bigint] NOT NULL,
	[loai] [varchar](10) NOT NULL,
	[ngay_danh_gia] [date] NOT NULL,
	[diem] [decimal](6, 2) NOT NULL,
	[diem_toi_da] [decimal](6, 2) NOT NULL,
	[nhan_xet] [nvarchar](500) NULL,
	[created_at] [datetime2](0) NULL,
	[updated_at] [datetime2](0) NULL,
 CONSTRAINT [pk_ket_qua_danh_gia] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[ky_nang]    Script Date: 29/11/2026 7:39:05 SA ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[ky_nang](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[chuong_trinh_id] [bigint] NOT NULL,
	[ma_ky_nang] [varchar](20) NOT NULL,
	[ten_ky_nang] [nvarchar](100) NOT NULL,
	[thu_tu] [tinyint] NOT NULL,
	[created_at] [datetime2](0) NULL,
	[updated_at] [datetime2](0) NULL,
 CONSTRAINT [pk_ky_nang] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[lich_ranh_giang_vien]    Script Date: 29/11/2026 7:39:05 SA ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[lich_ranh_giang_vien](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[giang_vien_id] [bigint] NOT NULL,
	[thu] [tinyint] NOT NULL,
	[gio_bat_dau] [time](0) NOT NULL,
	[gio_ket_thuc] [time](0) NOT NULL,
	[created_at] [datetime2](0) NULL,
	[updated_at] [datetime2](0) NULL,
 CONSTRAINT [pk_lich_ranh_giang_vien] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[lich_ranh_hoc_vien]    Script Date: 29/11/2026 7:39:05 SA ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[lich_ranh_hoc_vien](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[hoc_vien_id] [bigint] NOT NULL,
	[thu] [tinyint] NOT NULL,
	[gio_bat_dau] [time](0) NOT NULL,
	[gio_ket_thuc] [time](0) NOT NULL,
	[created_at] [datetime2](0) NULL,
	[updated_at] [datetime2](0) NULL,
 CONSTRAINT [pk_lich_ranh_hoc_vien] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[nguoi_dung]    Script Date: 29/11/2026 7:39:05 SA ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[nguoi_dung](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[trang_thai] [varchar](10) NOT NULL,
	[created_at] [datetime2](0) NULL,
	[updated_at] [datetime2](0) NULL,
	[ten_dang_nhap] [nvarchar](50) NOT NULL,
	[normalized_user_name] [nvarchar](50) NULL,
	[email] [nvarchar](256) NULL,
	[normalized_email] [nvarchar](256) NULL,
	[email_confirmed] [bit] NOT NULL,
	[mat_khau] [nvarchar](255) NOT NULL,
	[security_stamp] [nvarchar](max) NULL,
	[concurrency_stamp] [nvarchar](max) NULL,
	[phone_number] [varchar](20) NULL,
	[phone_number_confirmed] [bit] NOT NULL,
	[two_factor_enabled] [bit] NOT NULL,
	[lockout_end] [datetimeoffset](0) NULL,
	[lockout_enabled] [bit] NOT NULL,
	[access_failed_count] [int] NOT NULL,
 CONSTRAINT [pk_nguoi_dung] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
/****** Object:  Table [dbo].[nhat_ky_thao_tac]    Script Date: 29/11/2026 7:39:05 SA ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[nhat_ky_thao_tac](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[nguoi_thuc_hien_id] [bigint] NOT NULL,
	[hanh_dong] [nvarchar](100) NOT NULL,
	[doi_tuong] [varchar](50) NOT NULL,
	[ma_doi_tuong] [nvarchar](64) NOT NULL,
	[thoi_diem] [datetime2](0) NOT NULL,
	[chi_tiet] [nvarchar](max) NULL,
 CONSTRAINT [pk_nhat_ky_thao_tac] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
/****** Object:  Table [dbo].[phan_cong_giang_day]    Script Date: 29/11/2026 7:39:05 SA ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[phan_cong_giang_day](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[lop_hoc_id] [bigint] NOT NULL,
	[giang_vien_id] [bigint] NOT NULL,
	[vai_tro] [varchar](10) NOT NULL,
	[ngay_bat_dau] [date] NOT NULL,
	[ngay_ket_thuc] [date] NULL,
	[created_at] [datetime2](0) NULL,
	[updated_at] [datetime2](0) NULL,
	[ky_nang_id] [bigint] NOT NULL,
 CONSTRAINT [pk_phan_cong_giang_day] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[phong_hoc]    Script Date: 29/11/2026 7:39:05 SA ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[phong_hoc](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[ma_phong] [nvarchar](20) NOT NULL,
	[ten_phong] [nvarchar](100) NOT NULL,
	[suc_chua] [smallint] NOT NULL,
	[trang_thai] [varchar](10) NOT NULL,
	[deleted_at] [datetime2](0) NULL,
	[created_at] [datetime2](0) NULL,
	[updated_at] [datetime2](0) NULL,
 CONSTRAINT [pk_phong_hoc] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[so_cai_so_buoi]    Script Date: 29/11/2026 7:39:05 SA ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[so_cai_so_buoi](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[hop_dong_id] [bigint] NOT NULL,
	[nguoi_ghi_id] [bigint] NOT NULL,
	[loai_dong] [varchar](10) NOT NULL,
	[so_buoi] [smallint] NOT NULL,
	[ngay_ghi] [date] NOT NULL,
	[ghi_chu] [nvarchar](500) NULL,
	[created_at] [datetime2](0) NULL,
	[updated_at] [datetime2](0) NULL,
 CONSTRAINT [pk_so_cai_so_buoi] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[tham_so]    Script Date: 29/11/2026 7:39:05 SA ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[tham_so](
	[khoa] [varchar](50) NOT NULL,
	[gia_tri] [nvarchar](100) NOT NULL,
 CONSTRAINT [pk_tham_so] PRIMARY KEY CLUSTERED 
(
	[khoa] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[thanh_phan_danh_gia]    Script Date: 29/11/2026 7:39:05 SA ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[thanh_phan_danh_gia](
	[id] [bigint] IDENTITY(1,1) NOT NULL,
	[chuong_trinh_id] [bigint] NOT NULL,
	[ma_thanh_phan] [varchar](20) NOT NULL,
	[ten_thanh_phan] [nvarchar](100) NOT NULL,
	[thu_tu] [tinyint] NOT NULL,
 CONSTRAINT [pk_thanh_phan_danh_gia] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Index [IX_AspNetRoleClaims_RoleId]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE NONCLUSTERED INDEX [IX_AspNetRoleClaims_RoleId] ON [dbo].[AspNetRoleClaims]
(
	[RoleId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [RoleNameIndex]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE UNIQUE NONCLUSTERED INDEX [RoleNameIndex] ON [dbo].[AspNetRoles]
(
	[NormalizedName] ASC
)
WHERE ([NormalizedName] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_AspNetUserClaims_UserId]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE NONCLUSTERED INDEX [IX_AspNetUserClaims_UserId] ON [dbo].[AspNetUserClaims]
(
	[UserId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_AspNetUserLogins_UserId]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE NONCLUSTERED INDEX [IX_AspNetUserLogins_UserId] ON [dbo].[AspNetUserLogins]
(
	[UserId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_AspNetUserRoles_RoleId]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE NONCLUSTERED INDEX [IX_AspNetUserRoles_RoleId] ON [dbo].[AspNetUserRoles]
(
	[RoleId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [uq_AspNetUserRoles_UserId]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE UNIQUE NONCLUSTERED INDEX [uq_AspNetUserRoles_UserId] ON [dbo].[AspNetUserRoles]
(
	[UserId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [ix_bai_hoc_ky_nang_id]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE NONCLUSTERED INDEX [ix_bai_hoc_ky_nang_id] ON [dbo].[bai_hoc]
(
	[ky_nang_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [ix_bai_hoc_trinh_do_id]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE NONCLUSTERED INDEX [ix_bai_hoc_trinh_do_id] ON [dbo].[bai_hoc]
(
	[trinh_do_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [uqf_bai_hoc_trinh_do_id_ky_nang_id_so_thu_tu]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE UNIQUE NONCLUSTERED INDEX [uqf_bai_hoc_trinh_do_id_ky_nang_id_so_thu_tu] ON [dbo].[bai_hoc]
(
	[trinh_do_id] ASC,
	[ky_nang_id] ASC,
	[so_thu_tu] ASC
)
WHERE ([deleted_at] IS NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [ix_buoi_hoc_bai_hoc_id]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE NONCLUSTERED INDEX [ix_buoi_hoc_bai_hoc_id] ON [dbo].[buoi_hoc]
(
	[bai_hoc_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [ix_buoi_hoc_ca_hoc_id_ngay]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE NONCLUSTERED INDEX [ix_buoi_hoc_ca_hoc_id_ngay] ON [dbo].[buoi_hoc]
(
	[ca_hoc_id] ASC,
	[ngay] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [ix_buoi_hoc_gv_day_thay_id]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE NONCLUSTERED INDEX [ix_buoi_hoc_gv_day_thay_id] ON [dbo].[buoi_hoc]
(
	[gv_day_thay_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [ix_buoi_hoc_nguoi_chot_id]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE NONCLUSTERED INDEX [ix_buoi_hoc_nguoi_chot_id] ON [dbo].[buoi_hoc]
(
	[nguoi_chot_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [ix_buoi_hoc_phong_hoc_id]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE NONCLUSTERED INDEX [ix_buoi_hoc_phong_hoc_id] ON [dbo].[buoi_hoc]
(
	[phong_hoc_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [ix_buoi_hoc_ta_day_thay_id]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE NONCLUSTERED INDEX [ix_buoi_hoc_ta_day_thay_id] ON [dbo].[buoi_hoc]
(
	[ta_day_thay_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [ix_ca_hoc_ky_nang_id]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE NONCLUSTERED INDEX [ix_ca_hoc_ky_nang_id] ON [dbo].[ca_hoc]
(
	[ky_nang_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [uq_ca_hoc_lop_hoc_id_ky_nang_id]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE UNIQUE NONCLUSTERED INDEX [uq_ca_hoc_lop_hoc_id_ky_nang_id] ON [dbo].[ca_hoc]
(
	[lop_hoc_id] ASC,
	[ky_nang_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [uq_ca_hoc_lop_hoc_id_thu_gio_bat_dau]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE UNIQUE NONCLUSTERED INDEX [uq_ca_hoc_lop_hoc_id_thu_gio_bat_dau] ON [dbo].[ca_hoc]
(
	[lop_hoc_id] ASC,
	[thu] ASC,
	[gio_bat_dau] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [ix_canh_bao_buoi_hoc_id]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE NONCLUSTERED INDEX [ix_canh_bao_buoi_hoc_id] ON [dbo].[canh_bao]
(
	[buoi_hoc_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [ix_canh_bao_hoc_vien_id]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE NONCLUSTERED INDEX [ix_canh_bao_hoc_vien_id] ON [dbo].[canh_bao]
(
	[hoc_vien_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [ix_canh_bao_nguoi_xu_ly_id]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE NONCLUSTERED INDEX [ix_canh_bao_nguoi_xu_ly_id] ON [dbo].[canh_bao]
(
	[nguoi_xu_ly_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [ix_chi_tiet_ket_qua_danh_gia_thanh_phan_danh_gia_id]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE NONCLUSTERED INDEX [ix_chi_tiet_ket_qua_danh_gia_thanh_phan_danh_gia_id] ON [dbo].[chi_tiet_ket_qua_danh_gia]
(
	[thanh_phan_danh_gia_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [uq_chi_tiet_ket_qua_danh_gia_ket_qua_id_thanh_phan_id]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE UNIQUE NONCLUSTERED INDEX [uq_chi_tiet_ket_qua_danh_gia_ket_qua_id_thanh_phan_id] ON [dbo].[chi_tiet_ket_qua_danh_gia]
(
	[ket_qua_danh_gia_id] ASC,
	[thanh_phan_danh_gia_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [uq_chuong_trinh_ma_chuong_trinh]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE UNIQUE NONCLUSTERED INDEX [uq_chuong_trinh_ma_chuong_trinh] ON [dbo].[chuong_trinh]
(
	[ma_chuong_trinh] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [uq_chuong_trinh_ten_chuong_trinh]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE UNIQUE NONCLUSTERED INDEX [uq_chuong_trinh_ten_chuong_trinh] ON [dbo].[chuong_trinh]
(
	[ten_chuong_trinh] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [ix_giang_vien_ky_nang_id]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE NONCLUSTERED INDEX [ix_giang_vien_ky_nang_id] ON [dbo].[giang_vien]
(
	[ky_nang_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [ix_giang_vien_tai_khoan_id]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE NONCLUSTERED INDEX [ix_giang_vien_tai_khoan_id] ON [dbo].[giang_vien]
(
	[tai_khoan_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [uqf_giang_vien_tai_khoan_id]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE UNIQUE NONCLUSTERED INDEX [uqf_giang_vien_tai_khoan_id] ON [dbo].[giang_vien]
(
	[tai_khoan_id] ASC
)
WHERE ([tai_khoan_id] IS NOT NULL AND [deleted_at] IS NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [uq_hinh_thuc_loai_lop_hinh_thuc_loai_lop]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE UNIQUE NONCLUSTERED INDEX [uq_hinh_thuc_loai_lop_hinh_thuc_loai_lop] ON [dbo].[hinh_thuc_loai_lop]
(
	[hinh_thuc] ASC,
	[loai_lop] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [ix_hoc_vien_nguoi_phu_trach_id]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE NONCLUSTERED INDEX [ix_hoc_vien_nguoi_phu_trach_id] ON [dbo].[hoc_vien]
(
	[nguoi_phu_trach_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [ix_hoc_vien_tai_khoan_id]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE NONCLUSTERED INDEX [ix_hoc_vien_tai_khoan_id] ON [dbo].[hoc_vien]
(
	[tai_khoan_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [ix_hoc_vien_trinh_do_id]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE NONCLUSTERED INDEX [ix_hoc_vien_trinh_do_id] ON [dbo].[hoc_vien]
(
	[trinh_do_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [uq_hoc_vien_ma_hoc_vien]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE UNIQUE NONCLUSTERED INDEX [uq_hoc_vien_ma_hoc_vien] ON [dbo].[hoc_vien]
(
	[ma_hoc_vien] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [uqf_hoc_vien_tai_khoan_id]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE UNIQUE NONCLUSTERED INDEX [uqf_hoc_vien_tai_khoan_id] ON [dbo].[hoc_vien]
(
	[tai_khoan_id] ASC
)
WHERE ([tai_khoan_id] IS NOT NULL AND [deleted_at] IS NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [ix_hop_dong_chuong_trinh_id]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE NONCLUSTERED INDEX [ix_hop_dong_chuong_trinh_id] ON [dbo].[hop_dong]
(
	[chuong_trinh_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [ix_hop_dong_hinh_thuc_loai_lop_id]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE NONCLUSTERED INDEX [ix_hop_dong_hinh_thuc_loai_lop_id] ON [dbo].[hop_dong]
(
	[hinh_thuc_loai_lop_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [ix_hop_dong_hoc_vien_id]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE NONCLUSTERED INDEX [ix_hop_dong_hoc_vien_id] ON [dbo].[hop_dong]
(
	[hoc_vien_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [uq_hop_dong_ma_hop_dong]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE UNIQUE NONCLUSTERED INDEX [uq_hop_dong_ma_hop_dong] ON [dbo].[hop_dong]
(
	[ma_hop_dong] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [uqf_hop_dong_hoc_vien_id]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE UNIQUE NONCLUSTERED INDEX [uqf_hop_dong_hoc_vien_id] ON [dbo].[hop_dong]
(
	[hoc_vien_id] ASC
)
WHERE ([ngay_ket_thuc] IS NULL AND [deleted_at] IS NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [ix_ket_qua_danh_gia_hoc_vien_id]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE NONCLUSTERED INDEX [ix_ket_qua_danh_gia_hoc_vien_id] ON [dbo].[ket_qua_danh_gia]
(
	[hoc_vien_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [ix_ket_qua_danh_gia_nguoi_ghi_id]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE NONCLUSTERED INDEX [ix_ket_qua_danh_gia_nguoi_ghi_id] ON [dbo].[ket_qua_danh_gia]
(
	[nguoi_ghi_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [ix_ket_qua_danh_gia_trinh_do_id]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE NONCLUSTERED INDEX [ix_ket_qua_danh_gia_trinh_do_id] ON [dbo].[ket_qua_danh_gia]
(
	[trinh_do_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [uq_ky_nang_chuong_trinh_id_ma_ky_nang]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE UNIQUE NONCLUSTERED INDEX [uq_ky_nang_chuong_trinh_id_ma_ky_nang] ON [dbo].[ky_nang]
(
	[chuong_trinh_id] ASC,
	[ma_ky_nang] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [uq_ky_nang_chuong_trinh_id_ten_ky_nang]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE UNIQUE NONCLUSTERED INDEX [uq_ky_nang_chuong_trinh_id_ten_ky_nang] ON [dbo].[ky_nang]
(
	[chuong_trinh_id] ASC,
	[ten_ky_nang] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [uq_lich_ranh_giang_vien_giang_vien_id_thu_gio_bat_dau]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE UNIQUE NONCLUSTERED INDEX [uq_lich_ranh_giang_vien_giang_vien_id_thu_gio_bat_dau] ON [dbo].[lich_ranh_giang_vien]
(
	[giang_vien_id] ASC,
	[thu] ASC,
	[gio_bat_dau] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [uq_lich_ranh_hoc_vien_hoc_vien_id_thu_gio_bat_dau]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE UNIQUE NONCLUSTERED INDEX [uq_lich_ranh_hoc_vien_hoc_vien_id_thu_gio_bat_dau] ON [dbo].[lich_ranh_hoc_vien]
(
	[hoc_vien_id] ASC,
	[thu] ASC,
	[gio_bat_dau] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [ix_lop_hoc_hinh_thuc_loai_lop_id]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE NONCLUSTERED INDEX [ix_lop_hoc_hinh_thuc_loai_lop_id] ON [dbo].[lop_hoc]
(
	[hinh_thuc_loai_lop_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [ix_lop_hoc_trinh_do_id]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE NONCLUSTERED INDEX [ix_lop_hoc_trinh_do_id] ON [dbo].[lop_hoc]
(
	[trinh_do_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [uq_lop_hoc_ma_lop]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE UNIQUE NONCLUSTERED INDEX [uq_lop_hoc_ma_lop] ON [dbo].[lop_hoc]
(
	[ma_lop] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [ix_luot_tham_du_bai_hoc_muc_tieu_id]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE NONCLUSTERED INDEX [ix_luot_tham_du_bai_hoc_muc_tieu_id] ON [dbo].[luot_tham_du]
(
	[bai_hoc_muc_tieu_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [ix_luot_tham_du_buoi_hoc_id]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE NONCLUSTERED INDEX [ix_luot_tham_du_buoi_hoc_id] ON [dbo].[luot_tham_du]
(
	[buoi_hoc_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [ix_luot_tham_du_hoc_vien_id]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE NONCLUSTERED INDEX [ix_luot_tham_du_hoc_vien_id] ON [dbo].[luot_tham_du]
(
	[hoc_vien_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [uqf_luot_tham_du_hoc_vien_id_buoi_hoc_id]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE UNIQUE NONCLUSTERED INDEX [uqf_luot_tham_du_hoc_vien_id_buoi_hoc_id] ON [dbo].[luot_tham_du]
(
	[hoc_vien_id] ASC,
	[buoi_hoc_id] ASC
)
WHERE ([deleted_at] IS NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [EmailIndex]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE NONCLUSTERED INDEX [EmailIndex] ON [dbo].[nguoi_dung]
(
	[normalized_email] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [uq_nguoi_dung_ten_dang_nhap]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE UNIQUE NONCLUSTERED INDEX [uq_nguoi_dung_ten_dang_nhap] ON [dbo].[nguoi_dung]
(
	[ten_dang_nhap] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [uqf_nguoi_dung_normalized_user_name]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE UNIQUE NONCLUSTERED INDEX [uqf_nguoi_dung_normalized_user_name] ON [dbo].[nguoi_dung]
(
	[normalized_user_name] ASC
)
WHERE ([normalized_user_name] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [ix_nhat_ky_thao_tac_nguoi_thuc_hien_id]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE NONCLUSTERED INDEX [ix_nhat_ky_thao_tac_nguoi_thuc_hien_id] ON [dbo].[nhat_ky_thao_tac]
(
	[nguoi_thuc_hien_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [ix_phan_cong_giang_day_giang_vien_id]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE NONCLUSTERED INDEX [ix_phan_cong_giang_day_giang_vien_id] ON [dbo].[phan_cong_giang_day]
(
	[giang_vien_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [ix_phan_cong_giang_day_ky_nang_id]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE NONCLUSTERED INDEX [ix_phan_cong_giang_day_ky_nang_id] ON [dbo].[phan_cong_giang_day]
(
	[ky_nang_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [ix_phan_cong_giang_day_lop_hoc_id]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE NONCLUSTERED INDEX [ix_phan_cong_giang_day_lop_hoc_id] ON [dbo].[phan_cong_giang_day]
(
	[lop_hoc_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [uqf_phan_cong_giang_day_lop_hoc_id_ky_nang_id_vai_tro]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE UNIQUE NONCLUSTERED INDEX [uqf_phan_cong_giang_day_lop_hoc_id_ky_nang_id_vai_tro] ON [dbo].[phan_cong_giang_day]
(
	[lop_hoc_id] ASC,
	[ky_nang_id] ASC,
	[vai_tro] ASC
)
WHERE ([ngay_ket_thuc] IS NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [uq_phong_hoc_ma_phong]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE UNIQUE NONCLUSTERED INDEX [uq_phong_hoc_ma_phong] ON [dbo].[phong_hoc]
(
	[ma_phong] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [ix_so_cai_so_buoi_hop_dong_id]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE NONCLUSTERED INDEX [ix_so_cai_so_buoi_hop_dong_id] ON [dbo].[so_cai_so_buoi]
(
	[hop_dong_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [ix_so_cai_so_buoi_nguoi_ghi_id]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE NONCLUSTERED INDEX [ix_so_cai_so_buoi_nguoi_ghi_id] ON [dbo].[so_cai_so_buoi]
(
	[nguoi_ghi_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [uq_thanh_phan_danh_gia_chuong_trinh_id_ma_thanh_phan]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE UNIQUE NONCLUSTERED INDEX [uq_thanh_phan_danh_gia_chuong_trinh_id_ma_thanh_phan] ON [dbo].[thanh_phan_danh_gia]
(
	[chuong_trinh_id] ASC,
	[ma_thanh_phan] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [uq_thanh_phan_danh_gia_chuong_trinh_id_ten_thanh_phan]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE UNIQUE NONCLUSTERED INDEX [uq_thanh_phan_danh_gia_chuong_trinh_id_ten_thanh_phan] ON [dbo].[thanh_phan_danh_gia]
(
	[chuong_trinh_id] ASC,
	[ten_thanh_phan] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [uq_thanh_phan_danh_gia_chuong_trinh_id_thu_tu]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE UNIQUE NONCLUSTERED INDEX [uq_thanh_phan_danh_gia_chuong_trinh_id_thu_tu] ON [dbo].[thanh_phan_danh_gia]
(
	[chuong_trinh_id] ASC,
	[thu_tu] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [ix_thanh_vien_lop_lop_hoc_id]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE NONCLUSTERED INDEX [ix_thanh_vien_lop_lop_hoc_id] ON [dbo].[thanh_vien_lop]
(
	[lop_hoc_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [uq_thanh_vien_lop_hoc_vien_id_ngay_vao]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE UNIQUE NONCLUSTERED INDEX [uq_thanh_vien_lop_hoc_vien_id_ngay_vao] ON [dbo].[thanh_vien_lop]
(
	[hoc_vien_id] ASC,
	[ngay_vao] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [uqf_thanh_vien_lop_hoc_vien_id]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE UNIQUE NONCLUSTERED INDEX [uqf_thanh_vien_lop_hoc_vien_id] ON [dbo].[thanh_vien_lop]
(
	[hoc_vien_id] ASC
)
WHERE ([ngay_ra] IS NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [ix_trinh_do_chuong_trinh_id]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE NONCLUSTERED INDEX [ix_trinh_do_chuong_trinh_id] ON [dbo].[trinh_do]
(
	[chuong_trinh_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [uq_trinh_do_chuong_trinh_id_ten_trinh_do]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE UNIQUE NONCLUSTERED INDEX [uq_trinh_do_chuong_trinh_id_ten_trinh_do] ON [dbo].[trinh_do]
(
	[chuong_trinh_id] ASC,
	[ten_trinh_do] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [uq_trinh_do_chuong_trinh_id_thu_tu]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE UNIQUE NONCLUSTERED INDEX [uq_trinh_do_chuong_trinh_id_thu_tu] ON [dbo].[trinh_do]
(
	[chuong_trinh_id] ASC,
	[thu_tu] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [uqf_trinh_do_chuong_trinh_id_cuoi]    Script Date: 29/11/2026 7:39:05 SA ******/
CREATE UNIQUE NONCLUSTERED INDEX [uqf_trinh_do_chuong_trinh_id_cuoi] ON [dbo].[trinh_do]
(
	[chuong_trinh_id] ASC
)
WHERE ([la_trinh_do_cuoi]=(1))
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
ALTER TABLE [dbo].[buoi_hoc] ADD  DEFAULT ('pending') FOR [trang_thai]
GO
ALTER TABLE [dbo].[canh_bao] ADD  DEFAULT ('open') FOR [trang_thai]
GO
ALTER TABLE [dbo].[canh_bao] ADD  DEFAULT (sysdatetime()) FOR [thoi_diem_tao]
GO
ALTER TABLE [dbo].[hoc_vien] ADD  DEFAULT ('studying') FOR [trang_thai]
GO
ALTER TABLE [dbo].[lop_hoc] ADD  DEFAULT ('active') FOR [trang_thai]
GO
ALTER TABLE [dbo].[nguoi_dung] ADD  DEFAULT ('active') FOR [trang_thai]
GO
ALTER TABLE [dbo].[nhat_ky_thao_tac] ADD  DEFAULT (sysdatetime()) FOR [thoi_diem]
GO
ALTER TABLE [dbo].[phong_hoc] ADD  DEFAULT ('active') FOR [trang_thai]
GO
ALTER TABLE [dbo].[AspNetRoleClaims]  WITH CHECK ADD  CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY([RoleId])
REFERENCES [dbo].[AspNetRoles] ([Id])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[AspNetRoleClaims] CHECK CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId]
GO
ALTER TABLE [dbo].[AspNetUserClaims]  WITH CHECK ADD  CONSTRAINT [FK_AspNetUserClaims_nguoi_dung_UserId] FOREIGN KEY([UserId])
REFERENCES [dbo].[nguoi_dung] ([id])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[AspNetUserClaims] CHECK CONSTRAINT [FK_AspNetUserClaims_nguoi_dung_UserId]
GO
ALTER TABLE [dbo].[AspNetUserLogins]  WITH CHECK ADD  CONSTRAINT [FK_AspNetUserLogins_nguoi_dung_UserId] FOREIGN KEY([UserId])
REFERENCES [dbo].[nguoi_dung] ([id])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[AspNetUserLogins] CHECK CONSTRAINT [FK_AspNetUserLogins_nguoi_dung_UserId]
GO
ALTER TABLE [dbo].[AspNetUserRoles]  WITH CHECK ADD  CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY([RoleId])
REFERENCES [dbo].[AspNetRoles] ([Id])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[AspNetUserRoles] CHECK CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId]
GO
ALTER TABLE [dbo].[AspNetUserRoles]  WITH CHECK ADD  CONSTRAINT [FK_AspNetUserRoles_nguoi_dung_UserId] FOREIGN KEY([UserId])
REFERENCES [dbo].[nguoi_dung] ([id])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[AspNetUserRoles] CHECK CONSTRAINT [FK_AspNetUserRoles_nguoi_dung_UserId]
GO
ALTER TABLE [dbo].[AspNetUserTokens]  WITH CHECK ADD  CONSTRAINT [FK_AspNetUserTokens_nguoi_dung_UserId] FOREIGN KEY([UserId])
REFERENCES [dbo].[nguoi_dung] ([id])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[AspNetUserTokens] CHECK CONSTRAINT [FK_AspNetUserTokens_nguoi_dung_UserId]
GO
ALTER TABLE [dbo].[bai_hoc]  WITH CHECK ADD  CONSTRAINT [fk_bai_hoc_ky_nang_id] FOREIGN KEY([ky_nang_id])
REFERENCES [dbo].[ky_nang] ([id])
GO
ALTER TABLE [dbo].[bai_hoc] CHECK CONSTRAINT [fk_bai_hoc_ky_nang_id]
GO
ALTER TABLE [dbo].[bai_hoc]  WITH CHECK ADD  CONSTRAINT [fk_bai_hoc_trinh_do_id] FOREIGN KEY([trinh_do_id])
REFERENCES [dbo].[trinh_do] ([id])
GO
ALTER TABLE [dbo].[bai_hoc] CHECK CONSTRAINT [fk_bai_hoc_trinh_do_id]
GO
ALTER TABLE [dbo].[buoi_hoc]  WITH CHECK ADD  CONSTRAINT [fk_buoi_hoc_bai_hoc_id] FOREIGN KEY([bai_hoc_id])
REFERENCES [dbo].[bai_hoc] ([id])
GO
ALTER TABLE [dbo].[buoi_hoc] CHECK CONSTRAINT [fk_buoi_hoc_bai_hoc_id]
GO
ALTER TABLE [dbo].[buoi_hoc]  WITH CHECK ADD  CONSTRAINT [fk_buoi_hoc_ca_hoc_id] FOREIGN KEY([ca_hoc_id])
REFERENCES [dbo].[ca_hoc] ([id])
GO
ALTER TABLE [dbo].[buoi_hoc] CHECK CONSTRAINT [fk_buoi_hoc_ca_hoc_id]
GO
ALTER TABLE [dbo].[buoi_hoc]  WITH CHECK ADD  CONSTRAINT [fk_buoi_hoc_gv_day_thay_id] FOREIGN KEY([gv_day_thay_id])
REFERENCES [dbo].[giang_vien] ([id])
GO
ALTER TABLE [dbo].[buoi_hoc] CHECK CONSTRAINT [fk_buoi_hoc_gv_day_thay_id]
GO
ALTER TABLE [dbo].[buoi_hoc]  WITH CHECK ADD  CONSTRAINT [fk_buoi_hoc_nguoi_chot_id] FOREIGN KEY([nguoi_chot_id])
REFERENCES [dbo].[nguoi_dung] ([id])
GO
ALTER TABLE [dbo].[buoi_hoc] CHECK CONSTRAINT [fk_buoi_hoc_nguoi_chot_id]
GO
ALTER TABLE [dbo].[buoi_hoc]  WITH CHECK ADD  CONSTRAINT [fk_buoi_hoc_phong_hoc_id] FOREIGN KEY([phong_hoc_id])
REFERENCES [dbo].[phong_hoc] ([id])
GO
ALTER TABLE [dbo].[buoi_hoc] CHECK CONSTRAINT [fk_buoi_hoc_phong_hoc_id]
GO
ALTER TABLE [dbo].[buoi_hoc]  WITH CHECK ADD  CONSTRAINT [fk_buoi_hoc_ta_day_thay_id] FOREIGN KEY([ta_day_thay_id])
REFERENCES [dbo].[giang_vien] ([id])
GO
ALTER TABLE [dbo].[buoi_hoc] CHECK CONSTRAINT [fk_buoi_hoc_ta_day_thay_id]
GO
ALTER TABLE [dbo].[ca_hoc]  WITH CHECK ADD  CONSTRAINT [fk_ca_hoc_ky_nang_id] FOREIGN KEY([ky_nang_id])
REFERENCES [dbo].[ky_nang] ([id])
GO
ALTER TABLE [dbo].[ca_hoc] CHECK CONSTRAINT [fk_ca_hoc_ky_nang_id]
GO
ALTER TABLE [dbo].[ca_hoc]  WITH CHECK ADD  CONSTRAINT [fk_ca_hoc_lop_hoc_id] FOREIGN KEY([lop_hoc_id])
REFERENCES [dbo].[lop_hoc] ([id])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[ca_hoc] CHECK CONSTRAINT [fk_ca_hoc_lop_hoc_id]
GO
ALTER TABLE [dbo].[canh_bao]  WITH CHECK ADD  CONSTRAINT [fk_canh_bao_buoi_hoc_id] FOREIGN KEY([buoi_hoc_id])
REFERENCES [dbo].[buoi_hoc] ([id])
GO
ALTER TABLE [dbo].[canh_bao] CHECK CONSTRAINT [fk_canh_bao_buoi_hoc_id]
GO
ALTER TABLE [dbo].[canh_bao]  WITH CHECK ADD  CONSTRAINT [fk_canh_bao_hoc_vien_id] FOREIGN KEY([hoc_vien_id])
REFERENCES [dbo].[hoc_vien] ([id])
GO
ALTER TABLE [dbo].[canh_bao] CHECK CONSTRAINT [fk_canh_bao_hoc_vien_id]
GO
ALTER TABLE [dbo].[canh_bao]  WITH CHECK ADD  CONSTRAINT [fk_canh_bao_nguoi_xu_ly_id] FOREIGN KEY([nguoi_xu_ly_id])
REFERENCES [dbo].[nguoi_dung] ([id])
GO
ALTER TABLE [dbo].[canh_bao] CHECK CONSTRAINT [fk_canh_bao_nguoi_xu_ly_id]
GO
ALTER TABLE [dbo].[chi_tiet_ket_qua_danh_gia]  WITH CHECK ADD  CONSTRAINT [fk_chi_tiet_ket_qua_danh_gia_ket_qua_danh_gia_id] FOREIGN KEY([ket_qua_danh_gia_id])
REFERENCES [dbo].[ket_qua_danh_gia] ([id])
GO
ALTER TABLE [dbo].[chi_tiet_ket_qua_danh_gia] CHECK CONSTRAINT [fk_chi_tiet_ket_qua_danh_gia_ket_qua_danh_gia_id]
GO
ALTER TABLE [dbo].[chi_tiet_ket_qua_danh_gia]  WITH CHECK ADD  CONSTRAINT [fk_chi_tiet_ket_qua_danh_gia_thanh_phan_danh_gia_id] FOREIGN KEY([thanh_phan_danh_gia_id])
REFERENCES [dbo].[thanh_phan_danh_gia] ([id])
GO
ALTER TABLE [dbo].[chi_tiet_ket_qua_danh_gia] CHECK CONSTRAINT [fk_chi_tiet_ket_qua_danh_gia_thanh_phan_danh_gia_id]
GO
ALTER TABLE [dbo].[giang_vien]  WITH CHECK ADD  CONSTRAINT [fk_giang_vien_ky_nang_id] FOREIGN KEY([ky_nang_id])
REFERENCES [dbo].[ky_nang] ([id])
GO
ALTER TABLE [dbo].[giang_vien] CHECK CONSTRAINT [fk_giang_vien_ky_nang_id]
GO
ALTER TABLE [dbo].[giang_vien]  WITH CHECK ADD  CONSTRAINT [fk_giang_vien_tai_khoan_id] FOREIGN KEY([tai_khoan_id])
REFERENCES [dbo].[nguoi_dung] ([id])
GO
ALTER TABLE [dbo].[giang_vien] CHECK CONSTRAINT [fk_giang_vien_tai_khoan_id]
GO
ALTER TABLE [dbo].[hoc_vien]  WITH CHECK ADD  CONSTRAINT [fk_hoc_vien_nguoi_phu_trach_id] FOREIGN KEY([nguoi_phu_trach_id])
REFERENCES [dbo].[nguoi_dung] ([id])
GO
ALTER TABLE [dbo].[hoc_vien] CHECK CONSTRAINT [fk_hoc_vien_nguoi_phu_trach_id]
GO
ALTER TABLE [dbo].[hoc_vien]  WITH CHECK ADD  CONSTRAINT [fk_hoc_vien_tai_khoan_id] FOREIGN KEY([tai_khoan_id])
REFERENCES [dbo].[nguoi_dung] ([id])
GO
ALTER TABLE [dbo].[hoc_vien] CHECK CONSTRAINT [fk_hoc_vien_tai_khoan_id]
GO
ALTER TABLE [dbo].[hoc_vien]  WITH CHECK ADD  CONSTRAINT [fk_hoc_vien_trinh_do_id] FOREIGN KEY([trinh_do_id])
REFERENCES [dbo].[trinh_do] ([id])
GO
ALTER TABLE [dbo].[hoc_vien] CHECK CONSTRAINT [fk_hoc_vien_trinh_do_id]
GO
ALTER TABLE [dbo].[hop_dong]  WITH CHECK ADD  CONSTRAINT [fk_hop_dong_chuong_trinh_id] FOREIGN KEY([chuong_trinh_id])
REFERENCES [dbo].[chuong_trinh] ([id])
GO
ALTER TABLE [dbo].[hop_dong] CHECK CONSTRAINT [fk_hop_dong_chuong_trinh_id]
GO
ALTER TABLE [dbo].[hop_dong]  WITH CHECK ADD  CONSTRAINT [fk_hop_dong_hinh_thuc_loai_lop_id] FOREIGN KEY([hinh_thuc_loai_lop_id])
REFERENCES [dbo].[hinh_thuc_loai_lop] ([id])
GO
ALTER TABLE [dbo].[hop_dong] CHECK CONSTRAINT [fk_hop_dong_hinh_thuc_loai_lop_id]
GO
ALTER TABLE [dbo].[hop_dong]  WITH CHECK ADD  CONSTRAINT [fk_hop_dong_hoc_vien_id] FOREIGN KEY([hoc_vien_id])
REFERENCES [dbo].[hoc_vien] ([id])
GO
ALTER TABLE [dbo].[hop_dong] CHECK CONSTRAINT [fk_hop_dong_hoc_vien_id]
GO
ALTER TABLE [dbo].[ket_qua_danh_gia]  WITH CHECK ADD  CONSTRAINT [fk_ket_qua_danh_gia_hoc_vien_id] FOREIGN KEY([hoc_vien_id])
REFERENCES [dbo].[hoc_vien] ([id])
GO
ALTER TABLE [dbo].[ket_qua_danh_gia] CHECK CONSTRAINT [fk_ket_qua_danh_gia_hoc_vien_id]
GO
ALTER TABLE [dbo].[ket_qua_danh_gia]  WITH CHECK ADD  CONSTRAINT [fk_ket_qua_danh_gia_nguoi_ghi_id] FOREIGN KEY([nguoi_ghi_id])
REFERENCES [dbo].[nguoi_dung] ([id])
GO
ALTER TABLE [dbo].[ket_qua_danh_gia] CHECK CONSTRAINT [fk_ket_qua_danh_gia_nguoi_ghi_id]
GO
ALTER TABLE [dbo].[ket_qua_danh_gia]  WITH CHECK ADD  CONSTRAINT [fk_ket_qua_danh_gia_trinh_do_id] FOREIGN KEY([trinh_do_id])
REFERENCES [dbo].[trinh_do] ([id])
GO
ALTER TABLE [dbo].[ket_qua_danh_gia] CHECK CONSTRAINT [fk_ket_qua_danh_gia_trinh_do_id]
GO
ALTER TABLE [dbo].[ky_nang]  WITH CHECK ADD  CONSTRAINT [fk_ky_nang_chuong_trinh_id] FOREIGN KEY([chuong_trinh_id])
REFERENCES [dbo].[chuong_trinh] ([id])
GO
ALTER TABLE [dbo].[ky_nang] CHECK CONSTRAINT [fk_ky_nang_chuong_trinh_id]
GO
ALTER TABLE [dbo].[lich_ranh_giang_vien]  WITH CHECK ADD  CONSTRAINT [fk_lich_ranh_giang_vien_giang_vien_id] FOREIGN KEY([giang_vien_id])
REFERENCES [dbo].[giang_vien] ([id])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[lich_ranh_giang_vien] CHECK CONSTRAINT [fk_lich_ranh_giang_vien_giang_vien_id]
GO
ALTER TABLE [dbo].[lich_ranh_hoc_vien]  WITH CHECK ADD  CONSTRAINT [fk_lich_ranh_hoc_vien_hoc_vien_id] FOREIGN KEY([hoc_vien_id])
REFERENCES [dbo].[hoc_vien] ([id])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[lich_ranh_hoc_vien] CHECK CONSTRAINT [fk_lich_ranh_hoc_vien_hoc_vien_id]
GO
ALTER TABLE [dbo].[lop_hoc]  WITH CHECK ADD  CONSTRAINT [fk_lop_hoc_hinh_thuc_loai_lop_id] FOREIGN KEY([hinh_thuc_loai_lop_id])
REFERENCES [dbo].[hinh_thuc_loai_lop] ([id])
GO
ALTER TABLE [dbo].[lop_hoc] CHECK CONSTRAINT [fk_lop_hoc_hinh_thuc_loai_lop_id]
GO
ALTER TABLE [dbo].[lop_hoc]  WITH CHECK ADD  CONSTRAINT [fk_lop_hoc_trinh_do_id] FOREIGN KEY([trinh_do_id])
REFERENCES [dbo].[trinh_do] ([id])
GO
ALTER TABLE [dbo].[lop_hoc] CHECK CONSTRAINT [fk_lop_hoc_trinh_do_id]
GO
ALTER TABLE [dbo].[luot_tham_du]  WITH CHECK ADD  CONSTRAINT [fk_luot_tham_du_bai_hoc_muc_tieu_id] FOREIGN KEY([bai_hoc_muc_tieu_id])
REFERENCES [dbo].[bai_hoc] ([id])
GO
ALTER TABLE [dbo].[luot_tham_du] CHECK CONSTRAINT [fk_luot_tham_du_bai_hoc_muc_tieu_id]
GO
ALTER TABLE [dbo].[luot_tham_du]  WITH CHECK ADD  CONSTRAINT [fk_luot_tham_du_buoi_hoc_id] FOREIGN KEY([buoi_hoc_id])
REFERENCES [dbo].[buoi_hoc] ([id])
GO
ALTER TABLE [dbo].[luot_tham_du] CHECK CONSTRAINT [fk_luot_tham_du_buoi_hoc_id]
GO
ALTER TABLE [dbo].[luot_tham_du]  WITH CHECK ADD  CONSTRAINT [fk_luot_tham_du_hoc_vien_id] FOREIGN KEY([hoc_vien_id])
REFERENCES [dbo].[hoc_vien] ([id])
GO
ALTER TABLE [dbo].[luot_tham_du] CHECK CONSTRAINT [fk_luot_tham_du_hoc_vien_id]
GO
ALTER TABLE [dbo].[nhat_ky_thao_tac]  WITH CHECK ADD  CONSTRAINT [fk_nhat_ky_thao_tac_nguoi_thuc_hien_id] FOREIGN KEY([nguoi_thuc_hien_id])
REFERENCES [dbo].[nguoi_dung] ([id])
GO
ALTER TABLE [dbo].[nhat_ky_thao_tac] CHECK CONSTRAINT [fk_nhat_ky_thao_tac_nguoi_thuc_hien_id]
GO
ALTER TABLE [dbo].[phan_cong_giang_day]  WITH CHECK ADD  CONSTRAINT [fk_phan_cong_giang_day_giang_vien_id] FOREIGN KEY([giang_vien_id])
REFERENCES [dbo].[giang_vien] ([id])
GO
ALTER TABLE [dbo].[phan_cong_giang_day] CHECK CONSTRAINT [fk_phan_cong_giang_day_giang_vien_id]
GO
ALTER TABLE [dbo].[phan_cong_giang_day]  WITH CHECK ADD  CONSTRAINT [fk_phan_cong_giang_day_ky_nang_id] FOREIGN KEY([ky_nang_id])
REFERENCES [dbo].[ky_nang] ([id])
GO
ALTER TABLE [dbo].[phan_cong_giang_day] CHECK CONSTRAINT [fk_phan_cong_giang_day_ky_nang_id]
GO
ALTER TABLE [dbo].[phan_cong_giang_day]  WITH CHECK ADD  CONSTRAINT [fk_phan_cong_giang_day_lop_hoc_id] FOREIGN KEY([lop_hoc_id])
REFERENCES [dbo].[lop_hoc] ([id])
GO
ALTER TABLE [dbo].[phan_cong_giang_day] CHECK CONSTRAINT [fk_phan_cong_giang_day_lop_hoc_id]
GO
ALTER TABLE [dbo].[so_cai_so_buoi]  WITH CHECK ADD  CONSTRAINT [fk_so_cai_so_buoi_hop_dong_id] FOREIGN KEY([hop_dong_id])
REFERENCES [dbo].[hop_dong] ([id])
GO
ALTER TABLE [dbo].[so_cai_so_buoi] CHECK CONSTRAINT [fk_so_cai_so_buoi_hop_dong_id]
GO
ALTER TABLE [dbo].[so_cai_so_buoi]  WITH CHECK ADD  CONSTRAINT [fk_so_cai_so_buoi_nguoi_ghi_id] FOREIGN KEY([nguoi_ghi_id])
REFERENCES [dbo].[nguoi_dung] ([id])
GO
ALTER TABLE [dbo].[so_cai_so_buoi] CHECK CONSTRAINT [fk_so_cai_so_buoi_nguoi_ghi_id]
GO
ALTER TABLE [dbo].[thanh_phan_danh_gia]  WITH CHECK ADD  CONSTRAINT [fk_thanh_phan_danh_gia_chuong_trinh_id] FOREIGN KEY([chuong_trinh_id])
REFERENCES [dbo].[chuong_trinh] ([id])
GO
ALTER TABLE [dbo].[thanh_phan_danh_gia] CHECK CONSTRAINT [fk_thanh_phan_danh_gia_chuong_trinh_id]
GO
ALTER TABLE [dbo].[thanh_vien_lop]  WITH CHECK ADD  CONSTRAINT [fk_thanh_vien_lop_hoc_vien_id] FOREIGN KEY([hoc_vien_id])
REFERENCES [dbo].[hoc_vien] ([id])
GO
ALTER TABLE [dbo].[thanh_vien_lop] CHECK CONSTRAINT [fk_thanh_vien_lop_hoc_vien_id]
GO
ALTER TABLE [dbo].[thanh_vien_lop]  WITH CHECK ADD  CONSTRAINT [fk_thanh_vien_lop_lop_hoc_id] FOREIGN KEY([lop_hoc_id])
REFERENCES [dbo].[lop_hoc] ([id])
GO
ALTER TABLE [dbo].[thanh_vien_lop] CHECK CONSTRAINT [fk_thanh_vien_lop_lop_hoc_id]
GO
ALTER TABLE [dbo].[trinh_do]  WITH CHECK ADD  CONSTRAINT [fk_trinh_do_chuong_trinh_id] FOREIGN KEY([chuong_trinh_id])
REFERENCES [dbo].[chuong_trinh] ([id])
GO
ALTER TABLE [dbo].[trinh_do] CHECK CONSTRAINT [fk_trinh_do_chuong_trinh_id]
GO
ALTER TABLE [dbo].[bai_hoc]  WITH CHECK ADD  CONSTRAINT [ck_bai_hoc_so_thu_tu] CHECK  (([so_thu_tu]>(0)))
GO
ALTER TABLE [dbo].[bai_hoc] CHECK CONSTRAINT [ck_bai_hoc_so_thu_tu]
GO
ALTER TABLE [dbo].[buoi_hoc]  WITH CHECK ADD  CONSTRAINT [ck_buoi_hoc_chot] CHECK  (([trang_thai]='locked' AND [thoi_diem_chot] IS NOT NULL AND [nguoi_chot_id] IS NOT NULL OR [trang_thai]<>'locked' AND [thoi_diem_chot] IS NULL AND [nguoi_chot_id] IS NULL))
GO
ALTER TABLE [dbo].[buoi_hoc] CHECK CONSTRAINT [ck_buoi_hoc_chot]
GO
ALTER TABLE [dbo].[buoi_hoc]  WITH CHECK ADD  CONSTRAINT [ck_buoi_hoc_day_thay] CHECK  (([gv_day_thay_id] IS NULL OR [ta_day_thay_id] IS NULL OR [gv_day_thay_id]<>[ta_day_thay_id]))
GO
ALTER TABLE [dbo].[buoi_hoc] CHECK CONSTRAINT [ck_buoi_hoc_day_thay]
GO
ALTER TABLE [dbo].[buoi_hoc]  WITH CHECK ADD  CONSTRAINT [ck_buoi_hoc_gio] CHECK  (([gio_ket_thuc]>[gio_bat_dau]))
GO
ALTER TABLE [dbo].[buoi_hoc] CHECK CONSTRAINT [ck_buoi_hoc_gio]
GO
ALTER TABLE [dbo].[buoi_hoc]  WITH CHECK ADD  CONSTRAINT [ck_buoi_hoc_huy] CHECK  (([trang_thai]='cancelled' AND [ly_do_huy] IS NOT NULL AND len(ltrim(rtrim([ly_do_huy])))>(0) OR [trang_thai]<>'cancelled' AND [ly_do_huy] IS NULL))
GO
ALTER TABLE [dbo].[buoi_hoc] CHECK CONSTRAINT [ck_buoi_hoc_huy]
GO
ALTER TABLE [dbo].[buoi_hoc]  WITH CHECK ADD  CONSTRAINT [ck_buoi_hoc_loai_buoi] CHECK  (([loai_buoi]='extra' OR [loai_buoi]='regular'))
GO
ALTER TABLE [dbo].[buoi_hoc] CHECK CONSTRAINT [ck_buoi_hoc_loai_buoi]
GO
ALTER TABLE [dbo].[buoi_hoc]  WITH CHECK ADD  CONSTRAINT [ck_buoi_hoc_online_thay] CHECK  (([hoc_online_thay]=(0) OR [phong_hoc_id] IS NULL))
GO
ALTER TABLE [dbo].[buoi_hoc] CHECK CONSTRAINT [ck_buoi_hoc_online_thay]
GO
ALTER TABLE [dbo].[buoi_hoc]  WITH CHECK ADD  CONSTRAINT [ck_buoi_hoc_trang_thai] CHECK  (([trang_thai]='cancelled' OR [trang_thai]='locked' OR [trang_thai]='pending'))
GO
ALTER TABLE [dbo].[buoi_hoc] CHECK CONSTRAINT [ck_buoi_hoc_trang_thai]
GO
ALTER TABLE [dbo].[ca_hoc]  WITH CHECK ADD  CONSTRAINT [ck_ca_hoc_gio] CHECK  (([gio_ket_thuc]>[gio_bat_dau]))
GO
ALTER TABLE [dbo].[ca_hoc] CHECK CONSTRAINT [ck_ca_hoc_gio]
GO
ALTER TABLE [dbo].[ca_hoc]  WITH CHECK ADD  CONSTRAINT [ck_ca_hoc_thu] CHECK  (([thu]>=(2) AND [thu]<=(8)))
GO
ALTER TABLE [dbo].[ca_hoc] CHECK CONSTRAINT [ck_ca_hoc_thu]
GO
ALTER TABLE [dbo].[canh_bao]  WITH CHECK ADD  CONSTRAINT [ck_canh_bao_loai] CHECK  (([loai]='low_balance' OR [loai]='absence'))
GO
ALTER TABLE [dbo].[canh_bao] CHECK CONSTRAINT [ck_canh_bao_loai]
GO
ALTER TABLE [dbo].[canh_bao]  WITH CHECK ADD  CONSTRAINT [ck_canh_bao_thoi_diem] CHECK  (([trang_thai]='open' AND [thoi_diem_xu_ly] IS NULL OR NOT [trang_thai]='open' AND NOT [thoi_diem_xu_ly] IS NULL))
GO
ALTER TABLE [dbo].[canh_bao] CHECK CONSTRAINT [ck_canh_bao_thoi_diem]
GO
ALTER TABLE [dbo].[canh_bao]  WITH CHECK ADD  CONSTRAINT [ck_canh_bao_trang_thai] CHECK  (([trang_thai]='auto_closed' OR [trang_thai]='handled' OR [trang_thai]='open'))
GO
ALTER TABLE [dbo].[canh_bao] CHECK CONSTRAINT [ck_canh_bao_trang_thai]
GO
ALTER TABLE [dbo].[canh_bao]  WITH CHECK ADD  CONSTRAINT [ck_canh_bao_xu_ly] CHECK  (([trang_thai]='handled' AND [nguoi_xu_ly_id] IS NOT NULL OR NOT [trang_thai]='handled' AND NOT [nguoi_xu_ly_id] IS NOT NULL))
GO
ALTER TABLE [dbo].[canh_bao] CHECK CONSTRAINT [ck_canh_bao_xu_ly]
GO
ALTER TABLE [dbo].[chi_tiet_ket_qua_danh_gia]  WITH CHECK ADD  CONSTRAINT [ck_chi_tiet_ket_qua_danh_gia_diem] CHECK  (([diem_toi_da]>(0) AND [diem]>=(0) AND [diem]<=[diem_toi_da]))
GO
ALTER TABLE [dbo].[chi_tiet_ket_qua_danh_gia] CHECK CONSTRAINT [ck_chi_tiet_ket_qua_danh_gia_diem]
GO
ALTER TABLE [dbo].[giang_vien]  WITH CHECK ADD  CONSTRAINT [ck_giang_vien_ky_nang] CHECK  (([loai]='teacher' AND [ky_nang_id] IS NOT NULL OR [loai]='assistant' AND [ky_nang_id] IS NULL))
GO
ALTER TABLE [dbo].[giang_vien] CHECK CONSTRAINT [ck_giang_vien_ky_nang]
GO
ALTER TABLE [dbo].[giang_vien]  WITH CHECK ADD  CONSTRAINT [ck_giang_vien_loai] CHECK  (([loai]='assistant' OR [loai]='teacher'))
GO
ALTER TABLE [dbo].[giang_vien] CHECK CONSTRAINT [ck_giang_vien_loai]
GO
ALTER TABLE [dbo].[hinh_thuc_loai_lop]  WITH CHECK ADD  CONSTRAINT [ck_hinh_thuc_loai_lop_hinh_thuc] CHECK  (([hinh_thuc]='offline' OR [hinh_thuc]='online'))
GO
ALTER TABLE [dbo].[hinh_thuc_loai_lop] CHECK CONSTRAINT [ck_hinh_thuc_loai_lop_hinh_thuc]
GO
ALTER TABLE [dbo].[hinh_thuc_loai_lop]  WITH CHECK ADD  CONSTRAINT [ck_hinh_thuc_loai_lop_loai_lop] CHECK  (([loai_lop]='one_on_one' OR [loai_lop]='group'))
GO
ALTER TABLE [dbo].[hinh_thuc_loai_lop] CHECK CONSTRAINT [ck_hinh_thuc_loai_lop_loai_lop]
GO
ALTER TABLE [dbo].[hinh_thuc_loai_lop]  WITH CHECK ADD  CONSTRAINT [ck_hinh_thuc_loai_lop_suc_chua] CHECK  (([suc_chua]>(0)))
GO
ALTER TABLE [dbo].[hinh_thuc_loai_lop] CHECK CONSTRAINT [ck_hinh_thuc_loai_lop_suc_chua]
GO
ALTER TABLE [dbo].[hoc_vien]  WITH CHECK ADD  CONSTRAINT [ck_hoc_vien_gioi_tinh] CHECK  (([gioi_tinh]='female' OR [gioi_tinh]='male'))
GO
ALTER TABLE [dbo].[hoc_vien] CHECK CONSTRAINT [ck_hoc_vien_gioi_tinh]
GO
ALTER TABLE [dbo].[hoc_vien]  WITH CHECK ADD  CONSTRAINT [ck_hoc_vien_nghi_han] CHECK  (([trang_thai]<>'quit' OR [ngay_nghi_han] IS NOT NULL))
GO
ALTER TABLE [dbo].[hoc_vien] CHECK CONSTRAINT [ck_hoc_vien_nghi_han]
GO
ALTER TABLE [dbo].[hoc_vien]  WITH CHECK ADD  CONSTRAINT [ck_hoc_vien_trang_thai] CHECK  (([trang_thai]='quit' OR [trang_thai]='paused' OR [trang_thai]='studying'))
GO
ALTER TABLE [dbo].[hoc_vien] CHECK CONSTRAINT [ck_hoc_vien_trang_thai]
GO
ALTER TABLE [dbo].[hop_dong]  WITH CHECK ADD  CONSTRAINT [ck_hop_dong_ngay] CHECK  (([ngay_ket_thuc] IS NULL OR [ngay_ket_thuc]>=dateadd(day,(-1),[ngay_bat_dau])))
GO
ALTER TABLE [dbo].[hop_dong] CHECK CONSTRAINT [ck_hop_dong_ngay]
GO
ALTER TABLE [dbo].[ket_qua_danh_gia]  WITH CHECK ADD  CONSTRAINT [ck_ket_qua_danh_gia_diem] CHECK  (([diem_toi_da]>(0) AND [diem]>=(0) AND [diem]<=[diem_toi_da]))
GO
ALTER TABLE [dbo].[ket_qua_danh_gia] CHECK CONSTRAINT [ck_ket_qua_danh_gia_diem]
GO
ALTER TABLE [dbo].[ket_qua_danh_gia]  WITH CHECK ADD  CONSTRAINT [ck_ket_qua_danh_gia_loai] CHECK  (([loai]='final' OR [loai]='entry'))
GO
ALTER TABLE [dbo].[ket_qua_danh_gia] CHECK CONSTRAINT [ck_ket_qua_danh_gia_loai]
GO
ALTER TABLE [dbo].[ky_nang]  WITH CHECK ADD  CONSTRAINT [ck_ky_nang_thu_tu] CHECK  (([thu_tu]>(0)))
GO
ALTER TABLE [dbo].[ky_nang] CHECK CONSTRAINT [ck_ky_nang_thu_tu]
GO
ALTER TABLE [dbo].[lich_ranh_giang_vien]  WITH CHECK ADD  CONSTRAINT [ck_lich_ranh_giang_vien_gio] CHECK  (([gio_ket_thuc]>[gio_bat_dau]))
GO
ALTER TABLE [dbo].[lich_ranh_giang_vien] CHECK CONSTRAINT [ck_lich_ranh_giang_vien_gio]
GO
ALTER TABLE [dbo].[lich_ranh_giang_vien]  WITH CHECK ADD  CONSTRAINT [ck_lich_ranh_giang_vien_thu] CHECK  (([thu]>=(2) AND [thu]<=(8)))
GO
ALTER TABLE [dbo].[lich_ranh_giang_vien] CHECK CONSTRAINT [ck_lich_ranh_giang_vien_thu]
GO
ALTER TABLE [dbo].[lich_ranh_hoc_vien]  WITH CHECK ADD  CONSTRAINT [ck_lich_ranh_hoc_vien_gio] CHECK  (([gio_ket_thuc]>[gio_bat_dau]))
GO
ALTER TABLE [dbo].[lich_ranh_hoc_vien] CHECK CONSTRAINT [ck_lich_ranh_hoc_vien_gio]
GO
ALTER TABLE [dbo].[lich_ranh_hoc_vien]  WITH CHECK ADD  CONSTRAINT [ck_lich_ranh_hoc_vien_thu] CHECK  (([thu]>=(2) AND [thu]<=(8)))
GO
ALTER TABLE [dbo].[lich_ranh_hoc_vien] CHECK CONSTRAINT [ck_lich_ranh_hoc_vien_thu]
GO
ALTER TABLE [dbo].[lop_hoc]  WITH CHECK ADD  CONSTRAINT [ck_lop_hoc_trang_thai] CHECK  (([trang_thai]='closed' OR [trang_thai]='active'))
GO
ALTER TABLE [dbo].[lop_hoc] CHECK CONSTRAINT [ck_lop_hoc_trang_thai]
GO
ALTER TABLE [dbo].[luot_tham_du]  WITH CHECK ADD  CONSTRAINT [ck_luot_tham_du_bai_muc_tieu] CHECK  (([loai]='makeup' OR [bai_hoc_muc_tieu_id] IS NULL))
GO
ALTER TABLE [dbo].[luot_tham_du] CHECK CONSTRAINT [ck_luot_tham_du_bai_muc_tieu]
GO
ALTER TABLE [dbo].[luot_tham_du]  WITH CHECK ADD  CONSTRAINT [ck_luot_tham_du_diem] CHECK  (([diem_lam_bai] IS NULL OR [diem_lam_bai]>=(0)))
GO
ALTER TABLE [dbo].[luot_tham_du] CHECK CONSTRAINT [ck_luot_tham_du_diem]
GO
ALTER TABLE [dbo].[luot_tham_du]  WITH CHECK ADD  CONSTRAINT [ck_luot_tham_du_huy] CHECK  (([deleted_at] IS NULL OR [loai]='makeup' AND [co_mat] IS NULL))
GO
ALTER TABLE [dbo].[luot_tham_du] CHECK CONSTRAINT [ck_luot_tham_du_huy]
GO
ALTER TABLE [dbo].[luot_tham_du]  WITH CHECK ADD  CONSTRAINT [ck_luot_tham_du_loai] CHECK  (([loai]='makeup' OR [loai]='main'))
GO
ALTER TABLE [dbo].[luot_tham_du] CHECK CONSTRAINT [ck_luot_tham_du_loai]
GO
ALTER TABLE [dbo].[nguoi_dung]  WITH CHECK ADD  CONSTRAINT [ck_nguoi_dung_trang_thai] CHECK  (([trang_thai]='locked' OR [trang_thai]='active'))
GO
ALTER TABLE [dbo].[nguoi_dung] CHECK CONSTRAINT [ck_nguoi_dung_trang_thai]
GO
ALTER TABLE [dbo].[nhat_ky_thao_tac]  WITH CHECK ADD  CONSTRAINT [ck_nhat_ky_thao_tac_chi_tiet] CHECK  (([chi_tiet] IS NULL OR isjson([chi_tiet])=(1)))
GO
ALTER TABLE [dbo].[nhat_ky_thao_tac] CHECK CONSTRAINT [ck_nhat_ky_thao_tac_chi_tiet]
GO
ALTER TABLE [dbo].[phan_cong_giang_day]  WITH CHECK ADD  CONSTRAINT [ck_phan_cong_giang_day_ngay] CHECK  (([ngay_ket_thuc] IS NULL OR [ngay_ket_thuc]>=dateadd(day,(-1),[ngay_bat_dau])))
GO
ALTER TABLE [dbo].[phan_cong_giang_day] CHECK CONSTRAINT [ck_phan_cong_giang_day_ngay]
GO
ALTER TABLE [dbo].[phan_cong_giang_day]  WITH CHECK ADD  CONSTRAINT [ck_phan_cong_giang_day_vai_tro] CHECK  (([vai_tro]='assistant' OR [vai_tro]='teacher'))
GO
ALTER TABLE [dbo].[phan_cong_giang_day] CHECK CONSTRAINT [ck_phan_cong_giang_day_vai_tro]
GO
ALTER TABLE [dbo].[phong_hoc]  WITH CHECK ADD  CONSTRAINT [ck_phong_hoc_suc_chua] CHECK  (([suc_chua]>(0)))
GO
ALTER TABLE [dbo].[phong_hoc] CHECK CONSTRAINT [ck_phong_hoc_suc_chua]
GO
ALTER TABLE [dbo].[phong_hoc]  WITH CHECK ADD  CONSTRAINT [ck_phong_hoc_trang_thai] CHECK  (([trang_thai]='inactive' OR [trang_thai]='active'))
GO
ALTER TABLE [dbo].[phong_hoc] CHECK CONSTRAINT [ck_phong_hoc_trang_thai]
GO
ALTER TABLE [dbo].[so_cai_so_buoi]  WITH CHECK ADD  CONSTRAINT [ck_so_cai_so_buoi_loai_dong] CHECK  (([loai_dong]='adjust' OR [loai_dong]='extend' OR [loai_dong]='register'))
GO
ALTER TABLE [dbo].[so_cai_so_buoi] CHECK CONSTRAINT [ck_so_cai_so_buoi_loai_dong]
GO
ALTER TABLE [dbo].[so_cai_so_buoi]  WITH CHECK ADD  CONSTRAINT [ck_so_cai_so_buoi_ly_do] CHECK  (([loai_dong]<>'adjust' OR [ghi_chu] IS NOT NULL AND len(ltrim(rtrim([ghi_chu])))>(0)))
GO
ALTER TABLE [dbo].[so_cai_so_buoi] CHECK CONSTRAINT [ck_so_cai_so_buoi_ly_do]
GO
ALTER TABLE [dbo].[so_cai_so_buoi]  WITH CHECK ADD  CONSTRAINT [ck_so_cai_so_buoi_so_buoi] CHECK  ((([loai_dong]='extend' OR [loai_dong]='register') AND [so_buoi]>(0) OR [loai_dong]='adjust' AND [so_buoi]<>(0)))
GO
ALTER TABLE [dbo].[so_cai_so_buoi] CHECK CONSTRAINT [ck_so_cai_so_buoi_so_buoi]
GO
ALTER TABLE [dbo].[thanh_phan_danh_gia]  WITH CHECK ADD  CONSTRAINT [ck_thanh_phan_danh_gia_thu_tu] CHECK  (([thu_tu]>(0)))
GO
ALTER TABLE [dbo].[thanh_phan_danh_gia] CHECK CONSTRAINT [ck_thanh_phan_danh_gia_thu_tu]
GO
ALTER TABLE [dbo].[thanh_vien_lop]  WITH CHECK ADD  CONSTRAINT [ck_thanh_vien_lop_ngay] CHECK  (([ngay_ra] IS NULL OR [ngay_ra]>[ngay_vao]))
GO
ALTER TABLE [dbo].[thanh_vien_lop] CHECK CONSTRAINT [ck_thanh_vien_lop_ngay]
GO
ALTER TABLE [dbo].[trinh_do]  WITH CHECK ADD  CONSTRAINT [ck_trinh_do_so_buoi_chuan] CHECK  (([so_buoi_chuan]>(0)))
GO
ALTER TABLE [dbo].[trinh_do] CHECK CONSTRAINT [ck_trinh_do_so_buoi_chuan]
GO
ALTER TABLE [dbo].[trinh_do]  WITH CHECK ADD  CONSTRAINT [ck_trinh_do_thu_tu] CHECK  (([thu_tu]>(0)))
GO
ALTER TABLE [dbo].[trinh_do] CHECK CONSTRAINT [ck_trinh_do_thu_tu]
GO
/****** Object:  Trigger [dbo].[trg_ca_hoc_khoa_ky_nang]    Script Date: 29/11/2026 7:39:05 SA ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TRIGGER [dbo].[trg_ca_hoc_khoa_ky_nang] ON [dbo].[ca_hoc]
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
        THROW 51010, N'Không đổi kỹ năng hoặc lớp của ca đã có buổi học', 1;
END;
GO
ALTER TABLE [dbo].[ca_hoc] ENABLE TRIGGER [trg_ca_hoc_khoa_ky_nang]
GO
/****** Object:  Trigger [dbo].[trg_nhat_ky_thao_tac_chi_them]    Script Date: 29/11/2026 7:39:05 SA ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TRIGGER [dbo].[trg_nhat_ky_thao_tac_chi_them] ON [dbo].[nhat_ky_thao_tac]
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    THROW 50001, N'Bảng nhat_ky_thao_tac chỉ được thêm dòng; sai thì ghi dòng điều chỉnh.', 1;
END;
GO
ALTER TABLE [dbo].[nhat_ky_thao_tac] ENABLE TRIGGER [trg_nhat_ky_thao_tac_chi_them]
GO
/****** Object:  Trigger [dbo].[trg_so_cai_so_buoi_chi_them]    Script Date: 29/11/2026 7:39:05 SA ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TRIGGER [dbo].[trg_so_cai_so_buoi_chi_them] ON [dbo].[so_cai_so_buoi]
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    THROW 50001, N'Bảng so_cai_so_buoi chỉ được thêm dòng; sai thì ghi dòng điều chỉnh.', 1;
END;
GO
ALTER TABLE [dbo].[so_cai_so_buoi] ENABLE TRIGGER [trg_so_cai_so_buoi_chi_them]
GO
