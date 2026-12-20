using Emgu.CV;
using Emgu.CV.Structure;
using Emgu.CV.CvEnum;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace He_Thong_Cham_Cong.Service
{
    public class FaceService : IDisposable
    {
        private readonly CascadeClassifier nhanDien;
        private bool _daGiaiPhong;

        public FaceService(IWebHostEnvironment env)
            : this(Path.Combine(env.WebRootPath, "models", "haarcascade_frontalface_default.xml"))
        {
        }

        public FaceService(string duongDanXML)
        {
            if (!File.Exists(duongDanXML))
            {
                throw new FileNotFoundException($"Không tìm thấy file mô hình Haar Cascade tại đường dẫn: {duongDanXML}");
            }
            nhanDien = new CascadeClassifier(duongDanXML);
        }

        public string TrichXuatVector(IFormFile file)
        {
            if (file is null || file.Length == 0)
            {
                throw new ArgumentException("Vui lòng cung cấp ảnh hợp lệ.", nameof(file));
            }

            using var boNho = new MemoryStream();
            file.CopyTo(boNho);
            using var maTranAnh = new Mat();
            CvInvoke.Imdecode(boNho.ToArray(), ImreadModes.AnyColor, maTranAnh);
            if (maTranAnh.IsEmpty)
            {
                throw new ArgumentException("Không thể đọc dữ liệu ảnh được gửi lên.", nameof(file));
            }

            return TrichXuatVector(maTranAnh);
        }

        public string TrichXuatVector(Mat maTranAnh)
        {
            if (maTranAnh is null || maTranAnh.IsEmpty)
            {
                throw new ArgumentException("Không thể đọc dữ liệu ảnh được gửi lên.", nameof(maTranAnh));
            }

            using var anhXam = new Mat();
            CvInvoke.CvtColor(maTranAnh, anhXam, ColorConversion.Bgr2Gray);
            Rectangle[] cacKhuonMat = nhanDien.DetectMultiScale(
                anhXam,
                scaleFactor: 1.1,
                minNeighbors: 4,
                minSize: new Size(30, 30));

            if (cacKhuonMat.Length == 0)
            {
                throw new InvalidOperationException("Không tìm thấy khuôn mặt trong ảnh.");
            }

            Rectangle khuonMatLonNhat = cacKhuonMat
                .OrderByDescending(khuonMat => khuonMat.Width * khuonMat.Height)
                .First();

            using var vungKhuonMat = new Mat(anhXam, khuonMatLonNhat);
            using var anhChuanHoa = new Mat();
            CvInvoke.Resize(vungKhuonMat, anhChuanHoa, new Size(32, 32), interpolation: Inter.Cubic);
            var vector = new float[32 * 32];
            var hangAnh = new byte[32];

            for (int y = 0; y < 32; y++)
            {
                IntPtr diaChiHang = IntPtr.Add(anhChuanHoa.DataPointer, checked((int)(y * anhChuanHoa.Step)));
                Marshal.Copy(diaChiHang, hangAnh, 0, hangAnh.Length);
                for (int x = 0; x < 32; x++)
                {
                    vector[y * 32 + x] = hangAnh[x] / 255.0f;
                }
            }

            return JsonSerializer.Serialize(vector);
        }

        public double? TinhDoTuongDong(string? vectorDaLuu, string vectorMoi)
        {
            if (string.IsNullOrWhiteSpace(vectorDaLuu) || string.IsNullOrWhiteSpace(vectorMoi))
            {
                return null;
            }

            float[]? daLuu;
            float[]? moi;
            try
            {
                daLuu = JsonSerializer.Deserialize<float[]>(vectorDaLuu);
                moi = JsonSerializer.Deserialize<float[]>(vectorMoi);
            }
            catch (JsonException)
            {
                return null;
            }

            if (daLuu is null || moi is null || daLuu.Length == 0 || daLuu.Length != moi.Length)
            {
                return null;
            }

            double tongSaiKhac = 0;
            for (int i = 0; i < daLuu.Length; i++)
            {
                if (!float.IsFinite(daLuu[i]) || !float.IsFinite(moi[i]))
                {
                    return null;
                }

                tongSaiKhac += Math.Abs(daLuu[i] - moi[i]);
            }

            return Math.Clamp((1.0 - tongSaiKhac / daLuu.Length) * 100.0, 0.0, 100.0);
        }

        public void Dispose()
        {
            if (_daGiaiPhong)
            {
                return;
            }

            _daGiaiPhong = true;
            nhanDien.Dispose();
            GC.SuppressFinalize(this);
        }
    }
}
