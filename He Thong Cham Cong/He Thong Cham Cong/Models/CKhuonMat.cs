namespace He_Thong_Cham_Cong.Models
{
    public class CKhuonMat
    {
        public int MaVector { get; set; }

        public string MaNv { get; set; } = null!;

        public string Vector { get; set; } = null!;

        public DateTime NgayTao { get; set; }

        public static KhuonMat ChuyenDoi(CKhuonMat vector)
        {
            return new KhuonMat
            {
                MaVector = vector.MaVector,
                MaNv = vector.MaNv,
                NgayTao = vector.NgayTao,
                Vector = vector.Vector
            };
        }
    }
 
 }
