using System.Diagnostics;
using System.Drawing;
using System.ComponentModel;
using Emgu.CV;
using He_Thong_Cham_Cong.Models;
using He_Thong_Cham_Cong.Service;
using Microsoft.EntityFrameworkCore;

namespace Camera;

public partial class CameraForm : Form
{
    private const double NguongNhanDien = 75.0;
    private static readonly TimeSpan ThoiGianChoPhepVaoSom = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan ThoiGianChoPhepDiMuon = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan ThoiGianChoPhepVeSom = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan ChuKyLamMoiKhuonMat = TimeSpan.FromSeconds(30);
    private readonly SemaphoreSlim _khoaNhanDien = new(1, 1);
    private readonly Stopwatch _dongHoNhanDien = Stopwatch.StartNew();
    private readonly Stopwatch _dongHoLamMoiKhuonMat = Stopwatch.StartNew();
    private readonly Dictionary<string, DateTime> _lanDaXuLy = [];
    private List<KhuonMat> _khuonMats = [];
    private VideoCapture? _cameraBatLuong;
    private FaceService? _dichVuKhuonMat;
    private bool _dangDong;

    public CameraForm()
    {
        InitializeComponent();
        Load += CameraForm_Load;
        FormClosing += CameraForm_FormClosing;
    }

    private async void CameraForm_Load(object? sender, EventArgs e)
    {
        if (DesignMode || LicenseManager.UsageMode == LicenseUsageMode.Designtime)
        {
            return;
        }

        DongHo.Interval = 1000;
        DongHo.Tick += DongHo_Tick;
        DongHo.Start();

        try
        {
            string duongDanModel = Path.Combine(AppContext.BaseDirectory, "models", "haarcascade_frontalface_default.xml");
            _dichVuKhuonMat = new FaceService(duongDanModel);
            await NapKhuonMatAsync();
            KhoiTaoCamera();
        }
        catch (Exception loi)
        {
            CapNhatThongTin("", "", "");
            CapNhatThongBao($"Không thể khởi tạo: {loi.Message}", Color.Red);
        }
    }

    private async Task NapKhuonMatAsync()
    {
        await using var db = new HeThongChamCongContext();
        _khuonMats = await db.KhuonMats
            .AsNoTracking()
            .Include(km => km.MaNvNavigation)
            .Where(km => km.MaNvNavigation != null)
            .ToListAsync();

        if (_khuonMats.Count == 0)
        {
            CapNhatThongBao("Chưa có dữ liệu khuôn mặt trong cơ sở dữ liệu.", Color.DarkOrange);
        }
    }

    private void KhoiTaoCamera()
    {
        try
        {
            _cameraBatLuong = new VideoCapture(0);
            _cameraBatLuong.ImageGrabbed += XuLyKhungHinhTuCamera;
            _cameraBatLuong.Start();
            CapNhatThongBao("Đang quét camera real-time...", Color.Blue);
        }
        catch (Exception loi)
        {
            CapNhatThongBao($"Lỗi kết nối camera: {loi.Message}", Color.Red);
        }
    }

    private void XuLyKhungHinhTuCamera(object? sender, EventArgs e)
    {
        if (_dangDong || IsDisposed || _cameraBatLuong is null || _cameraBatLuong.Ptr == IntPtr.Zero)
        {
            return;
        }

        try
        {
            using var khungHinh = new Mat();
            _cameraBatLuong.Retrieve(khungHinh);
            if (khungHinh.IsEmpty)
            {
                return;
            }

            HienThiKhungHinh(khungHinh);
            if (_dongHoNhanDien.Elapsed < TimeSpan.FromMilliseconds(700) || !_khoaNhanDien.Wait(0))
            {
                return;
            }

            _dongHoNhanDien.Restart();
            Mat khungHinhNhanDien = khungHinh.Clone();
            _ = NhanDienVaChamCongAsync(khungHinhNhanDien);
        }
        catch (ObjectDisposedException)
        {
        }
        catch (Exception loi)
        {
            CapNhatThongBao($"Lỗi đọc khung hình: {loi.Message}", Color.Red);
        }
    }

