using System;
using System.Collections.Generic;

namespace He_Thong_Cham_Cong.Models;

public partial class VectorKhuonMat
{
    public int MaVector { get; set; }

    public string MaNv { get; set; } = null!;

    public string Vector { get; set; } = null!;

    public DateTime NgayTao { get; set; }

    public virtual NhanVien MaNvNavigation { get; set; } = null!;
}
