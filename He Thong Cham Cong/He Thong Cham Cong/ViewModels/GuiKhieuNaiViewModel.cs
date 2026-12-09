using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
namespace He_Thong_Cham_Cong.ViewModels
{
    public class GuiKhieuNaiViewModel
    {
        [Required]
        public string MaNv { get; set; } = null!;
        [Required]
        public DateOnly NgayChamCong { get; set; }
        [Required]
        public string MaCa { get; set; } = null!;
        [Required(ErrorMessage = "Vui lòng nhập lý do khiếu nại.")]
        [StringLength(500, ErrorMessage = "Lý do không được vượt quá 500 ký tự.")]
        public string LyDo { get; set; } = null!;

        [Display(Name = "Ảnh / Tài liệu minh chứng")]
        public IFormFile? FileMinhChung { get; set; }
    }
}
