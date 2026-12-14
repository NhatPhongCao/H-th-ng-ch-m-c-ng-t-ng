namespace He_Thong_Cham_Cong.Models;

public partial class DonNghiPhep
{
    public string MaDonNghi { get; set; } = null!;

    public string MaNv { get; set; } = null!;

    public DateOnly NgayBatDau { get; set; }

    public DateOnly NgayKetThuc { get; set; }

    public string LyDo { get; set; } = null!;

    public long? TrangThai { get; set; }

    public string? NguoiDuyet { get; set; }

    public DateOnly NgayGui { get; set; }

    public virtual NhanVien MaNvNavigation { get; set; } = null!;

    public virtual NhanVien? NguoiDuyetNavigation { get; set; }
}
