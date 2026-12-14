using System.ComponentModel.DataAnnotations;

namespace He_Thong_Cham_Cong.Models
{
    public class PhongBan
    {
        [Required(ErrorMessage = "Vui lòng nhập mã phòng ban.")]
        [StringLength(5, ErrorMessage = "Mã phòng ban tối đa 5 ký tự.")]
        public string MaPb { get; set; } = null!;

        [Required(ErrorMessage = "Vui lòng nhập tên phòng ban.")]
        [StringLength(100, ErrorMessage = "Tên phòng ban tối đa 100 ký tự.")]
        public string TenPb { get; set; } = null!;

        [StringLength(255, ErrorMessage = "Mô tả tối đa 255 ký tự.")]
        public string? MoTa { get; set; }
        public string? TruongPhong { get; set; }
        public int? Soluong { get; set; }
        public virtual ICollection<NhanVien> NhanViens { get; set; } = new List<NhanVien>();
        public virtual NhanVien? TruongPhongNavigation { get; set; }
    }
}
