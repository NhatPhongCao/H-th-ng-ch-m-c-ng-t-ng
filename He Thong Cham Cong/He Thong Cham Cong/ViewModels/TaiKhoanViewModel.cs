using System.ComponentModel.DataAnnotations;

namespace He_Thong_Cham_Cong.ViewModels
{
    public class TaiKhoanViewModel
    {
        
      
        public string MaNv { get; set; } = null!;
        [Display(Name = "Mật khẩu hiện tại")]
        [Required(ErrorMessage = "Vui lòng nhập {0}")]
        public string MatKhau { get; set; } = null!;
        [Display(Name = "Mật khẩu mới")]
        [Required(ErrorMessage = "{0} không được để trống và không được giống mật khẩu cũ")]
        public string MatKhauMoi { get; set; } = null!;
        
        [Display(Name = "Xác nhận mật khẩu mới")]
        [Required(ErrorMessage = "vui lòng nhập {0}")]
        [Compare("MatKhauMoi", ErrorMessage = "Mật khẩu xác nhận không khớp")]
        public string MatKhauMoiXacNhan { get; set; } = null!;
    }
}
