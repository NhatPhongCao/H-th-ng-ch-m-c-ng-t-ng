using System;
using System.Collections.Generic;

namespace He_Thong_Cham_Cong.Models;

public partial class PhanCong
{
    public string Manv { get; set; } = null!;

    public string MaCa { get; set; } = null!;

    public DateOnly NgayLamViec { get; set; }

    public virtual ICollection<LichSuChamCong> LichSuChamCongs { get; set; } = new List<LichSuChamCong>();

    public virtual CaLamViec MaCaNavigation { get; set; } = null!;

    public virtual NhanVien ManvNavigation { get; set; } = null!;
}
