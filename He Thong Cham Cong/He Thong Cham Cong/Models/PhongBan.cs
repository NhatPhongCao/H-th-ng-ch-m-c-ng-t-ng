namespace He_Thong_Cham_Cong.Models
{
    public class PhongBan
    {
        public string MaPb { get; set; } = null!;
        public string TenPb { get; set; } = null!;
        public string? MoTa { get; set; }
        public string? TruongPhong { get; set; }
        public int? Soluong { get; set; }
        public virtual ICollection<NhanVien> NhanViens { get; set; } = new List<NhanVien>();
        public virtual NhanVien? TruongPhongNavigation { get; set; }
    }
}