    private void HienThiKhungHinh(Mat khungHinh)
    {
        if (IsDisposed || !IsHandleCreated) return;

        // Chuyển trực tiếp Mat sang Bitmap (bỏ phần Graphics.DrawImage thủ công gây ngốn RAM)
        Bitmap anhMoi = khungHinh.ToBitmap();

        BeginInvoke(() =>
        {
            if (IsDisposed || CameraPic.IsDisposed)
            {
                anhMoi.Dispose();
                return;
            }

            // GIẢI PHÓNG BITMAP CŨ: Tránh tình trạng tích tụ hàng trăm Image trong bộ nhớ
            var anhCu = CameraPic.Image;
            CameraPic.Image = anhMoi;
            anhCu?.Dispose();
        });
    }

    private async Task NhanDienVaChamCongAsync(Mat khungHinh)
    {
        try
        {
            if (_dangDong || _dichVuKhuonMat is null || _khuonMats.Count == 0)
            {
                return;
            }

            string vectorMoi = _dichVuKhuonMat.TrichXuatVector(khungHinh);
            var ketQua = _khuonMats
                .Select(km => new
                {
                    KhuonMat = km,
                    DoTuongDong = _dichVuKhuonMat.TinhDoTuongDong(km.Vector, vectorMoi)
                })
                .Where(x => x.DoTuongDong.HasValue)
                .OrderByDescending(x => x.DoTuongDong)
                .FirstOrDefault();

            if (ketQua is null || !ketQua.DoTuongDong.HasValue || ketQua.DoTuongDong.Value < NguongNhanDien)
            {
                CapNhatThongBao("Không nhận diện được nhân viên.", Color.DarkOrange);
                return;
            }

            double doTuongDong = ketQua.DoTuongDong.Value;
            string maNv = ketQua.KhuonMat.MaNv;
            DateTime thoiGianCham = DateTime.Now;
            if (_lanDaXuLy.TryGetValue(maNv, out DateTime lanTruoc) && thoiGianCham - lanTruoc < TimeSpan.FromSeconds(8))
            {
                return;
            }

            _lanDaXuLy[maNv] = thoiGianCham;
            await GhiNhanChamCongAsync(maNv, ketQua.KhuonMat.MaNvNavigation.HoTen, doTuongDong, thoiGianCham);
        }
        catch (ObjectDisposedException)
        {
        }
        catch (InvalidOperationException)
        {
            CapNhatThongBao("Không tìm thấy khuôn mặt trong khung hình.", Color.DarkOrange);
        }
        catch (Exception loi)
        {
            CapNhatThongBao($"Lỗi nhận diện: {loi.Message}", Color.Red);
        }
        finally
        {
            khungHinh.Dispose();
            try
            {
                _khoaNhanDien.Release();
            }
            catch (ObjectDisposedException)
            {
            }
        }
    }

