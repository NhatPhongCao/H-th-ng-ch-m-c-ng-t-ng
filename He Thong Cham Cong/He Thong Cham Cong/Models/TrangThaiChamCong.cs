using System;
using System.Collections.Generic;

namespace He_Thong_Cham_Cong.Models;

public partial class TrangThaiChamCong
{
    public int MaTrangThai { get; set; }

    public string TrangThai { get; set; } = null!;

    public virtual ICollection<LichSuChamCong> LichSuChamCongs { get; set; } = new List<LichSuChamCong>();
}
