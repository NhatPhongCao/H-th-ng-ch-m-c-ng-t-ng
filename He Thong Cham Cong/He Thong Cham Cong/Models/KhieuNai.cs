using System;
using System.Collections.Generic;

namespace He_Thong_Cham_Cong.Models;

public partial class KhieuNai
{
    public int Makn { get; set; }

    public string Manv { get; set; } = null!;

    public DateOnly NgayLamViec { get; set; }

    public string Maca { get; set; } = null!;

    public string LyDo { get; set; } = null!;

    public string? MinhChung { get; set; }

    public bool? TrangThaiDuyet { get; set; }

    public string? NguoiDuyet { get; set; }

    public virtual LichSuChamCong LichSuChamCong { get; set; } = null!;

    public virtual NhanVien ManvNavigation { get; set; } = null!;

    public virtual NhanVien? NguoiDuyetNavigation { get; set; }
}
