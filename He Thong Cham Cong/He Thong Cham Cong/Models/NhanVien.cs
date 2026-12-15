using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace He_Thong_Cham_Cong.Models;

public partial class NhanVien
{
    [Display(Name = "Mã nhân viên")]
    [Required(ErrorMessage = "Mã nhân viên không được để trống")]
    public string MaNv { get; set; } = null!;

    [Display(Name = "Họ tên")]
    [Required(ErrorMessage = "Họ tên không được để trống")]
    public string HoTen { get; set; } = null!;

    [Display(Name = "Ngày sinh")]
    [Required(ErrorMessage = "Ngày sinh không được để trống")]
    public DateTime NgaySinh { get; set; }
    
    [Display(Name = "Email")]
    [Required(ErrorMessage = "Email không được để trống")]
    public string Email { get; set; } = null!;

    [Display(Name = "Địa chỉ")]
    public string? DiaChi { get; set; }

    [Display(Name = "Số điện thoại")]
    [Required(ErrorMessage = "Số điện thoại không được để trống")]
    public string Sdt { get; set; } = null!;

    [Display(Name = "Giới tính")]
    [Required(ErrorMessage = "Vui lòng chọn giới tính")]
    public string? GioiTinh { get; set; }

    public virtual ICollection<KhieuNai> KhieuNaiManvNavigations { get; set; } = new List<KhieuNai>();

    public virtual ICollection<KhieuNai> KhieuNaiNguoiDuyetNavigations { get; set; } = new List<KhieuNai>();

    public virtual ICollection<DonNghiPhep> DonNghiPhepNguoiGui { get; set; } = new List<DonNghiPhep>();

    public virtual ICollection<DonNghiPhep> DonNghiPhepNguoiDuyet { get; set; } = new List<DonNghiPhep>();

    public virtual ICollection<KhuonMat> KhuonMats { get; set; } = new List<KhuonMat>();

    public virtual ICollection<PhanCong> PhanCongs { get; set; } = new List<PhanCong>();
    [Display(Name = "Mã phòng ban")]
    [Required(ErrorMessage = "Vui lòng chọn mã phòng ban")]
    public string? MaPb { get; set; }
    public virtual PhongBan? MaPbNavigation { get; set; }

    public virtual TaiKhoan? TaiKhoan { get; set; }
}
