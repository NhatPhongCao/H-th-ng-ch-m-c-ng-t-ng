using System;
using System.Collections.Generic;

namespace He_Thong_Cham_Cong.Models;

public partial class NhanVien
{
    public string MaNv { get; set; } = null!;

    public string HoTen { get; set; } = null!;

    public DateTime NgaySinh { get; set; }

    public string Email { get; set; } = null!;

    public string? DiaChi { get; set; }

    public string Sdt { get; set; } = null!;

    public string? GioiTinh { get; set; }

    public virtual ICollection<KhieuNai> KhieuNaiManvNavigations { get; set; } = new List<KhieuNai>();

    public virtual ICollection<KhieuNai> KhieuNaiNguoiDuyetNavigations { get; set; } = new List<KhieuNai>();

    public virtual ICollection<DonNghiPhep> DonNghiPhepNguoiGui { get; set; } = new List<DonNghiPhep>();

    public virtual ICollection<DonNghiPhep> DonNghiPhepNguoiDuyet { get; set; } = new List<DonNghiPhep>();

    public virtual ICollection<KhuonMat> KhuonMats { get; set; } = new List<KhuonMat>();

    public virtual ICollection<PhanCong> PhanCongs { get; set; } = new List<PhanCong>();
    public string? MaPb { get; set; }
    public virtual PhongBan? MaPbNavigation { get; set; }

    public virtual TaiKhoan? TaiKhoan { get; set; }
}
