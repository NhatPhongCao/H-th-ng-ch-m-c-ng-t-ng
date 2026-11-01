namespace He_Thong_Cham_Cong.Models
{
    public class CNhanVien
    {
        public string MaNv { get; set; } = null!;

        public string MaPb { get; set; } = null!;

        public string HoTen { get; set; } = null!;

        public DateTime NgaySinh { get; set; }

        public string Email { get; set; } = null!;

        public string? DiaChi { get; set; }

        public string Sdt { get; set; } = null!;

        public bool GioiTinh { get; set; }
        public string? MaCa { get; set; }

        public static NhanVien ChuyenDoi(CNhanVien nhanVien)
        {
            return new NhanVien
            {
                MaNv = nhanVien.MaNv,
                HoTen = nhanVien.HoTen,
                NgaySinh = nhanVien.NgaySinh,
                GioiTinh = nhanVien.GioiTinh,
                Email = nhanVien.Email,
                MaPb = nhanVien.MaPb,
                Sdt = nhanVien.Sdt,
                DiaChi = nhanVien.DiaChi,
                MaCa = nhanVien.MaCa
            };
        }
        public static CNhanVien ChuyenDoi(NhanVien nhanVien)
        {
            return new CNhanVien
            {
                MaNv = nhanVien.MaNv,
                HoTen = nhanVien.HoTen,
                NgaySinh = nhanVien.NgaySinh,
                GioiTinh = nhanVien.GioiTinh,
                Email = nhanVien.Email,
                MaPb = nhanVien.MaPb,
                Sdt = nhanVien.Sdt,
                DiaChi = nhanVien.DiaChi,
                MaCa = nhanVien.MaCa
            };
        }
    }
}
