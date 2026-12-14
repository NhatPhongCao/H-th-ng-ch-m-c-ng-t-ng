using System;
using System.Collections.Generic;

namespace He_Thong_Cham_Cong.Models;

public partial class LichSuChamCong
{
    public string MaNv { get; set; } = null!;

    public DateOnly NgayLamViec { get; set; }

    public DateTime? ThoiGianVaoThucTe { get; set; }

    public DateTime? ThoiGianRaThucTe { get; set; }

    public decimal? SoGioLam { get; set; }

    public string MaCa { get; set; } = null!;

    public string? GhiChu { get; set; }

    public int? TrangThai { get; set; }

    public virtual ICollection<KhieuNai> KhieuNais { get; set; } = new List<KhieuNai>();

    public virtual PhanCong PhanCong { get; set; } = null!;

    public virtual TrangThaiChamCong? TrangThaiNavigation { get; set; }
}
