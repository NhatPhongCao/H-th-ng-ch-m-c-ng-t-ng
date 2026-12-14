using System.Collections.Generic;
using He_Thong_Cham_Cong.Models;

namespace He_Thong_Cham_Cong.ViewModels
{

    public class LichSuChamCongThangViewModel
    {
        public string MaNv { get; set; } = string.Empty;
        public string HoTen { get; set; } = string.Empty;
        public int Thang { get; set; }
        public int Nam { get; set; }

        // Thống kê tổng quan trong tháng
        public int TongSoNgayCong { get; set; }
        public int SoLanDiMuon { get; set; }
        public int SoLanVeSom { get; set; }
        public decimal TongSoGioLam { get; set; }

        // Danh sách nhật ký chi tiết
        public List<LichSuChamCong> DanhSachChamCong { get; set; } = new();
    }
}
