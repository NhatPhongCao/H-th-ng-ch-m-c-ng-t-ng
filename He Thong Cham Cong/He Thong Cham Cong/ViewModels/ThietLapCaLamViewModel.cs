using System.ComponentModel.DataAnnotations;
using He_Thong_Cham_Cong.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace He_Thong_Cham_Cong.ViewModels;

public class ThietLapCaLamViewModel
{
    [Required(ErrorMessage = "Vui lòng chọn ca làm.")]
    public string? MaCa { get; set; }
    
    [Required(ErrorMessage = "Vui lòng chọn ngày bắt đầu.")]
    [DataType(DataType.Date)]
    public DateTime? NgayBatDau { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn ngày kết thúc.")]
    [DataType(DataType.Date)]
    public DateTime? NgayKetThuc { get; set; }

    public List<string> MaNhanViens { get; set; } = [];

    public IEnumerable<SelectListItem> DanhSachCa { get; set; } = [];

    public List<NhanVien> DanhSachNhanVien { get; set; } = [];

    public bool DaTaiDanhSachNhanVien { get; set; }
}
