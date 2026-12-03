using AmericanStudy.Web.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace AmericanStudy.Web.Data;

// American Study - schema mapping from the current agreed CSDL design.
// Do not run database update before reviewing the generated migration.
public class AmericanStudyDbContext
    : IdentityDbContext<NguoiDung, IdentityRole<long>, long>
{
    public AmericanStudyDbContext(DbContextOptions<AmericanStudyDbContext> options)
        : base(options) { }

    // IdentityDbContext already exposes Users (NguoiDung) and Roles.
    public DbSet<ChuongTrinh> ChuongTrinhs => Set<ChuongTrinh>();
    public DbSet<KyNang> KyNangs => Set<KyNang>();
    public DbSet<ThanhPhanDanhGia> ThanhPhanDanhGias
        => Set<ThanhPhanDanhGia>();
    public DbSet<ChiTietKetQuaDanhGia> ChiTietKetQuaDanhGias
        => Set<ChiTietKetQuaDanhGia>();
    public DbSet<TrinhDo> TrinhDos => Set<TrinhDo>();
    public DbSet<HinhThucLoaiLop> HinhThucLoaiLops => Set<HinhThucLoaiLop>();
    public DbSet<PhongHoc> PhongHocs => Set<PhongHoc>();
    public DbSet<ThamSo> ThamSos => Set<ThamSo>();
    public DbSet<GiangVien> GiangViens => Set<GiangVien>();
    public DbSet<LichRanhGiangVien> LichRanhGiangViens => Set<LichRanhGiangVien>();
    public DbSet<HocVien> HocViens => Set<HocVien>();
    public DbSet<LichRanhHocVien> LichRanhHocViens => Set<LichRanhHocVien>();
    public DbSet<HopDong> HopDongs => Set<HopDong>();
    public DbSet<SoCaiSoBuoi> SoCaiSoBuois => Set<SoCaiSoBuoi>();
    public DbSet<KetQuaDanhGia> KetQuaDanhGias => Set<KetQuaDanhGia>();
    public DbSet<BaiHoc> BaiHocs => Set<BaiHoc>();
    public DbSet<LopHoc> LopHocs => Set<LopHoc>();
    public DbSet<CaHoc> CaHocs => Set<CaHoc>();
    public DbSet<ThanhVienLop> ThanhVienLops => Set<ThanhVienLop>();
    public DbSet<PhanCongGiangDay> PhanCongGiangDays => Set<PhanCongGiangDay>();
    public DbSet<BuoiHoc> BuoiHocs => Set<BuoiHoc>();
    public DbSet<LuotThamDu> LuotThamDus => Set<LuotThamDu>();
    public DbSet<CanhBao> CanhBaos => Set<CanhBao>();
    public DbSet<NhatKyThaoTac> NhatKyThaoTacs => Set<NhatKyThaoTac>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.HasDefaultSchema("dbo");

        // 1. nguoi_dung: custom IdentityUser<long> table
        builder.Entity<NguoiDung>(e =>
        {
            e.ToTable("nguoi_dung", t => t.HasCheckConstraint(
                "ck_nguoi_dung_trang_thai", "trang_thai IN ('active', 'locked')"));
            e.HasKey(x => x.Id).HasName("pk_nguoi_dung");
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.UserName).HasColumnName("ten_dang_nhap")
                .HasMaxLength(50).IsRequired();
            e.Property(x => x.NormalizedUserName).HasColumnName("normalized_user_name")
                .HasMaxLength(50);
            e.Property(x => x.PasswordHash).HasColumnName("mat_khau")
                .HasMaxLength(255).IsRequired();
            e.Property(x => x.TrangThai).HasColumnName("trang_thai")
                .HasMaxLength(10).IsUnicode(false).IsRequired()
                .HasDefaultValue(TrangThaiTaiKhoan.Active);
            e.Property(x => x.Email).HasColumnName("email").HasMaxLength(256);
            e.Property(x => x.NormalizedEmail).HasColumnName("normalized_email")
                .HasMaxLength(256);
            e.Property(x => x.EmailConfirmed).HasColumnName("email_confirmed");
            e.Property(x => x.SecurityStamp).HasColumnName("security_stamp");
            e.Property(x => x.ConcurrencyStamp).HasColumnName("concurrency_stamp");
            e.Property(x => x.PhoneNumber).HasColumnName("phone_number")
                .HasMaxLength(20).IsUnicode(false);
            e.Property(x => x.PhoneNumberConfirmed).HasColumnName("phone_number_confirmed");
            e.Property(x => x.TwoFactorEnabled).HasColumnName("two_factor_enabled");
            e.Property(x => x.LockoutEnd).HasColumnName("lockout_end")
                .HasColumnType("datetimeoffset(0)");
            e.Property(x => x.LockoutEnabled).HasColumnName("lockout_enabled");
            e.Property(x => x.AccessFailedCount).HasColumnName("access_failed_count");
            e.Property(x => x.CreatedAt).HasColumnName("created_at")
                .HasColumnType("datetime2(0)");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at")
                .HasColumnType("datetime2(0)");
            e.HasIndex(x => x.UserName).IsUnique()
                .HasDatabaseName("uq_nguoi_dung_ten_dang_nhap");
            e.HasIndex(x => x.NormalizedUserName).IsUnique()
                .HasFilter("[normalized_user_name] IS NOT NULL")
                .HasDatabaseName("uqf_nguoi_dung_normalized_user_name");
        });

        // Identity: one account has at most one business role.
        builder.Entity<IdentityUserRole<long>>()
            .HasIndex(x => x.UserId).IsUnique()
            .HasDatabaseName("uq_AspNetUserRoles_UserId");

        // Enforce 128-character compound login/token keys at model level.
        builder.Entity<IdentityUserLogin<long>>(e =>
        {
            e.Property(x => x.LoginProvider).HasMaxLength(128);
            e.Property(x => x.ProviderKey).HasMaxLength(128);
        });
        builder.Entity<IdentityUserToken<long>>(e =>
        {
            e.Property(x => x.LoginProvider).HasMaxLength(128);
            e.Property(x => x.Name).HasMaxLength(128);
        });

        // Seed six roles: GV and TA share the account role "teacher".
        // Fixed ConcurrencyStamp prevents unnecessary seed changes in later migrations.
        builder.Entity<IdentityRole<long>>().HasData(
            new IdentityRole<long> { Id = 1, Name = "staff", NormalizedName = "STAFF", ConcurrencyStamp = "role-staff" },
            new IdentityRole<long> { Id = 2, Name = "teacher", NormalizedName = "TEACHER", ConcurrencyStamp = "role-teacher" },
            new IdentityRole<long> { Id = 3, Name = "receptionist", NormalizedName = "RECEPTIONIST", ConcurrencyStamp = "role-receptionist" },
            new IdentityRole<long> { Id = 4, Name = "student", NormalizedName = "STUDENT", ConcurrencyStamp = "role-student" },
            new IdentityRole<long> { Id = 5, Name = "head", NormalizedName = "HEAD", ConcurrencyStamp = "role-head" },
            new IdentityRole<long> { Id = 6, Name = "admin", NormalizedName = "ADMIN", ConcurrencyStamp = "role-admin" }
        );

        // Chuong trinh dao tao
        builder.Entity<ChuongTrinh>(e =>
        {
            e.ToTable("chuong_trinh");

            e.HasKey(x => x.Id)
                .HasName("pk_chuong_trinh");

            e.Property(x => x.Id)
                .HasColumnName("id");

            e.Property(x => x.MaChuongTrinh)
                .HasColumnName("ma_chuong_trinh")
                .HasMaxLength(20)
                .IsUnicode(false)
                .IsRequired();

            e.Property(x => x.TenChuongTrinh)
                .HasColumnName("ten_chuong_trinh")
                .HasMaxLength(100)
                .IsRequired();

            e.Property(x => x.CreatedAt)
                .HasColumnName("created_at")
                .HasColumnType("datetime2(0)");

            e.Property(x => x.UpdatedAt)
                .HasColumnName("updated_at")
                .HasColumnType("datetime2(0)");

            e.HasIndex(x => x.MaChuongTrinh)
                .IsUnique()
                .HasDatabaseName("uq_chuong_trinh_ma_chuong_trinh");

            e.HasIndex(x => x.TenChuongTrinh)
                .IsUnique()
                .HasDatabaseName("uq_chuong_trinh_ten_chuong_trinh");

            e.HasData(
                new ChuongTrinh { Id = 1, MaChuongTrinh = "IELTS", TenChuongTrinh = "IELTS" },
                new ChuongTrinh { Id = 2, MaChuongTrinh = "SAT", TenChuongTrinh = "SAT" },
                new ChuongTrinh { Id = 3, MaChuongTrinh = "DEBATE", TenChuongTrinh = "Debate" }
            );
        });

        // 1a. ky_nang - Danh muc ky nang theo chuong trinh
        builder.Entity<KyNang>(e =>
        {
            e.ToTable("ky_nang", t =>
            {
                t.HasCheckConstraint(
                    "ck_ky_nang_thu_tu",
                    "thu_tu > 0");
            });

            e.HasKey(x => x.Id)
                .HasName("pk_ky_nang");

            e.Property(x => x.Id)
                .HasColumnName("id")
                .ValueGeneratedOnAdd();

            e.Property(x => x.ChuongTrinhId)
                .HasColumnName("chuong_trinh_id")
                .IsRequired();

            e.Property(x => x.MaKyNang)
                .HasColumnName("ma_ky_nang")
                .HasMaxLength(20)
                .IsUnicode(false)
                .IsRequired();

            e.Property(x => x.TenKyNang)
                .HasColumnName("ten_ky_nang")
                .HasMaxLength(100)
                .IsRequired();

            e.Property(x => x.ThuTu)
                .HasColumnName("thu_tu")
                .IsRequired();

            e.Property(x => x.CreatedAt)
                .HasColumnName("created_at")
                .HasColumnType("datetime2(0)");

            e.Property(x => x.UpdatedAt)
                .HasColumnName("updated_at")
                .HasColumnType("datetime2(0)");

            e.HasOne(x => x.ChuongTrinh)
                .WithMany(x => x.KyNangs)
                .HasForeignKey(x => x.ChuongTrinhId)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("fk_ky_nang_chuong_trinh_id");

            e.HasIndex(x => new
            { x.ChuongTrinhId, x.MaKyNang })
                .IsUnique()
                .HasDatabaseName(
                    "uq_ky_nang_chuong_trinh_id_ma_ky_nang");

            e.HasIndex(x => new
            { x.ChuongTrinhId, x.TenKyNang })
                .IsUnique()
                .HasDatabaseName(
                    "uq_ky_nang_chuong_trinh_id_ten_ky_nang");
        });

        // 1b. thanh_phan_danh_gia
        builder.Entity<ThanhPhanDanhGia>(e =>
        {
            e.ToTable("thanh_phan_danh_gia", t =>
            {
                t.HasCheckConstraint(
                    "ck_thanh_phan_danh_gia_thu_tu",
                    "thu_tu > 0");
            });

            e.HasKey(x => x.Id)
                .HasName("pk_thanh_phan_danh_gia");

            e.Property(x => x.Id)
                .HasColumnName("id")
                .ValueGeneratedOnAdd();

            e.Property(x => x.ChuongTrinhId)
                .HasColumnName("chuong_trinh_id")
                .IsRequired();

            e.Property(x => x.MaThanhPhan)
                .HasColumnName("ma_thanh_phan")
                .HasMaxLength(20)
                .IsUnicode(false)
                .IsRequired();

            e.Property(x => x.TenThanhPhan)
                .HasColumnName("ten_thanh_phan")
                .HasMaxLength(100)
                .IsRequired();

            e.Property(x => x.ThuTu)
                .HasColumnName("thu_tu")
                .IsRequired();

            e.HasOne(x => x.ChuongTrinh)
                .WithMany(x => x.ThanhPhanDanhGias)
                .HasForeignKey(x => x.ChuongTrinhId)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName(
                    "fk_thanh_phan_danh_gia_chuong_trinh_id");

            e.HasIndex(x => new
            { x.ChuongTrinhId, x.MaThanhPhan })
                .IsUnique()
                .HasDatabaseName(
                    "uq_thanh_phan_danh_gia_chuong_trinh_id_ma_thanh_phan");

            e.HasIndex(x => new
            { x.ChuongTrinhId, x.TenThanhPhan })
                .IsUnique()
                .HasDatabaseName(
                    "uq_thanh_phan_danh_gia_chuong_trinh_id_ten_thanh_phan");

            e.HasIndex(x => new
            { x.ChuongTrinhId, x.ThuTu })
                .IsUnique()
                .HasDatabaseName(
                    "uq_thanh_phan_danh_gia_chuong_trinh_id_thu_tu");
        });

        // 1c. chi_tiet_ket_qua_danh_gia
        builder.Entity<ChiTietKetQuaDanhGia>(e =>
        {
            e.ToTable("chi_tiet_ket_qua_danh_gia", t =>
            {
                t.HasCheckConstraint(
                    "ck_chi_tiet_ket_qua_danh_gia_diem",
                    "diem_toi_da > 0 AND diem >= 0 AND diem <= diem_toi_da");
            });

            e.HasKey(x => x.Id)
                .HasName("pk_chi_tiet_ket_qua_danh_gia");

            e.Property(x => x.Id)
                .HasColumnName("id")
                .ValueGeneratedOnAdd();

            e.Property(x => x.KetQuaDanhGiaId)
                .HasColumnName("ket_qua_danh_gia_id")
                .IsRequired();

            e.Property(x => x.ThanhPhanDanhGiaId)
                .HasColumnName("thanh_phan_danh_gia_id")
                .IsRequired();

            e.Property(x => x.Diem)
                .HasColumnName("diem")
                .HasColumnType("decimal(6,2)")
                .IsRequired();

            e.Property(x => x.DiemToiDa)
                .HasColumnName("diem_toi_da")
                .HasColumnType("decimal(6,2)")
                .IsRequired();

            e.HasOne(x => x.KetQuaDanhGia)
                .WithMany(x => x.ChiTietKetQuaDanhGias)
                .HasForeignKey(x => x.KetQuaDanhGiaId)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName(
                    "fk_chi_tiet_ket_qua_danh_gia_ket_qua_danh_gia_id");

            e.HasOne(x => x.ThanhPhanDanhGia)
                .WithMany(x => x.ChiTietKetQuaDanhGias)
                .HasForeignKey(x => x.ThanhPhanDanhGiaId)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName(
                    "fk_chi_tiet_ket_qua_danh_gia_thanh_phan_danh_gia_id");

            e.HasIndex(x => new
            { x.KetQuaDanhGiaId, x.ThanhPhanDanhGiaId })
                .IsUnique()
                .HasDatabaseName(
                    "uq_chi_tiet_ket_qua_danh_gia_ket_qua_id_thanh_phan_id");

            e.HasIndex(x => x.ThanhPhanDanhGiaId)
                .HasDatabaseName(
                    "ix_chi_tiet_ket_qua_danh_gia_thanh_phan_danh_gia_id");
        });

        // 2. trinh_do
        builder.Entity<TrinhDo>(e =>
        {
            e.ToTable("trinh_do", t =>
            {
                t.HasCheckConstraint("ck_trinh_do_so_buoi_chuan", "so_buoi_chuan > 0");
                t.HasCheckConstraint("ck_trinh_do_thu_tu", "thu_tu > 0");
            });
            e.HasKey(x => x.Id).HasName("pk_trinh_do");
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.ChuongTrinhId)
                .HasColumnName("chuong_trinh_id");
            e.Property(x => x.TenTrinhDo).HasColumnName("ten_trinh_do")
                .HasMaxLength(50).IsRequired();
            e.Property(x => x.ThuTu).HasColumnName("thu_tu");
            e.Property(x => x.SoBuoiChuan).HasColumnName("so_buoi_chuan");
            e.Property(x => x.LaTrinhDoCuoi).HasColumnName("la_trinh_do_cuoi");
            e.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("datetime2(0)");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("datetime2(0)");
            e.HasOne(x => x.ChuongTrinh)
                .WithMany()
                .HasForeignKey(x => x.ChuongTrinhId)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("fk_trinh_do_chuong_trinh_id");
     
            e.HasIndex(x => new { x.ChuongTrinhId, x.TenTrinhDo })
                .IsUnique()
                .HasDatabaseName("uq_trinh_do_chuong_trinh_id_ten_trinh_do");
            e.HasIndex(x => new { x.ChuongTrinhId, x.ThuTu })
                .IsUnique()
                .HasDatabaseName("uq_trinh_do_chuong_trinh_id_thu_tu");
            e.HasIndex(x => x.ChuongTrinhId, "uqf_trinh_do_chuong_trinh_id_cuoi")
                .IsUnique()
                .HasFilter("[la_trinh_do_cuoi] = 1");
            e.HasIndex(x => x.ChuongTrinhId, "ix_trinh_do_chuong_trinh_id");
           
            e.HasData(
                // IELTS: giu nguyen ID 1-3
                new TrinhDo { Id = 1, ChuongTrinhId = 1, TenTrinhDo = "Beginner", ThuTu = 1, SoBuoiChuan = 15, LaTrinhDoCuoi = false },
                new TrinhDo { Id = 2, ChuongTrinhId = 1, TenTrinhDo = "Intermediate", ThuTu = 2, SoBuoiChuan = 15, LaTrinhDoCuoi = false },
                new TrinhDo { Id = 3, ChuongTrinhId = 1, TenTrinhDo = "Advanced", ThuTu = 3, SoBuoiChuan = 15, LaTrinhDoCuoi = true },

                // SAT
                new TrinhDo { Id = 4, ChuongTrinhId = 2, TenTrinhDo = "Beginner", ThuTu = 1, SoBuoiChuan = 15, LaTrinhDoCuoi = false },
                new TrinhDo { Id = 5, ChuongTrinhId = 2, TenTrinhDo = "Intermediate", ThuTu = 2, SoBuoiChuan = 15, LaTrinhDoCuoi = false },
                new TrinhDo { Id = 6, ChuongTrinhId = 2, TenTrinhDo = "Advanced", ThuTu = 3, SoBuoiChuan = 15, LaTrinhDoCuoi = true },

                // Debate
                new TrinhDo { Id = 7, ChuongTrinhId = 3, TenTrinhDo = "Beginner", ThuTu = 1, SoBuoiChuan = 15, LaTrinhDoCuoi = false },
                new TrinhDo { Id = 8, ChuongTrinhId = 3, TenTrinhDo = "Intermediate", ThuTu = 2, SoBuoiChuan = 15, LaTrinhDoCuoi = false },
                new TrinhDo { Id = 9, ChuongTrinhId = 3, TenTrinhDo = "Advanced", ThuTu = 3, SoBuoiChuan = 15, LaTrinhDoCuoi = true }
            );
        });

        // 3. hinh_thuc_loai_lop
        builder.Entity<HinhThucLoaiLop>(e =>
        {
            e.ToTable("hinh_thuc_loai_lop", t =>
            {
                t.HasCheckConstraint("ck_hinh_thuc_loai_lop_hinh_thuc", "hinh_thuc IN ('online', 'offline')");
                t.HasCheckConstraint("ck_hinh_thuc_loai_lop_loai_lop", "loai_lop IN ('group', 'one_on_one')");
                t.HasCheckConstraint("ck_hinh_thuc_loai_lop_suc_chua", "suc_chua > 0");
            });
            e.HasKey(x => x.Id).HasName("pk_hinh_thuc_loai_lop");
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.HinhThuc).HasColumnName("hinh_thuc")
                .HasMaxLength(10).IsUnicode(false).IsRequired();
            e.Property(x => x.Loai).HasColumnName("loai_lop")
                .HasMaxLength(12).IsUnicode(false).IsRequired();
            e.Property(x => x.SucChua).HasColumnName("suc_chua");
            e.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("datetime2(0)");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("datetime2(0)");
            e.HasIndex(x => new { x.HinhThuc, x.Loai }).IsUnique()
                .HasDatabaseName("uq_hinh_thuc_loai_lop_hinh_thuc_loai_lop");
            e.HasData(
                new HinhThucLoaiLop { Id = 1, HinhThuc = HinhThucHoc.Online, Loai = LoaiLop.Group, SucChua = 15 },
                new HinhThucLoaiLop { Id = 2, HinhThuc = HinhThucHoc.Offline, Loai = LoaiLop.Group, SucChua = 8 },
                new HinhThucLoaiLop { Id = 3, HinhThuc = HinhThucHoc.Online, Loai = LoaiLop.OneOnOne, SucChua = 1 },
                new HinhThucLoaiLop { Id = 4, HinhThuc = HinhThucHoc.Offline, Loai = LoaiLop.OneOnOne, SucChua = 1 }
            );
        });

        // 4. phong_hoc
        builder.Entity<PhongHoc>(e =>
        {
            e.ToTable("phong_hoc", t =>
            {
                t.HasCheckConstraint("ck_phong_hoc_suc_chua", "suc_chua > 0");
                t.HasCheckConstraint("ck_phong_hoc_trang_thai", "trang_thai IN ('active', 'inactive')");
            });
            e.HasKey(x => x.Id).HasName("pk_phong_hoc");
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.MaPhong).HasColumnName("ma_phong").HasMaxLength(20).IsRequired();
            e.Property(x => x.TenPhong).HasColumnName("ten_phong").HasMaxLength(100).IsRequired();
            e.Property(x => x.SucChua).HasColumnName("suc_chua");
            e.Property(x => x.TrangThai).HasColumnName("trang_thai")
                .HasMaxLength(10).IsUnicode(false).IsRequired().HasDefaultValue(TrangThaiPhongHoc.Active);
            e.Property(x => x.DeletedAt).HasColumnName("deleted_at").HasColumnType("datetime2(0)");
            e.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("datetime2(0)");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("datetime2(0)");
            e.HasIndex(x => x.MaPhong).IsUnique().HasDatabaseName("uq_phong_hoc_ma_phong");
            e.HasQueryFilter(x => x.DeletedAt == null);
        });

        // 5. tham_so (string primary key)
        builder.Entity<ThamSo>(e =>
        {
            e.ToTable("tham_so");
            e.HasKey(x => x.Khoa).HasName("pk_tham_so");
            e.Property(x => x.Khoa).HasColumnName("khoa")
                .HasMaxLength(50).IsUnicode(false).IsRequired();
            e.Property(x => x.GiaTri).HasColumnName("gia_tri")
                .HasMaxLength(100).IsRequired();
            e.HasData(
                new ThamSo { Khoa = KhoaThamSo.NguongVangLienTiep, GiaTri = "3" },
                new ThamSo { Khoa = KhoaThamSo.NguongSoDuCanhBao, GiaTri = "3" },
                new ThamSo { Khoa = KhoaThamSo.NguongSiSoDongLop, GiaTri = "3" }
            );
        });

        // 6. giang_vien
        builder.Entity<GiangVien>(e =>
        {
            e.ToTable("giang_vien", t =>
            {
                t.HasCheckConstraint(
                    "ck_giang_vien_loai",
                    "loai IN ('teacher', 'assistant')");

                t.HasCheckConstraint(
                    "ck_giang_vien_ky_nang",
                    "(loai = 'teacher' AND ky_nang_id IS NOT NULL) " +
                    "OR (loai = 'assistant' AND ky_nang_id IS NULL)");
            });
            e.HasKey(x => x.Id).HasName("pk_giang_vien");
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.HoTen).HasColumnName("ho_ten").HasMaxLength(100).IsRequired();
            e.Property(x => x.SoDienThoai).HasColumnName("so_dien_thoai")
                .HasMaxLength(15).IsUnicode(false).IsRequired();
            e.Property(x => x.Email).HasColumnName("email").HasMaxLength(100).IsRequired();
            e.Property(x => x.Loai).HasColumnName("loai")
                .HasMaxLength(10).IsUnicode(false).IsRequired();
            e.Property(x => x.LinkOnline).HasColumnName("link_online").HasMaxLength(255);
            e.Property(x => x.NgayNgungDay).HasColumnName("ngay_ngung_day").HasColumnType("date");
            e.Property(x => x.TaiKhoanId).HasColumnName("tai_khoan_id");
            e.Property(x => x.DeletedAt).HasColumnName("deleted_at").HasColumnType("datetime2(0)");
            e.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("datetime2(0)");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("datetime2(0)");
            e.Property(x => x.KyNangId)
              .HasColumnName("ky_nang_id");
            e.HasOne(x => x.TaiKhoan).WithMany()
                .HasForeignKey(x => x.TaiKhoanId)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("fk_giang_vien_tai_khoan_id");
            e.HasOne(x => x.KyNang)
                .WithMany()
                .HasForeignKey(x => x.KyNangId)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("fk_giang_vien_ky_nang_id");
            // Two distinct indexes on the same FK property: filtered and regular.
            e.HasIndex(x => x.TaiKhoanId, "uqf_giang_vien_tai_khoan_id")
                .IsUnique().HasFilter("[tai_khoan_id] IS NOT NULL AND [deleted_at] IS NULL");
            e.HasIndex(x => x.TaiKhoanId, "ix_giang_vien_tai_khoan_id");
            e.HasIndex(x => x.KyNangId)
              .HasDatabaseName("ix_giang_vien_ky_nang_id");
            e.HasQueryFilter(x => x.DeletedAt == null);
        });

        // 7. lich_ranh_giang_vien
        builder.Entity<LichRanhGiangVien>(e =>
        {
            e.ToTable("lich_ranh_giang_vien", t =>
            {
                t.HasCheckConstraint("ck_lich_ranh_giang_vien_thu", "thu BETWEEN 2 AND 8");
                t.HasCheckConstraint("ck_lich_ranh_giang_vien_gio", "gio_ket_thuc > gio_bat_dau");
            });
            e.HasKey(x => x.Id).HasName("pk_lich_ranh_giang_vien");
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.GiangVienId).HasColumnName("giang_vien_id");
            e.Property(x => x.Thu).HasColumnName("thu");
            e.Property(x => x.GioBatDau).HasColumnName("gio_bat_dau").HasColumnType("time(0)");
            e.Property(x => x.GioKetThuc).HasColumnName("gio_ket_thuc").HasColumnType("time(0)");
            e.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("datetime2(0)");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("datetime2(0)");
            // WithMany() avoids requiring a LichRanhs collection on GiangVien.
            e.HasOne(x => x.GiangVien).WithMany()
                .HasForeignKey(x => x.GiangVienId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_lich_ranh_giang_vien_giang_vien_id");
            e.HasIndex(x => new { x.GiangVienId, x.Thu, x.GioBatDau })
                .IsUnique().HasDatabaseName("uq_lich_ranh_giang_vien_giang_vien_id_thu_gio_bat_dau");
            e.HasQueryFilter(x => x.GiangVien.DeletedAt == null);
        });

        // 8. hoc_vien
        builder.Entity<HocVien>(e =>
        {
            e.ToTable("hoc_vien", t =>
            {
                t.HasCheckConstraint("ck_hoc_vien_trang_thai", "trang_thai IN ('studying', 'paused', 'quit')");
                t.HasCheckConstraint("ck_hoc_vien_gioi_tinh", "gioi_tinh IN ('male', 'female')");
                t.HasCheckConstraint("ck_hoc_vien_nghi_han", "trang_thai <> 'quit' OR ngay_nghi_han IS NOT NULL");
            });
            e.HasKey(x => x.Id).HasName("pk_hoc_vien");
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.MaHocVien).HasColumnName("ma_hoc_vien").HasMaxLength(20).IsRequired();
            e.Property(x => x.HoTen).HasColumnName("ho_ten").HasMaxLength(100).IsRequired();
            e.Property(x => x.NgaySinh).HasColumnName("ngay_sinh").HasColumnType("date");
            e.Property(x => x.GioiTinh).HasColumnName("gioi_tinh")
                .HasMaxLength(6).IsUnicode(false);
            e.Property(x => x.SoDienThoai).HasColumnName("so_dien_thoai")
                .HasMaxLength(15).IsUnicode(false).IsRequired();
            e.Property(x => x.Email).HasColumnName("email").HasMaxLength(100).IsRequired();
            e.Property(x => x.HoTenPhuHuynh).HasColumnName("ho_ten_phu_huynh").HasMaxLength(100);
            e.Property(x => x.SdtPhuHuynh).HasColumnName("sdt_phu_huynh")
                .HasMaxLength(15).IsUnicode(false);
            e.Property(x => x.TrangThai).HasColumnName("trang_thai")
                .HasMaxLength(10).IsUnicode(false).IsRequired().HasDefaultValue(TrangThaiHocVien.Studying);
            e.Property(x => x.NgayNghiHan).HasColumnName("ngay_nghi_han").HasColumnType("date");
            e.Property(x => x.NguoiPhuTrachId).HasColumnName("nguoi_phu_trach_id");
            e.Property(x => x.TaiKhoanId).HasColumnName("tai_khoan_id");
            e.Property(x => x.TrinhDoId).HasColumnName("trinh_do_id");
            e.Property(x => x.DeletedAt).HasColumnName("deleted_at").HasColumnType("datetime2(0)");
            e.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("datetime2(0)");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("datetime2(0)");
            e.HasOne(x => x.NguoiPhuTrach).WithMany()
                .HasForeignKey(x => x.NguoiPhuTrachId).OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("fk_hoc_vien_nguoi_phu_trach_id");
            e.HasOne(x => x.TaiKhoan).WithMany()
                .HasForeignKey(x => x.TaiKhoanId).OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("fk_hoc_vien_tai_khoan_id");
            e.HasOne(x => x.TrinhDo).WithMany()
                .HasForeignKey(x => x.TrinhDoId).OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("fk_hoc_vien_trinh_do_id");
            e.HasIndex(x => x.MaHocVien).IsUnique().HasDatabaseName("uq_hoc_vien_ma_hoc_vien");
            e.HasIndex(x => x.TaiKhoanId, "uqf_hoc_vien_tai_khoan_id")
                .IsUnique().HasFilter("[tai_khoan_id] IS NOT NULL AND [deleted_at] IS NULL");
            e.HasIndex(x => x.NguoiPhuTrachId).HasDatabaseName("ix_hoc_vien_nguoi_phu_trach_id");
            e.HasIndex(x => x.TaiKhoanId, "ix_hoc_vien_tai_khoan_id");
            e.HasIndex(x => x.TrinhDoId).HasDatabaseName("ix_hoc_vien_trinh_do_id");
            e.HasQueryFilter(x => x.DeletedAt == null);
        });

        // 9. lich_ranh_hoc_vien
        builder.Entity<LichRanhHocVien>(e =>
        {
            e.ToTable("lich_ranh_hoc_vien", t =>
            {
                t.HasCheckConstraint("ck_lich_ranh_hoc_vien_thu", "thu BETWEEN 2 AND 8");
                t.HasCheckConstraint("ck_lich_ranh_hoc_vien_gio", "gio_ket_thuc > gio_bat_dau");
            });
            e.HasKey(x => x.Id).HasName("pk_lich_ranh_hoc_vien");
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.HocVienId).HasColumnName("hoc_vien_id");
            e.Property(x => x.Thu).HasColumnName("thu");
            e.Property(x => x.GioBatDau).HasColumnName("gio_bat_dau").HasColumnType("time(0)");
            e.Property(x => x.GioKetThuc).HasColumnName("gio_ket_thuc").HasColumnType("time(0)");
            e.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("datetime2(0)");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("datetime2(0)");
            e.HasOne(x => x.HocVien).WithMany()
                .HasForeignKey(x => x.HocVienId).OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_lich_ranh_hoc_vien_hoc_vien_id");
            e.HasIndex(x => new { x.HocVienId, x.Thu, x.GioBatDau })
                .IsUnique().HasDatabaseName("uq_lich_ranh_hoc_vien_hoc_vien_id_thu_gio_bat_dau");
            e.HasQueryFilter(x => x.HocVien.DeletedAt == null);
        });

        // 10. hop_dong
        builder.Entity<HopDong>(e =>
        {
            e.ToTable("hop_dong", t => t.HasCheckConstraint("ck_hop_dong_ngay",
                "ngay_ket_thuc IS NULL OR ngay_ket_thuc >= DATEADD(DAY, -1, ngay_bat_dau)"));
            e.HasKey(x => x.Id).HasName("pk_hop_dong");
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.MaHopDong).HasColumnName("ma_hop_dong").HasMaxLength(30).IsRequired();
            e.Property(x => x.HocVienId).HasColumnName("hoc_vien_id");
            e.Property(x => x.ChuongTrinhId)
                .HasColumnName("chuong_trinh_id");
            e.Property(x => x.HinhThucLoaiLopId).HasColumnName("hinh_thuc_loai_lop_id");
            e.Property(x => x.NgayBatDau).HasColumnName("ngay_bat_dau").HasColumnType("date");
            e.Property(x => x.NgayKetThuc).HasColumnName("ngay_ket_thuc").HasColumnType("date");
            e.Property(x => x.DeletedAt).HasColumnName("deleted_at").HasColumnType("datetime2(0)");
            e.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("datetime2(0)");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("datetime2(0)");
            e.HasOne(x => x.HocVien).WithMany()
                .HasForeignKey(x => x.HocVienId).OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("fk_hop_dong_hoc_vien_id");
            e.HasOne(x => x.HinhThucLoaiLop).WithMany()
                .HasForeignKey(x => x.HinhThucLoaiLopId).OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("fk_hop_dong_hinh_thuc_loai_lop_id");
            e.HasOne(x => x.ChuongTrinh)
                .WithMany()
                .HasForeignKey(x => x.ChuongTrinhId)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("fk_hop_dong_chuong_trinh_id");
            e.HasIndex(x => x.MaHopDong).IsUnique().HasDatabaseName("uq_hop_dong_ma_hop_dong");
            e.HasIndex(x => x.HocVienId, "uqf_hop_dong_hoc_vien_id")
                .IsUnique().HasFilter("[ngay_ket_thuc] IS NULL AND [deleted_at] IS NULL");
            e.HasIndex(x => x.HocVienId, "ix_hop_dong_hoc_vien_id");
            e.HasIndex(x => x.HinhThucLoaiLopId).HasDatabaseName("ix_hop_dong_hinh_thuc_loai_lop_id");
            e.HasIndex(x => x.ChuongTrinhId)
                .HasDatabaseName("ix_hop_dong_chuong_trinh_id");
            e.HasQueryFilter(x => x.DeletedAt == null);
        });

        // 11. so_cai_so_buoi (append-only ledger)
        builder.Entity<SoCaiSoBuoi>(e =>
        {
            e.ToTable("so_cai_so_buoi", t =>
            {
                t.HasCheckConstraint("ck_so_cai_so_buoi_loai_dong",
                    "loai_dong IN ('register', 'extend', 'adjust')");
                t.HasCheckConstraint("ck_so_cai_so_buoi_so_buoi",
                    "((loai_dong IN ('register', 'extend') AND so_buoi > 0) OR (loai_dong = 'adjust' AND so_buoi <> 0))");
                t.HasCheckConstraint("ck_so_cai_so_buoi_ly_do",
                    "loai_dong <> 'adjust' OR (ghi_chu IS NOT NULL AND LEN(LTRIM(RTRIM(ghi_chu))) > 0)");
                t.HasTrigger("trg_so_cai_so_buoi_chi_them");
                t.UseSqlOutputClause(false);
            });
            e.HasKey(x => x.Id).HasName("pk_so_cai_so_buoi");
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.HopDongId).HasColumnName("hop_dong_id");
            e.Property(x => x.NguoiGhiId).HasColumnName("nguoi_ghi_id");
            e.Property(x => x.LoaiDong).HasColumnName("loai_dong")
                .HasMaxLength(10).IsUnicode(false).IsRequired();
            e.Property(x => x.SoBuoi).HasColumnName("so_buoi");
            e.Property(x => x.NgayGhi).HasColumnName("ngay_ghi").HasColumnType("date");
            e.Property(x => x.GhiChu).HasColumnName("ghi_chu").HasMaxLength(500);
            e.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("datetime2(0)");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("datetime2(0)");
            e.HasOne(x => x.HopDong).WithMany()
                .HasForeignKey(x => x.HopDongId).OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("fk_so_cai_so_buoi_hop_dong_id");
            e.HasOne(x => x.NguoiGhi).WithMany()
                .HasForeignKey(x => x.NguoiGhiId).OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("fk_so_cai_so_buoi_nguoi_ghi_id");
            e.HasIndex(x => x.HopDongId).HasDatabaseName("ix_so_cai_so_buoi_hop_dong_id");
            e.HasIndex(x => x.NguoiGhiId).HasDatabaseName("ix_so_cai_so_buoi_nguoi_ghi_id");
        });

        // 12. ket_qua_danh_gia
        builder.Entity<KetQuaDanhGia>(e =>
        {
            e.ToTable("ket_qua_danh_gia", t =>
            {
                t.HasCheckConstraint("ck_ket_qua_danh_gia_loai", "loai IN ('entry', 'final')");
                t.HasCheckConstraint("ck_ket_qua_danh_gia_diem",
                    "diem_toi_da > 0 AND diem >= 0 AND diem <= diem_toi_da");
            });
            e.HasKey(x => x.Id).HasName("pk_ket_qua_danh_gia");
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.HocVienId).HasColumnName("hoc_vien_id");
            e.Property(x => x.TrinhDoId).HasColumnName("trinh_do_id");
            e.Property(x => x.NguoiGhiId).HasColumnName("nguoi_ghi_id");
            e.Property(x => x.Loai).HasColumnName("loai").HasMaxLength(10).IsUnicode(false).IsRequired();
            e.Property(x => x.NgayDanhGia).HasColumnName("ngay_danh_gia").HasColumnType("date");
            e.Property(x => x.Diem)
                .HasColumnName("diem")
                .HasColumnType("decimal(6,2)");
            e.Property(x => x.DiemToiDa)
                .HasColumnName("diem_toi_da")
                .HasColumnType("decimal(6,2)");
            e.Property(x => x.NhanXet).HasColumnName("nhan_xet").HasMaxLength(500);
            e.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("datetime2(0)");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("datetime2(0)");
            e.HasOne(x => x.HocVien).WithMany()
                .HasForeignKey(x => x.HocVienId).OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("fk_ket_qua_danh_gia_hoc_vien_id");
            e.HasOne(x => x.TrinhDo).WithMany()
                .HasForeignKey(x => x.TrinhDoId).OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("fk_ket_qua_danh_gia_trinh_do_id");
            e.HasOne(x => x.NguoiGhi).WithMany()
                .HasForeignKey(x => x.NguoiGhiId).OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("fk_ket_qua_danh_gia_nguoi_ghi_id");
            e.HasIndex(x => x.HocVienId).HasDatabaseName("ix_ket_qua_danh_gia_hoc_vien_id");
            e.HasIndex(x => x.TrinhDoId).HasDatabaseName("ix_ket_qua_danh_gia_trinh_do_id");
            e.HasIndex(x => x.NguoiGhiId).HasDatabaseName("ix_ket_qua_danh_gia_nguoi_ghi_id");
        });

        // 13. bai_hoc
        builder.Entity<BaiHoc>(e =>
        {
            e.ToTable("bai_hoc", t => t.HasCheckConstraint("ck_bai_hoc_so_thu_tu", "so_thu_tu > 0"));
            e.HasKey(x => x.Id).HasName("pk_bai_hoc");
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.TrinhDoId).HasColumnName("trinh_do_id");
            e.Property(x => x.SoThuTu).HasColumnName("so_thu_tu");
            e.Property(x => x.TenBai).HasColumnName("ten_bai").HasMaxLength(200).IsRequired();
            e.Property(x => x.NoiDungChuan).HasColumnName("noi_dung_chuan").HasColumnType("nvarchar(max)");
            e.Property(x => x.DeletedAt).HasColumnName("deleted_at").HasColumnType("datetime2(0)");
            e.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("datetime2(0)");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("datetime2(0)");
            e.Property(x => x.KyNangId)
              .HasColumnName("ky_nang_id")
              .IsRequired();
            e.HasOne(x => x.TrinhDo).WithMany()
                .HasForeignKey(x => x.TrinhDoId).OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("fk_bai_hoc_trinh_do_id");
            e.HasOne(x => x.KyNang)
              .WithMany()
              .HasForeignKey(x => x.KyNangId)
              .OnDelete(DeleteBehavior.NoAction)
              .HasConstraintName("fk_bai_hoc_ky_nang_id");
            e.HasIndex(x => new
            { x.TrinhDoId, x.KyNangId, x.SoThuTu })
                .IsUnique()
                .HasFilter("[deleted_at] IS NULL")
                .HasDatabaseName(
                    "uqf_bai_hoc_trinh_do_id_ky_nang_id_so_thu_tu");
            e.HasIndex(x => x.TrinhDoId).HasDatabaseName("ix_bai_hoc_trinh_do_id");
            e.HasIndex(x => x.KyNangId)
                .HasDatabaseName("ix_bai_hoc_ky_nang_id");
            e.HasQueryFilter(x => x.DeletedAt == null);
        });

        // 14. lop_hoc (no lop_truoc_id self-reference)
        builder.Entity<LopHoc>(e =>
        {
            e.ToTable("lop_hoc", t => t.HasCheckConstraint(
                "ck_lop_hoc_trang_thai", "trang_thai IN ('active', 'closed')"));
            e.HasKey(x => x.Id).HasName("pk_lop_hoc");
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.MaLop).HasColumnName("ma_lop").HasMaxLength(20).IsRequired();
            e.Property(x => x.TrinhDoId).HasColumnName("trinh_do_id");
            e.Property(x => x.HinhThucLoaiLopId).HasColumnName("hinh_thuc_loai_lop_id");
            e.Property(x => x.NgayBatDau).HasColumnName("ngay_bat_dau").HasColumnType("date");
            e.Property(x => x.TrangThai).HasColumnName("trang_thai")
                .HasMaxLength(10).IsUnicode(false).IsRequired().HasDefaultValue(TrangThaiLopHoc.Active);
            e.Property(x => x.NgayXacNhanLenTrinhDo).HasColumnName("ngay_xac_nhan_len_trinh_do")
                .HasColumnType("date");
            e.Property(x => x.DeletedAt).HasColumnName("deleted_at").HasColumnType("datetime2(0)");
            e.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("datetime2(0)");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("datetime2(0)");
            e.HasOne(x => x.TrinhDo).WithMany()
                .HasForeignKey(x => x.TrinhDoId).OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("fk_lop_hoc_trinh_do_id");
            e.HasOne(x => x.HinhThucLoaiLop).WithMany()
                .HasForeignKey(x => x.HinhThucLoaiLopId).OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("fk_lop_hoc_hinh_thuc_loai_lop_id");
            e.HasIndex(x => x.MaLop).IsUnique().HasDatabaseName("uq_lop_hoc_ma_lop");
            e.HasIndex(x => x.TrinhDoId).HasDatabaseName("ix_lop_hoc_trinh_do_id");
            e.HasIndex(x => x.HinhThucLoaiLopId).HasDatabaseName("ix_lop_hoc_hinh_thuc_loai_lop_id");
            e.HasQueryFilter(x => x.DeletedAt == null);
        });

        // 15. ca_hoc
        builder.Entity<CaHoc>(e =>
        {
            e.ToTable("ca_hoc", t =>
            {
                t.HasCheckConstraint("ck_ca_hoc_thu", "thu BETWEEN 2 AND 8");
                t.HasCheckConstraint("ck_ca_hoc_gio", "gio_ket_thuc > gio_bat_dau");
                t.HasTrigger("trg_ca_hoc_khoa_ky_nang");
            });
            e.HasKey(x => x.Id).HasName("pk_ca_hoc");
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.LopHocId).HasColumnName("lop_hoc_id");
            e.Property(x => x.Thu).HasColumnName("thu");
            e.Property(x => x.GioBatDau).HasColumnName("gio_bat_dau").HasColumnType("time(0)");
            e.Property(x => x.GioKetThuc).HasColumnName("gio_ket_thuc").HasColumnType("time(0)");
            e.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("datetime2(0)");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("datetime2(0)");
            e.Property(x => x.KyNangId)
            .HasColumnName("ky_nang_id")
            .IsRequired();
            e.HasOne(x => x.LopHoc).WithMany()
                .HasForeignKey(x => x.LopHocId).OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_ca_hoc_lop_hoc_id");
            e.HasOne(x => x.KyNang)
            .WithMany()
            .HasForeignKey(x => x.KyNangId)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("fk_ca_hoc_ky_nang_id");
            e.HasIndex(x => new { x.LopHocId, x.Thu, x.GioBatDau })
                .IsUnique().HasDatabaseName("uq_ca_hoc_lop_hoc_id_thu_gio_bat_dau");
            e.HasIndex(x => new { x.LopHocId, x.KyNangId })
            .IsUnique()
            .HasDatabaseName("uq_ca_hoc_lop_hoc_id_ky_nang_id");
            e.HasIndex(x => x.KyNangId)
                .HasDatabaseName("ix_ca_hoc_ky_nang_id");
            e.HasQueryFilter(x => x.LopHoc.DeletedAt == null);
        });

        // 16. thanh_vien_lop: preserve membership history
        builder.Entity<ThanhVienLop>(e =>
        {
            e.ToTable("thanh_vien_lop", t => t.HasCheckConstraint("ck_thanh_vien_lop_ngay",
                "ngay_ra IS NULL OR ngay_ra > ngay_vao"));
            e.HasKey(x => x.Id).HasName("pk_thanh_vien_lop");
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.HocVienId).HasColumnName("hoc_vien_id");
            e.Property(x => x.LopHocId).HasColumnName("lop_hoc_id");
            e.Property(x => x.NgayVao).HasColumnName("ngay_vao").HasColumnType("date");
            e.Property(x => x.NgayRa).HasColumnName("ngay_ra").HasColumnType("date");
            e.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("datetime2(0)");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("datetime2(0)");
            e.HasOne(x => x.HocVien).WithMany()
                .HasForeignKey(x => x.HocVienId).OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("fk_thanh_vien_lop_hoc_vien_id");
            e.HasOne(x => x.LopHoc).WithMany()
                .HasForeignKey(x => x.LopHocId).OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("fk_thanh_vien_lop_lop_hoc_id");
            e.HasIndex(x => new { x.HocVienId, x.NgayVao }).IsUnique()
                .HasDatabaseName("uq_thanh_vien_lop_hoc_vien_id_ngay_vao");
            e.HasIndex(x => x.HocVienId).IsUnique()
                .HasFilter("[ngay_ra] IS NULL").HasDatabaseName("uqf_thanh_vien_lop_hoc_vien_id");
            e.HasIndex(x => x.LopHocId).HasDatabaseName("ix_thanh_vien_lop_lop_hoc_id");
        });

        // 17. phan_cong_giang_day
        builder.Entity<PhanCongGiangDay>(e =>
        {
            e.ToTable("phan_cong_giang_day", t =>
            {
                t.HasCheckConstraint("ck_phan_cong_giang_day_vai_tro", "vai_tro IN ('teacher', 'assistant')");
                t.HasCheckConstraint("ck_phan_cong_giang_day_ngay",
                    "ngay_ket_thuc IS NULL OR ngay_ket_thuc >= DATEADD(DAY, -1, ngay_bat_dau)");
            });
            e.HasKey(x => x.Id).HasName("pk_phan_cong_giang_day");
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.LopHocId).HasColumnName("lop_hoc_id");
            e.Property(x => x.GiangVienId).HasColumnName("giang_vien_id");
            e.Property(x => x.VaiTro).HasColumnName("vai_tro")
                .HasMaxLength(10).IsUnicode(false).IsRequired();
            e.Property(x => x.NgayBatDau).HasColumnName("ngay_bat_dau").HasColumnType("date");
            e.Property(x => x.NgayKetThuc).HasColumnName("ngay_ket_thuc").HasColumnType("date");
            e.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("datetime2(0)");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("datetime2(0)");
            e.Property(x => x.KyNangId)
            .HasColumnName("ky_nang_id")
            .IsRequired();
            e.HasOne(x => x.LopHoc).WithMany()
                .HasForeignKey(x => x.LopHocId).OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("fk_phan_cong_giang_day_lop_hoc_id");
            e.HasOne(x => x.GiangVien).WithMany()
                .HasForeignKey(x => x.GiangVienId).OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("fk_phan_cong_giang_day_giang_vien_id");
            e.HasOne(x => x.KyNang)
            .WithMany()
            .HasForeignKey(x => x.KyNangId)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("fk_phan_cong_giang_day_ky_nang_id");
            e.HasIndex(x => new
            { x.LopHocId, x.KyNangId, x.VaiTro })
                .IsUnique()
                .HasFilter("[ngay_ket_thuc] IS NULL")
                .HasDatabaseName(
                    "uqf_phan_cong_giang_day_lop_hoc_id_ky_nang_id_vai_tro");
            e.HasIndex(x => x.LopHocId).HasDatabaseName("ix_phan_cong_giang_day_lop_hoc_id");
            e.HasIndex(x => x.GiangVienId).HasDatabaseName("ix_phan_cong_giang_day_giang_vien_id");
            e.HasIndex(x => x.KyNangId).HasDatabaseName("ix_phan_cong_giang_day_ky_nang_id");
            // Hide assignments belonging to a soft-deleted class.
            e.HasQueryFilter(x => x.LopHoc.DeletedAt == null);
        });

        // 18. buoi_hoc - ca goc thay cho lop_hoc_id
        builder.Entity<BuoiHoc>(e =>
        {
            e.ToTable("buoi_hoc", t =>
            {
                t.HasCheckConstraint("ck_buoi_hoc_loai_buoi", "loai_buoi IN ('regular', 'extra')");
                t.HasCheckConstraint("ck_buoi_hoc_trang_thai", "trang_thai IN ('pending', 'locked', 'cancelled')");
                t.HasCheckConstraint("ck_buoi_hoc_gio", "gio_ket_thuc > gio_bat_dau");
                t.HasCheckConstraint("ck_buoi_hoc_chot",
                    "((trang_thai = 'locked' AND thoi_diem_chot IS NOT NULL AND nguoi_chot_id IS NOT NULL) OR (trang_thai <> 'locked' AND thoi_diem_chot IS NULL AND nguoi_chot_id IS NULL))");
                t.HasCheckConstraint("ck_buoi_hoc_huy",
                    "((trang_thai = 'cancelled' AND ly_do_huy IS NOT NULL AND LEN(LTRIM(RTRIM(ly_do_huy))) > 0) OR (trang_thai <> 'cancelled' AND ly_do_huy IS NULL))");
                t.HasCheckConstraint("ck_buoi_hoc_online_thay", "hoc_online_thay = 0 OR phong_hoc_id IS NULL");
                t.HasCheckConstraint("ck_buoi_hoc_day_thay",
                    "gv_day_thay_id IS NULL OR ta_day_thay_id IS NULL OR gv_day_thay_id <> ta_day_thay_id");
            });
            e.HasKey(x => x.Id).HasName("pk_buoi_hoc");
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.CaHocId).HasColumnName("ca_hoc_id").IsRequired();
            e.Property(x => x.BaiHocId).HasColumnName("bai_hoc_id");
            e.Property(x => x.PhongHocId).HasColumnName("phong_hoc_id");
            e.Property(x => x.GvDayThayId).HasColumnName("gv_day_thay_id");
            e.Property(x => x.TaDayThayId).HasColumnName("ta_day_thay_id");
            e.Property(x => x.NguoiChotId).HasColumnName("nguoi_chot_id");
            e.Property(x => x.Ngay).HasColumnName("ngay").HasColumnType("date");
            e.Property(x => x.GioBatDau).HasColumnName("gio_bat_dau").HasColumnType("time(0)");
            e.Property(x => x.GioKetThuc).HasColumnName("gio_ket_thuc").HasColumnType("time(0)");
            e.Property(x => x.LoaiBuoi).HasColumnName("loai_buoi")
                .HasMaxLength(10).IsUnicode(false).IsRequired();
            e.Property(x => x.TrangThai).HasColumnName("trang_thai")
                .HasMaxLength(10).IsUnicode(false).IsRequired().HasDefaultValue(TrangThaiBuoiHoc.Pending);
            e.Property(x => x.LyDoHuy).HasColumnName("ly_do_huy").HasMaxLength(255);
            e.Property(x => x.HocOnlineThay).HasColumnName("hoc_online_thay");
            e.Property(x => x.GhiChu).HasColumnName("ghi_chu").HasMaxLength(500);
            e.Property(x => x.ThoiDiemChot).HasColumnName("thoi_diem_chot").HasColumnType("datetime2(0)");
            e.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("datetime2(0)");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("datetime2(0)");
            e.HasOne(x => x.CaGoc).WithMany(c => c.BuoiHocs)
                .HasForeignKey(x => x.CaHocId).OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("fk_buoi_hoc_ca_hoc_id");
            e.HasOne(x => x.BaiHoc).WithMany()
                .HasForeignKey(x => x.BaiHocId).OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("fk_buoi_hoc_bai_hoc_id");
            e.HasOne(x => x.PhongHoc).WithMany()
                .HasForeignKey(x => x.PhongHocId).OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("fk_buoi_hoc_phong_hoc_id");
            e.HasOne(x => x.GvDayThay).WithMany()
                .HasForeignKey(x => x.GvDayThayId).OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("fk_buoi_hoc_gv_day_thay_id");
            e.HasOne(x => x.TaDayThay).WithMany()
                .HasForeignKey(x => x.TaDayThayId).OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("fk_buoi_hoc_ta_day_thay_id");
            e.HasOne(x => x.NguoiChot).WithMany()
                .HasForeignKey(x => x.NguoiChotId).OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("fk_buoi_hoc_nguoi_chot_id");
            e.HasIndex(x => new { x.CaHocId, x.Ngay })
                .HasDatabaseName("ix_buoi_hoc_ca_hoc_id_ngay");
            e.HasIndex(x => x.BaiHocId).HasDatabaseName("ix_buoi_hoc_bai_hoc_id");
            e.HasIndex(x => x.PhongHocId).HasDatabaseName("ix_buoi_hoc_phong_hoc_id");
            e.HasIndex(x => x.GvDayThayId).HasDatabaseName("ix_buoi_hoc_gv_day_thay_id");
            e.HasIndex(x => x.TaDayThayId).HasDatabaseName("ix_buoi_hoc_ta_day_thay_id");
            e.HasIndex(x => x.NguoiChotId).HasDatabaseName("ix_buoi_hoc_nguoi_chot_id");
            // Hide sessions belonging to a soft-deleted class.
            e.HasQueryFilter(x => x.CaGoc.LopHoc.DeletedAt == null);
        });

        // 19. luot_tham_du: preserve D11-B target lesson and attendance history
        builder.Entity<LuotThamDu>(e =>
        {
            e.ToTable("luot_tham_du", t =>
            {
                t.HasCheckConstraint("ck_luot_tham_du_loai", "loai IN ('main', 'makeup')");
                t.HasCheckConstraint("ck_luot_tham_du_bai_muc_tieu", "loai = 'makeup' OR bai_hoc_muc_tieu_id IS NULL");
                t.HasCheckConstraint("ck_luot_tham_du_huy",
                    "deleted_at IS NULL OR (loai = 'makeup' AND co_mat IS NULL)");
                t.HasCheckConstraint("ck_luot_tham_du_diem", "diem_lam_bai IS NULL OR diem_lam_bai >= 0");
            });
            e.HasKey(x => x.Id).HasName("pk_luot_tham_du");
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.HocVienId).HasColumnName("hoc_vien_id");
            e.Property(x => x.BuoiHocId).HasColumnName("buoi_hoc_id");
            e.Property(x => x.BaiHocMucTieuId).HasColumnName("bai_hoc_muc_tieu_id");
            e.Property(x => x.Loai).HasColumnName("loai").HasMaxLength(10).IsUnicode(false).IsRequired();
            e.Property(x => x.CoMat).HasColumnName("co_mat");
            e.Property(x => x.NhanXet).HasColumnName("nhan_xet").HasMaxLength(1000);
            e.Property(x => x.DiemLamBai).HasColumnName("diem_lam_bai").HasColumnType("decimal(5,2)");
            e.Property(x => x.DeletedAt).HasColumnName("deleted_at").HasColumnType("datetime2(0)");
            e.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("datetime2(0)");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("datetime2(0)");
            e.HasOne(x => x.HocVien).WithMany()
                .HasForeignKey(x => x.HocVienId).OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("fk_luot_tham_du_hoc_vien_id");
            e.HasOne(x => x.BuoiHoc).WithMany()
                .HasForeignKey(x => x.BuoiHocId).OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("fk_luot_tham_du_buoi_hoc_id");
            e.HasOne(x => x.BaiHocMucTieu).WithMany()
                .HasForeignKey(x => x.BaiHocMucTieuId).OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("fk_luot_tham_du_bai_hoc_muc_tieu_id");
            e.HasIndex(x => new { x.HocVienId, x.BuoiHocId }).IsUnique()
                .HasFilter("[deleted_at] IS NULL")
                .HasDatabaseName("uqf_luot_tham_du_hoc_vien_id_buoi_hoc_id");
            e.HasIndex(x => x.HocVienId).HasDatabaseName("ix_luot_tham_du_hoc_vien_id");
            e.HasIndex(x => x.BuoiHocId).HasDatabaseName("ix_luot_tham_du_buoi_hoc_id");
            e.HasIndex(x => x.BaiHocMucTieuId).HasDatabaseName("ix_luot_tham_du_bai_hoc_muc_tieu_id");
            e.HasQueryFilter(x => x.DeletedAt == null);
        });

        // 20. canh_bao
        builder.Entity<CanhBao>(e =>
        {
            e.ToTable("canh_bao", t =>
            {
                t.HasCheckConstraint("ck_canh_bao_loai", "loai IN ('absence', 'low_balance')");
                t.HasCheckConstraint("ck_canh_bao_trang_thai", "trang_thai IN ('open', 'handled', 'auto_closed')");
                t.HasCheckConstraint("ck_canh_bao_xu_ly",
                    "(((trang_thai = 'handled') AND (nguoi_xu_ly_id IS NOT NULL)) OR (NOT (trang_thai = 'handled') AND NOT (nguoi_xu_ly_id IS NOT NULL)))");
                t.HasCheckConstraint("ck_canh_bao_thoi_diem",
                    "(((trang_thai = 'open') AND (thoi_diem_xu_ly IS NULL)) OR (NOT (trang_thai = 'open') AND NOT (thoi_diem_xu_ly IS NULL)))");
            });
            e.HasKey(x => x.Id).HasName("pk_canh_bao");
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.HocVienId).HasColumnName("hoc_vien_id");
            e.Property(x => x.BuoiHocId).HasColumnName("buoi_hoc_id");
            e.Property(x => x.NguoiXuLyId).HasColumnName("nguoi_xu_ly_id");
            e.Property(x => x.Loai).HasColumnName("loai").HasMaxLength(12).IsUnicode(false).IsRequired();
            e.Property(x => x.TrangThai).HasColumnName("trang_thai")
                .HasMaxLength(12).IsUnicode(false).IsRequired().HasDefaultValue(TrangThaiCanhBao.Open);
            e.Property(x => x.ThoiDiemTao).HasColumnName("thoi_diem_tao")
                .HasColumnType("datetime2(0)").HasDefaultValueSql("SYSDATETIME()");
            e.Property(x => x.ThoiDiemXuLy).HasColumnName("thoi_diem_xu_ly")
                .HasColumnType("datetime2(0)");
            e.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("datetime2(0)");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("datetime2(0)");
            e.HasOne(x => x.HocVien).WithMany()
                .HasForeignKey(x => x.HocVienId).OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("fk_canh_bao_hoc_vien_id");
            e.HasOne(x => x.BuoiHoc).WithMany()
                .HasForeignKey(x => x.BuoiHocId).OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("fk_canh_bao_buoi_hoc_id");
            e.HasOne(x => x.NguoiXuLy).WithMany()
                .HasForeignKey(x => x.NguoiXuLyId).OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("fk_canh_bao_nguoi_xu_ly_id");
            e.HasIndex(x => x.HocVienId).HasDatabaseName("ix_canh_bao_hoc_vien_id");
            e.HasIndex(x => x.BuoiHocId).HasDatabaseName("ix_canh_bao_buoi_hoc_id");
            e.HasIndex(x => x.NguoiXuLyId).HasDatabaseName("ix_canh_bao_nguoi_xu_ly_id");
        });

        // 21. nhat_ky_thao_tac (append-only audit trail)
        builder.Entity<NhatKyThaoTac>(e =>
        {
            e.ToTable("nhat_ky_thao_tac", t =>
            {
                t.HasCheckConstraint("ck_nhat_ky_thao_tac_chi_tiet",
                    "chi_tiet IS NULL OR ISJSON(chi_tiet) = 1");
                t.HasTrigger("trg_nhat_ky_thao_tac_chi_them");
                t.UseSqlOutputClause(false);
            });
            e.HasKey(x => x.Id).HasName("pk_nhat_ky_thao_tac");
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.NguoiThucHienId).HasColumnName("nguoi_thuc_hien_id");
            e.Property(x => x.HanhDong).HasColumnName("hanh_dong").HasMaxLength(100).IsRequired();
            e.Property(x => x.DoiTuong).HasColumnName("doi_tuong")
                .HasMaxLength(50).IsUnicode(false).IsRequired();
            e.Property(x => x.MaDoiTuong).HasColumnName("ma_doi_tuong").HasMaxLength(64).IsRequired();
            e.Property(x => x.ThoiDiem).HasColumnName("thoi_diem")
                .HasColumnType("datetime2(0)").HasDefaultValueSql("SYSDATETIME()");
            e.Property(x => x.ChiTiet).HasColumnName("chi_tiet").HasColumnType("nvarchar(max)");
            e.HasOne(x => x.NguoiThucHien).WithMany()
                .HasForeignKey(x => x.NguoiThucHienId).OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("fk_nhat_ky_thao_tac_nguoi_thuc_hien_id");
            e.HasIndex(x => x.NguoiThucHienId)
                .HasDatabaseName("ix_nhat_ky_thao_tac_nguoi_thuc_hien_id");
        });
    }
}
