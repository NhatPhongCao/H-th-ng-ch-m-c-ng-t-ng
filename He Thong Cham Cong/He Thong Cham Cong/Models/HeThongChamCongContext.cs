using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace He_Thong_Cham_Cong.Models;

public partial class HeThongChamCongContext : DbContext
{
    public HeThongChamCongContext()
    {
    }

    public HeThongChamCongContext(DbContextOptions<HeThongChamCongContext> options)
        : base(options)
    {
    }

    public virtual DbSet<CaLamViec> CaLamViecs { get; set; }

    public virtual DbSet<ChucVu> ChucVus { get; set; }

    public virtual DbSet<KhieuNai> KhieuNais { get; set; }

    public virtual DbSet<DonNghiPhep> DonNghiPheps { get; set; }

    public virtual DbSet<KhuonMat> KhuonMats { get; set; }

    public virtual DbSet<LichSuChamCong> LichSuChamCongs { get; set; }

    public virtual DbSet<NhanVien> NhanViens { get; set; }

    public virtual DbSet<PhongBan> PhongBans { get; set; }

    public virtual DbSet<PhanCong> PhanCongs { get; set; }

    public virtual DbSet<TaiKhoan> TaiKhoans { get; set; }

    public virtual DbSet<TrangThaiChamCong> TrangThaiChamCongs { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            optionsBuilder.UseSqlServer("Server=.;Database=HeThongChamCong;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true");
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CaLamViec>(entity =>
        {
            entity.HasKey(e => e.MaCa).HasName("PK__Ca_Lam_V__27258E7B5A5DEF58");

            entity.ToTable("Ca_Lam_Viec");

            entity.Property(e => e.MaCa)
                .HasMaxLength(5)
                .IsUnicode(false);
        });

        modelBuilder.Entity<ChucVu>(entity =>
        {
            entity.HasKey(e => e.MaCv);

            entity.ToTable("Chuc_Vu");

            entity.Property(e => e.MaCv)
                .HasMaxLength(5)
                .IsUnicode(false)
                .HasColumnName("MaCV");
            entity.Property(e => e.ChucVu1)
                .HasMaxLength(50)
                .HasColumnName("ChucVu");
        });

        modelBuilder.Entity<KhieuNai>(entity =>
        {
            entity.HasKey(e => e.Makn);

            entity.ToTable("Khieu_Nai");

            entity.Property(e => e.Maca)
                .HasMaxLength(5)
                .IsUnicode(false);
            entity.Property(e => e.Manv)
                .HasMaxLength(5)
                .IsUnicode(false);
            entity.Property(e => e.MinhChung).HasMaxLength(255);
            entity.Property(e => e.NguoiDuyet)
                .HasMaxLength(5)
                .IsUnicode(false);

            entity.HasOne(d => d.ManvNavigation).WithMany(p => p.KhieuNaiManvNavigations)
                .HasForeignKey(d => d.Manv)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Khieu_Nai_Nhan_Vien");

            entity.HasOne(d => d.NguoiDuyetNavigation).WithMany(p => p.KhieuNaiNguoiDuyetNavigations)
                .HasForeignKey(d => d.NguoiDuyet)
                .HasConstraintName("FK_Khieu_Nai_Nhan_Vien1");

            entity.HasOne(d => d.LichSuChamCong).WithMany(p => p.KhieuNais)
                .HasForeignKey(d => new { d.Manv, d.NgayLamViec })
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Khieu_Nai_Lich_Su_Cham_Cong");
        });

        modelBuilder.Entity<DonNghiPhep>(entity =>
        {
            entity.HasKey(e => e.MaDonNghi);

            entity.ToTable("DonNghiPhep");

            entity.Property(e => e.MaDonNghi)
                .HasMaxLength(5)
                .IsUnicode(false);
            entity.Property(e => e.MaNv)
                .HasMaxLength(5)
                .IsUnicode(false)
                .HasColumnName("MaNV");
            entity.Property(e => e.NguoiDuyet)
                .HasMaxLength(5)
                .IsUnicode(false);
            entity.Property(e => e.NgayBatDau).HasColumnType("date");
            entity.Property(e => e.NgayKetThuc).HasColumnType("date");
            entity.Property(e => e.NgayGui).HasColumnType("date");
            entity.Property(e => e.LyDo).HasMaxLength(255);

            entity.HasOne(e => e.NguoiDuyetNavigation)
                .WithMany(nv => nv.DonNghiPhepNguoiDuyet)
                .HasForeignKey(e => e.NguoiDuyet)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_DonNghiPhep_Nhan_Vien");

            entity.HasOne(e => e.MaNvNavigation)
                .WithMany(nv => nv.DonNghiPhepNguoiGui)
                .HasForeignKey(e => e.MaNv)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_DonNghiPhep_Nhan_Vien1");
        });

        modelBuilder.Entity<KhuonMat>(entity =>
        {
            entity.HasKey(e => e.MaVector).HasName("PK__Vector_K__14346DAD7D536A19");

            entity.ToTable("Khuon_Mat");

            entity.Property(e => e.MaNv)
                .HasMaxLength(5)
                .IsUnicode(false)
                .HasColumnName("MaNV");
            entity.Property(e => e.NgayTao).HasColumnType("datetime");

            entity.HasOne(d => d.MaNvNavigation).WithMany(p => p.KhuonMats)
                .HasForeignKey(d => d.MaNv)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Vector_Khuon_Mat_Nhan_Vien");
        });

        modelBuilder.Entity<LichSuChamCong>(entity =>
        {
            entity.HasKey(e => new { e.MaNv, e.NgayLamViec });

            entity.ToTable("Lich_Su_Cham_Cong");

            entity.Property(e => e.MaNv)
                .HasMaxLength(5)
                .IsUnicode(false)
                .HasColumnName("MaNV");
            entity.Property(e => e.GhiChu).HasMaxLength(255);
            entity.Property(e => e.MaCa)
                .HasMaxLength(5)
                .IsUnicode(false);
            entity.Property(e => e.SoGioLam).HasPrecision(5, 1);
            entity.Property(e => e.ThoiGianRaThucTe).HasColumnType("datetime");
            entity.Property(e => e.ThoiGianVaoThucTe).HasColumnType("datetime");

            entity.HasOne(d => d.TrangThaiNavigation).WithMany(p => p.LichSuChamCongs)
                .HasForeignKey(d => d.TrangThai)
                .HasConstraintName("FK_Lich_Su_Cham_Cong_TrangThaiChamCong");

            entity.HasOne(d => d.PhanCong).WithMany(p => p.LichSuChamCongs)
                .HasForeignKey(d => new { d.MaNv, d.MaCa, d.NgayLamViec })
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Lich_Su_Cham_Cong_Phan_Cong_Ca");
        });

        modelBuilder.Entity<NhanVien>(entity =>
        {
            entity.HasKey(e => e.MaNv).HasName("PK__Nhan_Vie__2725D70A3A4F37C7");

            entity.ToTable("Nhan_Vien");

            entity.Property(e => e.MaNv)
                .HasMaxLength(5)
                .IsUnicode(false)
                .HasColumnName("MaNV");
            entity.Property(e => e.DiaChi).HasMaxLength(70);
            entity.Property(e => e.Email).HasMaxLength(50);
            entity.Property(e => e.GioiTinh).HasMaxLength(5);
            entity.Property(e => e.HoTen).HasMaxLength(50);
            entity.Property(e => e.NgaySinh).HasColumnType("datetime");
            entity.Property(e => e.Sdt)
                .HasMaxLength(10)
                .IsUnicode(false)
                .HasColumnName("SDT");
            entity.Property(e => e.MaPb)
                .HasMaxLength(5)
                .IsUnicode(false)
                .HasColumnName("MaPB");

            entity.HasOne(d => d.MaPbNavigation)
                .WithMany(p => p.NhanViens)
                .HasForeignKey(d => d.MaPb)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<PhongBan>(entity =>
        {
            entity.HasKey(e => e.MaPb);

            entity.ToTable("Phong_Ban");

            entity.HasIndex(e => e.TruongPhong)
                .IsUnique()
                .HasDatabaseName("UX_Phong_Ban_TruongPhong")
                .HasFilter("[TruongPhong] IS NOT NULL");

            entity.Property(e => e.MaPb)
                .HasMaxLength(5)
                .IsUnicode(false)
                .HasColumnName("MaPB");
            entity.Property(e => e.TenPb)
                .HasMaxLength(100)
                .HasColumnName("TenPB");
            entity.Property(e => e.MoTa).HasMaxLength(255);
            entity.Property(e => e.TruongPhong)
                .HasMaxLength(5)
                .IsUnicode(false);
            entity.Property(e => e.Soluong).HasColumnName("Soluong");

            entity.HasOne(d => d.TruongPhongNavigation)
                .WithOne()
                .HasForeignKey<PhongBan>(d => d.TruongPhong)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<PhanCong>(entity =>
        {
            entity.HasKey(e => new { e.Manv, e.MaCa, e.NgayLamViec }).HasName("PK_Phan_Cong_Ca");

            entity.HasIndex(e => new { e.Manv, e.NgayLamViec })
                .IsUnique()
                .HasDatabaseName("UX_Phan_Cong_Manv_NgayLamViec");

            entity.ToTable("Phan_Cong");

            entity.Property(e => e.Manv)
                .HasMaxLength(5)
                .IsUnicode(false);
            entity.Property(e => e.MaCa)
                .HasMaxLength(5)
                .IsUnicode(false);

            entity.HasOne(d => d.MaCaNavigation).WithMany(p => p.PhanCongs)
                .HasForeignKey(d => d.MaCa)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PhanCong_CaLamViec");

            entity.HasOne(d => d.ManvNavigation).WithMany(p => p.PhanCongs)
                .HasForeignKey(d => d.Manv)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Phan_Cong_Ca_Nhan_Vien");
        });

        modelBuilder.Entity<TaiKhoan>(entity =>
        {
            entity.HasKey(e => e.MaNv).HasName("PK__Tai_Khoa__2725D70A1E57F18A");

            entity.ToTable("Tai_Khoan");

            entity.Property(e => e.MaNv)
                .HasMaxLength(5)
                .IsUnicode(false)
                .HasColumnName("MaNV");
            entity.Property(e => e.MaCv)
                .HasMaxLength(5)
                .IsUnicode(false)
                .HasColumnName("MaCV");
            entity.Property(e => e.MatKhau)
                .HasMaxLength(20)
                .IsUnicode(false);

            entity.HasOne(d => d.MaCvNavigation).WithMany(p => p.TaiKhoans)
                .HasForeignKey(d => d.MaCv)
                .HasConstraintName("FK_Tai_Khoan_Nhan_Vien");

            entity.HasOne(d => d.MaNvNavigation).WithOne(p => p.TaiKhoan)
                .HasForeignKey<TaiKhoan>(d => d.MaNv)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Tai_Khoan_Nhan_Vien1");
        });

        modelBuilder.Entity<TrangThaiChamCong>(entity =>
        {
            entity.HasKey(e => e.MaTrangThai);

            entity.ToTable("TrangThaiChamCong");

            entity.Property(e => e.MaTrangThai).ValueGeneratedNever();
            entity.Property(e => e.TrangThai).HasMaxLength(50);
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
