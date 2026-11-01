namespace He_Thong_Cham_Cong.Models
{
    public class CVectorKhuonMat
    {
        public int MaVector { get; set; }

        public string MaNv { get; set; } = null!;

        public string Vector { get; set; } = null!;

        public DateTime NgayTao { get; set; } 

        public virtual NhanVien MaNvNavigation { get; set; } = null!;
        public static VectorKhuonMat ChuyenDoi(CVectorKhuonMat vector)
        {
            return new VectorKhuonMat
            {
                MaVector = vector.MaVector,
                MaNv = vector.MaNv,
                NgayTao = vector.NgayTao,
                Vector = vector.Vector
            };
        }
    }
 
 }
