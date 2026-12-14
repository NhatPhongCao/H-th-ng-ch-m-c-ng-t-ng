using System.ComponentModel.DataAnnotations;

namespace He_Thong_Cham_Cong.ViewModels;

public class TaoDonNghiPhepViewModel
{
    [Required(ErrorMessage = "Vui lòng chọn ngày bắt đầu.")]
    [DataType(DataType.Date)]
    public DateOnly? NgayBatDau { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn ngày kết thúc.")]
    [DataType(DataType.Date)]
    public DateOnly? NgayKetThuc { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập lý do nghỉ.")]
    [StringLength(255, ErrorMessage = "Lý do không được vượt quá 255 ký tự.")]
    public string LyDo { get; set; } = string.Empty;
}
