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

    public bool GioiTinh { get; set; }

    public string? MaCa { get; set; }

    public virtual ICollection<LichSuChamCong> LichSuChamCongs { get; set; } = new List<LichSuChamCong>();

    public virtual CaLamViec? MaCaNavigation { get; set; }

    public virtual PhongBan MaPbNavigation { get; set; } = null!;

    public virtual ICollection<PhongBan> PhongBans { get; set; } = new List<PhongBan>();

    public virtual TaiKhoan? TaiKhoan { get; set; }

    public virtual ICollection<VectorKhuonMat> VectorKhuonMats { get; set; } = new List<VectorKhuonMat>();
}
