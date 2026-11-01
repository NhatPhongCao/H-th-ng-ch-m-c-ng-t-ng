using System;
using System.Collections.Generic;

namespace He_Thong_Cham_Cong.Models;

public partial class TaiKhoan
{
    public string MaNv { get; set; } = null!;

    public string TaiKhoan1 { get; set; } = null!;

    public string MatKhau { get; set; } = null!;

    public string TrangThai { get; set; } = null!;

    public int MaChucVu { get; set; }

    public virtual ChucVu MaChucVuNavigation { get; set; } = null!;

    public virtual NhanVien MaNvNavigation { get; set; } = null!;
}