    private async Task GhiNhanChamCongAsync(string maNv, string hoTen, double doTuongDong, DateTime thoiGianCham)
    {
        await using var db = new HeThongChamCongContext();

        // -------------------------------------------------------------
        // 0. KIỂM TRA TRẠNG THÁI TÀI KHOẢN (CHẶN TÀI KHOẢN BỊ KHÓA)
        // -------------------------------------------------------------
        var taiKhoan = await db.TaiKhoans
            .AsNoTracking()
            .FirstOrDefaultAsync(tk => tk.MaNv == maNv);

        if (taiKhoan is null || taiKhoan.TrangThai != 1)
        {
            CapNhatThongTin($"Nhân viên: {hoTen} ({maNv})", "Trạng thái: TÀI KHOẢN BỊ KHÓA", $"Độ tương đồng: {doTuongDong:F1}%");
            CapNhatThongBao($"{hoTen}: Tài khoản đã bị khóa, không thể chấm công.", Color.Red);
            return;
        }

        // -------------------------------------------------------------
        // 1. XỬ LÝ CHẤM RA (CHECK-OUT)
        // -------------------------------------------------------------
        var nhatKyMo = await db.LichSuChamCongs
            .Include(ls => ls.PhanCong).ThenInclude(pc => pc.MaCaNavigation)
            .Where(ls => ls.MaNv == maNv && ls.ThoiGianVaoThucTe.HasValue &&
                ls.ThoiGianRaThucTe == null && ls.TrangThai != (int)AttendanceStatus.Leave)
            .OrderByDescending(ls => ls.NgayLamViec)
            .FirstOrDefaultAsync();     

        if (nhatKyMo?.PhanCong?.MaCaNavigation is not null)
        {
            var khoangCa = LayKhoangCa(nhatKyMo.PhanCong);

            // SỬA LỖI: Cho phép chấm ra từ sau khi vào ca 30 phút đến 4 tiếng sau khi ca kết thúc (tăng ca/về trễ)
            if (thoiGianCham >= khoangCa.Start.AddMinutes(30) && thoiGianCham <= khoangCa.End.AddHours(4))
            {
                nhatKyMo.ThoiGianRaThucTe = thoiGianCham;
                DateTime thoiGianVao = nhatKyMo.ThoiGianVaoThucTe!.Value;
                double soGioLamTron = Math.Ceiling((thoiGianCham - thoiGianVao).TotalMinutes / 30) * 0.5;
                nhatKyMo.SoGioLam = (decimal)Math.Max(0, soGioLamTron);
                nhatKyMo.TrangThai = (int)TinhTrangThai(nhatKyMo.PhanCong, thoiGianVao, thoiGianCham);
                nhatKyMo.GhiChu = $"Chấm công tự động";
                await db.SaveChangesAsync();

                CapNhatThongTin($"Nhân viên: {hoTen} ({maNv})", $"Ca: {nhatKyMo.MaCa} - ĐÃ CHẤM RA", $"Độ tương đồng: {doTuongDong:F1}%");
                CapNhatThongBao("Chấm ra thành công.", Color.Green);
                return;
            }
        }

        // -------------------------------------------------------------
        // 2. XỬ LÝ CHẤM VÀO (CHECK-IN) CA MỚI
        // -------------------------------------------------------------
        DateOnly ngayHienTai = DateOnly.FromDateTime(thoiGianCham);
        var nhatKyHomNay = await db.LichSuChamCongs
            .AsNoTracking()
            .FirstOrDefaultAsync(ls => ls.MaNv == maNv && ls.NgayLamViec == ngayHienTai);

        if (nhatKyHomNay is not null)
        {
            if (nhatKyHomNay.TrangThai == (int)AttendanceStatus.Leave)
            {
                CapNhatThongTin($"Nhân viên: {hoTen} ({maNv})", $"Ca: {nhatKyHomNay.MaCa} - NGHỈ PHÉP", $"Độ tương đồng: {doTuongDong:F1}%");
                CapNhatThongBao($"Nhân viên đã được duyệt nghỉ phép ca {nhatKyHomNay.MaCa} hôm nay.", Color.DarkOrange);
            }
            else if (nhatKyHomNay.ThoiGianRaThucTe.HasValue)
            {
                CapNhatThongTin($"Nhân viên: {hoTen} ({maNv})", $"Ca: {nhatKyHomNay.MaCa} - ĐÃ HOÀN THÀNH", $"Độ tương đồng: {doTuongDong:F1}%");
                CapNhatThongBao($"Đã hoàn thành chấm công ca {nhatKyHomNay.MaCa} hôm nay.", Color.Green);
            }
            else
            {
                CapNhatThongTin($"Nhân viên: {hoTen} ({maNv})", $"Ca: {nhatKyHomNay.MaCa} - ĐÃ CHẤM VÀO", $"Độ tương đồng: {doTuongDong:F1}%");
                CapNhatThongBao($"Đã chấm vào ca {nhatKyHomNay.MaCa} hôm nay (chưa đến giờ chấm ra).", Color.DarkOrange);
            }

            return;
        }

        var phanCongs = await db.PhanCongs
            .Include(pc => pc.MaCaNavigation)
            .Where(pc => pc.Manv == maNv && pc.NgayLamViec == ngayHienTai)
            .ToListAsync();

        var caPhuHop = phanCongs
            .Select(pc => new { PhanCong = pc, KhoangCa = LayKhoangCa(pc) })
            .Where(x => thoiGianCham >= x.KhoangCa.Start - ThoiGianChoPhepVaoSom && thoiGianCham <= x.KhoangCa.End)
            .OrderBy(x => Math.Abs((x.KhoangCa.Start - thoiGianCham).TotalMinutes))
            .FirstOrDefault();

        if (caPhuHop is null)
        {
            CapNhatThongBao($"{hoTen}: Hiện không trong thời gian ca được phân công.", Color.DarkOrange);
            return;
        }

        var nhatKy = new LichSuChamCong
        {
            MaNv = maNv,
            MaCa = caPhuHop.PhanCong.MaCa,
            NgayLamViec = ngayHienTai,
            ThoiGianVaoThucTe = thoiGianCham,
            TrangThai = (int)TinhTrangThai(caPhuHop.PhanCong, thoiGianCham, null),
            GhiChu  = $"Chấm công tự động"
        };

        db.LichSuChamCongs.Add(nhatKy);
        await db.SaveChangesAsync();

        CapNhatThongTin($"Nhân viên: {hoTen} ({maNv})", $"Ca: {nhatKy.MaCa} - ĐÃ CHẤM VÀO", $"Độ tương đồng: {doTuongDong:F1}%");
        CapNhatThongBao("Chấm vào thành công.", Color.Green);
    }

