using System;
using System.Collections.Generic;

namespace He_Thong_Cham_Cong.Models;

public partial class ChucVu
{
    public int MaChucVu { get; set; }

    public string ChucVu1 { get; set; } = null!;

    public virtual ICollection<TaiKhoan> TaiKhoans { get; set; } = new List<TaiKhoan>();
}
