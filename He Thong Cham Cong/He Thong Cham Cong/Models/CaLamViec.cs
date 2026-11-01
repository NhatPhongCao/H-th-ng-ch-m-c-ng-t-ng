using System;
using System.Collections.Generic;

namespace He_Thong_Cham_Cong.Models;

public partial class CaLamViec
{
    public string MaCa { get; set; } = null!;

    public TimeOnly GioBatDau { get; set; }

    public TimeOnly GioKetThuc { get; set; }

    public virtual ICollection<LichSuChamCong> LichSuChamCongs { get; set; } = new List<LichSuChamCong>();

    public virtual ICollection<NhanVien> NhanViens { get; set; } = new List<NhanVien>();
}
