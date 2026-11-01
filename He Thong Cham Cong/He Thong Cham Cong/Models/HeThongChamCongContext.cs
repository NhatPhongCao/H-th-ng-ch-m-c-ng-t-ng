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

    public virtual DbSet<LichSuChamCong> LichSuChamCongs { get; set; }

    public virtual DbSet<NhanVien> NhanViens { get; set; }

    public virtual DbSet<PhongBan> PhongBans { get; set; }

    public virtual DbSet<TaiKhoan> TaiKhoans { get; set; }

    public virtual DbSet<TrangThaiChamCong> TrangThaiChamCongs { get; set; }

    public virtual DbSet<VectorKhuonMat> VectorKhuonMats { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
#warning To protect potentially sensitive information in your connection string, you should move it out of source code. You can avoid scaffolding the connection string by using the Name= syntax to read it from configuration - see https://go.microsoft.com/fwlink/?linkid=2131148. For more guidance on storing connection strings, see https://go.microsoft.com/fwlink/?LinkId=723263.
        => optionsBuilder.UseSqlServer("Data Source=DESKTOP-A89VCHM;Initial Catalog=HeThongChamCong;Integrated Security=True;Encrypt=False");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CaLamViec>(entity =>
        {
            entity.HasKey(e => e.MaCa).HasName("PK__Ca_Lam_V__27258E7B52D4F26E");

            entity.ToTable("Ca_Lam_Viec");

            entity.Property(e => e.MaCa)
                .HasMaxLength(5)
                .IsUnicode(false);
        });

        modelBuilder.Entity<ChucVu>(entity =>
        {
            entity.HasKey(e => e.MaChucVu).HasName("PK__Chuc_Vu__D463953342F8704B");

            entity.ToTable("Chuc_Vu");

            entity.Property(e => e.ChucVu1)
                .HasMaxLength(20)
                .HasColumnName("Chuc_Vu");
        });

        modelBuilder.Entity<LichSuChamCong>(entity =>
        {
            entity.HasKey(e => new { e.MaNv, e.NgayChamCong }).HasName("PK__Lich_Su___B80B19CA6D03732D");

            entity.ToTable("Lich_Su_Cham_Cong");

            entity.Property(e => e.MaNv)
                .HasMaxLength(5)
                .IsUnicode(false)
                .HasColumnName("MaNV");
            entity.Property(e => e.CaLamViec)
                .HasMaxLength(5)
                .IsUnicode(false);
            entity.Property(e => e.GhiChu).HasMaxLength(255);
            entity.Property(e => e.ThoiGianRaThucTe).HasColumnType("datetime");
            entity.Property(e => e.ThoiGianVaoThucTe).HasColumnType("datetime");

            entity.HasOne(d => d.CaLamViecNavigation).WithMany(p => p.LichSuChamCongs)
                .HasForeignKey(d => d.CaLamViec)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Lich_Su_Cham_Cong_Ca_Lam_Viec");

            entity.HasOne(d => d.MaNvNavigation).WithMany(p => p.LichSuChamCongs)
                .HasForeignKey(d => d.MaNv)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Lich_Su_Cham_Cong_Nhan_Vien");

            entity.HasOne(d => d.MaTrangThaiNavigation).WithMany(p => p.LichSuChamCongs)
                .HasForeignKey(d => d.MaTrangThai)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Lich_Su_Cham_Cong_Trang_Thai_Cham_Cong");
        });

        modelBuilder.Entity<NhanVien>(entity =>
        {
            entity.HasKey(e => e.MaNv).HasName("PK__Nhan_Vie__2725D70A0EFEB443");

            entity.ToTable("Nhan_Vien");

            entity.Property(e => e.MaNv)
                .HasMaxLength(5)
                .IsUnicode(false)
                .HasColumnName("MaNV");
            entity.Property(e => e.DiaChi).HasMaxLength(70);
            entity.Property(e => e.Email).HasMaxLength(50);
            entity.Property(e => e.HoTen).HasMaxLength(50);
            entity.Property(e => e.MaCa)
                .HasMaxLength(5)
                .IsUnicode(false);
            entity.Property(e => e.MaPb)
                .HasMaxLength(5)
                .IsUnicode(false)
                .HasColumnName("MaPB");
            entity.Property(e => e.Sdt)
                .HasMaxLength(10)
                .IsUnicode(false)
                .HasColumnName("SDT");

            entity.HasOne(d => d.MaCaNavigation).WithMany(p => p.NhanViens)
                .HasForeignKey(d => d.MaCa)
                .HasConstraintName("FK_Nhan_Vien_Ca_Lam_Viec");

            entity.HasOne(d => d.MaPbNavigation).WithMany(p => p.NhanViens)
                .HasForeignKey(d => d.MaPb)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_NhanVien_PhongBan");
        });

        modelBuilder.Entity<PhongBan>(entity =>
        {
            entity.HasKey(e => e.MaPb).HasName("PK__Phong_Ba__2725E7E4C12E1165");

            entity.ToTable("Phong_Ban");

            entity.Property(e => e.MaPb)
                .HasMaxLength(5)
                .IsUnicode(false)
                .HasColumnName("MaPB");
            entity.Property(e => e.MaTruongPhong)
                .HasMaxLength(5)
                .IsUnicode(false);
            entity.Property(e => e.TenPhongBan).HasMaxLength(50);

            entity.HasOne(d => d.MaTruongPhongNavigation).WithMany(p => p.PhongBans)
                .HasForeignKey(d => d.MaTruongPhong)
                .HasConstraintName("FK_Phong_Ban_Nhan_Vien");
        });

        modelBuilder.Entity<TaiKhoan>(entity =>
        {
            entity.HasKey(e => e.MaNv).HasName("PK__Tai_Khoa__2725D70AEAE64AF1");

            entity.ToTable("Tai_Khoan");

            entity.Property(e => e.MaNv)
                .HasMaxLength(5)
                .IsUnicode(false)
                .HasColumnName("MaNV");
            entity.Property(e => e.MatKhau)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.TaiKhoan1)
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasColumnName("TaiKhoan");
            entity.Property(e => e.TrangThai).HasMaxLength(20);

            entity.HasOne(d => d.MaChucVuNavigation).WithMany(p => p.TaiKhoans)
                .HasForeignKey(d => d.MaChucVu)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Tai_Khoan_Chuc_Vu");

            entity.HasOne(d => d.MaNvNavigation).WithOne(p => p.TaiKhoan)
                .HasForeignKey<TaiKhoan>(d => d.MaNv)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Tai_Khoan_Nhan_Vien");
        });

        modelBuilder.Entity<TrangThaiChamCong>(entity =>
        {
            entity.HasKey(e => e.MaTrangThai).HasName("PK__Trang_Th__AADE4138C0581C5A");

            entity.ToTable("Trang_Thai_Cham_Cong");

            entity.Property(e => e.TrangThai).HasMaxLength(50);
        });

        modelBuilder.Entity<VectorKhuonMat>(entity =>
        {
            entity.HasKey(e => e.MaVector).HasName("PK__Vector_K__14346DAD537F8EDD");

            entity.ToTable("Vector_Khuon_Mat");

            entity.Property(e => e.MaNv)
                .HasMaxLength(5)
                .IsUnicode(false)
                .HasColumnName("MaNV");
            entity.Property(e => e.NgayTao).HasColumnType("datetime");

            entity.HasOne(d => d.MaNvNavigation).WithMany(p => p.VectorKhuonMats)
                .HasForeignKey(d => d.MaNv)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Vector_Khuon_Mat_Nhan_Vien");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
