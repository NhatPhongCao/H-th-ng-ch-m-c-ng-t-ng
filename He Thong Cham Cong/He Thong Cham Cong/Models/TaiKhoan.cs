using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System;
using System.Collections.Generic;

namespace He_Thong_Cham_Cong.Models;

public partial class TaiKhoan
{
    public string MaNv { get; set; } = null!;

    public string MatKhau { get; set; } = null!;

    public string? MaCv { get; set; }

    public int? TrangThai { get; set; }
    [ValidateNever]
    public virtual ChucVu? MaCvNavigation { get; set; }
    [ValidateNever]
    public virtual NhanVien MaNvNavigation { get; set; } = null!;
}
