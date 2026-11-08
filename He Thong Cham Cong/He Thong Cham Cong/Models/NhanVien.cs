using System;
using System.Collections.Generic;

namespace He_Thong_Cham_Cong.Models;

public partial class NhanVien
{
    public string MaNv { get; set; } = null!;

    public string MaPb { get; set; } = null!;

    public string HoTen { get; set; } = null!;

    public DateTime NgaySinh { get; set; }

    public string Email { get; set; } = null!;

    public string? DiaChi { get; set; }

    public string Sdt { get; set; } = null!;

    public string? MaCv { get; set; }

    public string? GioiTinh { get; set; }

    public virtual ICollection<KhieuNai> KhieuNaiManvNavigations { get; set; } = new List<KhieuNai>();

    public virtual ICollection<KhieuNai> KhieuNaiNguoiDuyetNavigations { get; set; } = new List<KhieuNai>();

    public virtual ICollection<KhuonMat> KhuonMats { get; set; } = new List<KhuonMat>();

    public virtual ChucVu? MaCvNavigation { get; set; }

    public virtual ICollection<PhanCong> PhanCongs { get; set; } = new List<PhanCong>();

    public virtual TaiKhoan? TaiKhoan { get; set; }
}
