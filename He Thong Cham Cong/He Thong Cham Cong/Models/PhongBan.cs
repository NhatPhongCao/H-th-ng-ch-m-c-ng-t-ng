using System;
using System.Collections.Generic;

namespace He_Thong_Cham_Cong.Models;

public partial class PhongBan
{
    public string MaPb { get; set; } = null!;

    public string TenPhongBan { get; set; } = null!;

    public string? MaTruongPhong { get; set; }

    public virtual NhanVien? MaTruongPhongNavigation { get; set; }

    public virtual ICollection<NhanVien> NhanViens { get; set; } = new List<NhanVien>();
}
