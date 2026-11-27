using System;
using System.Collections.Generic;

namespace He_Thong_Cham_Cong.Models;

public partial class ChucVu
{
    public string MaCv { get; set; } = null!;

    public string ChucVu1 { get; set; } = null!;

    public int? Soluong { get; set; }

    public virtual ICollection<TaiKhoan> TaiKhoans { get; set; } = new List<TaiKhoan>();
}
