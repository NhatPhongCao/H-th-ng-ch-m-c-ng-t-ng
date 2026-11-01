using System;
using System.Collections.Generic;

namespace He_Thong_Cham_Cong.Models;

public partial class LichSuChamCong
{
    public string MaNv { get; set; } = null!;

    public DateOnly NgayChamCong { get; set; }

    public DateTime ThoiGianVaoThucTe { get; set; }

    public DateTime? ThoiGianRaThucTe { get; set; }

    public int? SoGioLam { get; set; }

    public string CaLamViec { get; set; } = null!;

    public int SoGioTangCa { get; set; }

    public int MaTrangThai { get; set; }

    public string? GhiChu { get; set; }

    public virtual CaLamViec CaLamViecNavigation { get; set; } = null!;

    public virtual NhanVien MaNvNavigation { get; set; } = null!;

    public virtual TrangThaiChamCong MaTrangThaiNavigation { get; set; } = null!;
}
