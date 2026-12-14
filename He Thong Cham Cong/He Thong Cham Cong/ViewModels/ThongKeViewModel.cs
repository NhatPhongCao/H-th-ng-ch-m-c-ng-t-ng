using Microsoft.AspNetCore.Mvc.Rendering;

namespace He_Thong_Cham_Cong.ViewModels
{
    public class ThongKeViewModel
    {
        public int Thang { get; set; }
        public int Nam { get; set; }
        public string? MaPb { get; set; }
        public bool HienCotPhongBan { get; set; }
        public List<SelectListItem> DanhSachPhongBan { get; set; } = new();
        public List<ThongKeNhanVienViewModel> DanhSachNhanVien { get; set; } = new();

        public int TongLuotPhanCong { get; set; }
        public int TongLuotDiLam { get; set; }
        public int TongLuotNghiPhep { get; set; }
        public int TongLuotThieuChamCong { get; set; }
        public int TongLuotDiMuon { get; set; }
        public int TongLuotVeSom { get; set; }
        public decimal TongSoGioLam { get; set; }
    }

    public class ThongKeNhanVienViewModel
    {
        public string MaNv { get; set; } = string.Empty;
        public string HoTen { get; set; } = string.Empty;
        public string TenPhongBan { get; set; } = "Chưa phân phòng";
        public int LuotPhanCong { get; set; }
        public int LuotDiLam { get; set; }
        public int LuotNghiPhep { get; set; }
        public int LuotThieuChamCong { get; set; }
        public int LuotDiMuon { get; set; }
        public int LuotVeSom { get; set; }
        public decimal TongSoGioLam { get; set; }
    }
}
