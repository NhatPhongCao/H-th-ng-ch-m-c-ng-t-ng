using System.ComponentModel.DataAnnotations;
using He_Thong_Cham_Cong.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace He_Thong_Cham_Cong.ViewModels;

public class TaoNhatKyChamCongViewModel
{
    [Required(ErrorMessage = "Vui lòng chọn nhân viên.")]
    public string? MaNv { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn ca làm.")]
    public string? MaCa { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn ngày làm việc.")]
    [DataType(DataType.Date)]
    public DateTime? NgayLamViec { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập giờ vào.")]
    [DataType(DataType.DateTime)]
    public DateTime? ThoiGianVaoThucTe { get; set; }

    [DataType(DataType.DateTime)]
    public DateTime? ThoiGianRaThucTe { get; set; }

    [Range(1, 5, ErrorMessage = "Trạng thái không hợp lệ.")]
    public int TrangThai { get; set; } = (int)AttendanceStatus.OnTime;

    [MaxLength(255, ErrorMessage = "Ghi chú không được vượt quá 255 ký tự.")]
    public string? GhiChu { get; set; }

    public IEnumerable<SelectListItem> DanhSachNhanVien { get; set; } = [];
    public IEnumerable<SelectListItem> DanhSachCa { get; set; } = [];
    public IEnumerable<SelectListItem> DanhSachTrangThai { get; set; } = [];
}

public class ChamCongThuCongTheoCaViewModel
{
    [Required(ErrorMessage = "Vui lòng chọn ngày làm việc.")]
    [DataType(DataType.Date)]
    public DateTime? NgayLamViec { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn ca làm.")]
    public string? MaCa { get; set; }

    public List<string> MaNhanViens { get; set; } = [];

    public IEnumerable<SelectListItem> DanhSachCa { get; set; } = [];
    public List<NhanVienChamCongThuCongItemViewModel> DanhSachNhanVien { get; set; } = [];
    public bool DaTaiDanhSachNhanVien { get; set; }
}

public class NhanVienChamCongThuCongItemViewModel
{
    public string MaNv { get; set; } = string.Empty;
    public string HoTen { get; set; } = string.Empty;
    public bool DaChamCong { get; set; }
    public bool DaChamCongRa { get; set; }
    public bool DuocChon { get; set; }
}

public class SuaNhatKyChamCongViewModel
{
    public string MaNv { get; set; } = string.Empty;
    public DateOnly NgayLamViec { get; set; }
    public string HoTen { get; set; } = string.Empty;
    public string MaCa { get; set; } = string.Empty;
    public DateTime ThoiGianVaoThucTe { get; set; }
    public DateTime? ThoiGianRaThucTe { get; set; }

    [Range(1, 5, ErrorMessage = "Trạng thái không hợp lệ.")]
    public int TrangThai { get; set; }

    [MaxLength(255, ErrorMessage = "Ghi chú không được vượt quá 255 ký tự.")]
    public string? GhiChu { get; set; }

    public IEnumerable<SelectListItem> DanhSachTrangThai { get; set; } = [];
}