    private static (DateTime Start, DateTime End) LayKhoangCa(PhanCong phanCong)
    {
        DateTime batDau = phanCong.NgayLamViec.ToDateTime(phanCong.MaCaNavigation.GioBatDau);
        DateTime ketThuc = phanCong.NgayLamViec.ToDateTime(phanCong.MaCaNavigation.GioKetThuc);
        if (ketThuc <= batDau)
        {
            ketThuc = ketThuc.AddDays(1);
        }

        return (batDau, ketThuc);
    }

    private static AttendanceStatus TinhTrangThai(PhanCong phanCong, DateTime vao, DateTime? ra)
    {
        var khoangCa = LayKhoangCa(phanCong);
        bool diMuon = vao > khoangCa.Start.Add(ThoiGianChoPhepDiMuon);
        bool veSom = ra.HasValue && ra.Value < khoangCa.End.Subtract(ThoiGianChoPhepVeSom);
        if (diMuon && veSom) return AttendanceStatus.LateAndEarly;
        if (diMuon) return AttendanceStatus.Late;
        if (veSom) return AttendanceStatus.EarlyLeave;
        return AttendanceStatus.OnTime;
    }

    private void CapNhatThongBao(string noiDung, Color mauSac)
    {
        if (IsDisposed || !IsHandleCreated) return;
        BeginInvoke(() =>
        {
            if (!IsDisposed && !lblThongBao.IsDisposed)
            {
                lblThongBao.Text = noiDung;
                lblThongBao.ForeColor = mauSac;
            }
        });
    }

    private void CapNhatThongTin(string nhanVien, string caLam, string doTuongDong)
    {
        if (IsDisposed || !IsHandleCreated) return;
        BeginInvoke(() =>
        {
            if (IsDisposed) return;
            lblNhanVien.Text = nhanVien;
            lblCaLam.Text = caLam;
            lblDoTuongDong.Text = doTuongDong;
        });
    }

    private void DongHo_Tick(object? sender, EventArgs e)
    {
        if (!IsDisposed) lblThoiGian.Text = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss");

        if (!_dangDong && !IsDisposed && _dongHoLamMoiKhuonMat.Elapsed >= ChuKyLamMoiKhuonMat && _khoaNhanDien.Wait(0))
        {
            _dongHoLamMoiKhuonMat.Restart();
            _ = LamMoiKhuonMatDinhKyAsync();
        }
    }

    private async Task LamMoiKhuonMatDinhKyAsync()
    {
        try
        {
            if (_dangDong || IsDisposed)
            {
                return;
            }

            await NapKhuonMatAsync();
        }
        catch (Exception)
        {
        }
        finally
        {
            try
            {
                _khoaNhanDien.Release();
            }
            catch (ObjectDisposedException)
            {
            }
        }
    }

    private void CameraForm_FormClosing(object? sender, FormClosingEventArgs e)
    {
        _dangDong = true;
        DongHo.Stop();
        DongHo.Tick -= DongHo_Tick;
        _cameraBatLuong?.Stop();
        if (_cameraBatLuong is not null)
        {
            _cameraBatLuong.ImageGrabbed -= XuLyKhungHinhTuCamera;
            _cameraBatLuong.Dispose();
            _cameraBatLuong = null;
        }

        _dichVuKhuonMat?.Dispose();
        _dichVuKhuonMat = null;

        CameraPic.Image?.Dispose();
        CameraPic.Image = null;
    }
}
