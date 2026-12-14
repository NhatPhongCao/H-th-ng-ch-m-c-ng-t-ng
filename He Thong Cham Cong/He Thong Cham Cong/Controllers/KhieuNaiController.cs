using He_Thong_Cham_Cong.Models;
using He_Thong_Cham_Cong.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace He_Thong_Cham_Cong.Controllers
{
    public class KhieuNaiController : Controller
    {
        private readonly HeThongChamCongContext _db;
        private readonly IWebHostEnvironment _webHost;
        public KhieuNaiController(HeThongChamCongContext db, IWebHostEnvironment webHost)
        {
            _db = db;
            _webHost = webHost; // Gán trực tiếp, KHÔNG dùng new!
        }
        [Authorize(Roles = "QL,TP")]
        public IActionResult Index()
        {
            List<KhieuNai> ds = _db.KhieuNais
                .Include(kn => kn.ManvNavigation)
                .Include(kn => kn.NguoiDuyetNavigation)
                .OrderByDescending(kn => kn.NgayLamViec)
                .ToList();

            if (User.IsInRole("TP"))
            {
                var truongPhong = _db.NhanViens.Find(User.Identity?.Name);
                if (truongPhong == null || string.IsNullOrWhiteSpace(truongPhong.MaPb))
                    return Forbid();

                string maTruongPhong = User.Identity?.Name ?? string.Empty;
                ds = ds.Where(kn => kn.ManvNavigation.MaPb == truongPhong.MaPb &&
                                    !string.Equals(kn.Manv, maTruongPhong, StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            return View(ds);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "NV,TP")]
        public IActionResult GuiKhieuNai(GuiKhieuNaiViewModel model)
        {
            string? maNvDangNhap = User.Identity?.Name;
            if (string.IsNullOrWhiteSpace(maNvDangNhap)) return Challenge();
            model.MaNv = maNvDangNhap;

            if (!ModelState.IsValid)
            {
                TempData["LoiGuiKhieuNai"] = "Vui lòng điền đầy đủ lý do khiếu nại.";
                return RedirectToAction("Index", "LichSuChamCongCaNhan");
            }

            var tonTaiChamCong = _db.LichSuChamCongs.Any(ls =>
                ls.MaNv == maNvDangNhap &&
                ls.NgayLamViec == model.NgayChamCong &&
                ls.MaCa == model.MaCa);

            if (!tonTaiChamCong)
            {
                TempData["LoiGuiKhieuNai"] = "Không tìm thấy bản ghi chấm công tương ứng với khiếu nại.";
                return RedirectToAction("Index", "LichSuChamCongCaNhan");
            }

            bool daCoKhieuNaiDangCho = _db.KhieuNais.Any(kn =>
                kn.Manv == maNvDangNhap &&
                kn.NgayLamViec == model.NgayChamCong &&
                kn.Maca == model.MaCa &&
                kn.TrangThaiDuyet == null);
            if (daCoKhieuNaiDangCho)
            {
                TempData["LoiGuiKhieuNai"] = "Bản ghi chấm công này đã có khiếu nại đang chờ xử lý.";
                return RedirectToAction("Index", "LichSuChamCongCaNhan");
            }

            string? duongDanFile = null;

            // Lưu file vào wwwroot/uploads/khieu-nai/
            if (model.FileMinhChung != null && model.FileMinhChung.Length > 0)
            {
                string phanMoRong = Path.GetExtension(model.FileMinhChung.FileName).ToLowerInvariant();
                string[] phanMoRongChoPhep = [".jpg", ".jpeg", ".png", ".webp", ".pdf"];
                if (model.FileMinhChung.Length > 10 * 1024 * 1024 ||
                    !phanMoRongChoPhep.Contains(phanMoRong))
                {
                    TempData["LoiGuiKhieuNai"] = "Minh chứng phải là ảnh hoặc PDF và không vượt quá 10 MB.";
                    return RedirectToAction("Index", "LichSuChamCongCaNhan");
                }

                string folderPath = Path.Combine(_webHost.ContentRootPath, "App_Data", "uploads", "khieu-nai");
                if (!Directory.Exists(folderPath)) Directory.CreateDirectory(folderPath);

                string fileName = $"KN_{model.MaNv}_{DateTime.Now:yyyy-MM-dd}_{Guid.NewGuid():N}{phanMoRong}";
                string fullPath = Path.Combine(folderPath, fileName);

                using (var stream = new FileStream(fullPath, FileMode.Create))
                {
                    model.FileMinhChung.CopyTo(stream);
                }

                duongDanFile = $"private:{fileName}";
            }

            var kn = new KhieuNai
            {
                Manv = maNvDangNhap,
                NgayLamViec = model.NgayChamCong,
                Maca = model.MaCa,
                LyDo = model.LyDo,
                MinhChung = duongDanFile,
                TrangThaiDuyet = null // 0: Chờ duyệt
            };

            _db.KhieuNais.Add(kn);
            _db.SaveChanges();

            TempData["ThongBaoGuiKhieuNai"] = "Đã gửi khiếu nại thành công.";
            return RedirectToAction("Index", "LichSuChamCongCaNhan");
        }

        [HttpGet]
        [Authorize(Roles = "QL,TP")]
        public IActionResult XemMinhChung(int maKn)
        {
            var khieuNai = _db.KhieuNais
                .Include(kn => kn.ManvNavigation)
                .FirstOrDefault(kn => kn.Makn == maKn);
            if (khieuNai == null || string.IsNullOrWhiteSpace(khieuNai.MinhChung))
                return NotFound();

            if (User.IsInRole("TP"))
            {
                var truongPhong = _db.NhanViens.Find(User.Identity?.Name);
                if (truongPhong == null ||
                    string.IsNullOrWhiteSpace(truongPhong.MaPb) ||
                    khieuNai.ManvNavigation.MaPb != truongPhong.MaPb)
                    return Forbid();
            }

            string tenTep = Path.GetFileName(khieuNai.MinhChung.StartsWith("private:", StringComparison.Ordinal)
                ? khieuNai.MinhChung["private:".Length..]
                : khieuNai.MinhChung);
            if (string.IsNullOrWhiteSpace(tenTep)) return NotFound();

            string duongDanTep;
            if (khieuNai.MinhChung.StartsWith("private:", StringComparison.Ordinal))
            {
                duongDanTep = Path.Combine(_webHost.ContentRootPath, "App_Data", "uploads", "khieu-nai", tenTep);
            }
            else
            {
                // Đọc minh chứng cũ đang nằm trong wwwroot qua action đã kiểm tra quyền.
                duongDanTep = Path.Combine(_webHost.WebRootPath, "uploads", "khieu-nai", tenTep);
            }

            if (!System.IO.File.Exists(duongDanTep)) return NotFound();

            string contentType = Path.GetExtension(tenTep).ToLowerInvariant() switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".webp" => "image/webp",
                ".pdf" => "application/pdf",
                _ => "application/octet-stream"
            };

            return PhysicalFile(duongDanTep, contentType);
        }

        [HttpPost]
        [Authorize(Roles = "QL,TP")]
        [ValidateAntiForgeryToken]
        public IActionResult DuyetKhieuNai(int maKn, bool dongY)
        {
            var khieuNai = _db.KhieuNais
                .Include(kn => kn.ManvNavigation)
                .FirstOrDefault(kn => kn.Makn == maKn);
            if (khieuNai == null)
            {
                TempData["LoiDuyetKhieuNai"] = "Không tìm thấy thông tin khiếu nại!";
                return RedirectToAction(nameof(Index));
            }

            if (khieuNai.TrangThaiDuyet != null)
            {
                TempData["LoiDuyetKhieuNai"] = "Khiếu nại này đã được xử lý trước đó.";
                return RedirectToAction(nameof(Index));
            }

            string maNguoiDuyet = User.Identity?.Name ?? string.Empty;
            if (string.IsNullOrWhiteSpace(maNguoiDuyet)) return Challenge();

            if (User.IsInRole("TP"))
            {
                var truongPhong = _db.NhanViens.Find(maNguoiDuyet);
                if (truongPhong == null ||
                    string.IsNullOrWhiteSpace(truongPhong.MaPb) ||
                    khieuNai.ManvNavigation.MaPb != truongPhong.MaPb ||
                    string.Equals(khieuNai.Manv, maNguoiDuyet, StringComparison.OrdinalIgnoreCase))
                    return Forbid();
            }

            // 2. Lấy mã Quản lý đang đăng nhập
            if (dongY)
            {
                // 3a. THIẾT LẬP KHI CHẤP NHẬN KHIẾU NẠI
                khieuNai.TrangThaiDuyet = true; // 1: Đã duyệt / Chấp nhận
                khieuNai.NguoiDuyet = maNguoiDuyet;

                // Dựa vào bộ 3 (Manv, NgayLamViec, Maca) để tìm bản ghi Chấm công tương ứng
                var lichSu = _db.LichSuChamCongs.FirstOrDefault(ls =>
                    ls.MaNv == khieuNai.Manv &&
                    ls.NgayLamViec == khieuNai.NgayLamViec &&
                    ls.MaCa == khieuNai.Maca);

                if (lichSu != null)
                {
                    // Tự động cập nhật trạng thái chấm công thành Đúng giờ (OnTime = 1)
                    lichSu.TrangThai = (int)AttendanceStatus.OnTime;

                    // Ghi bổ sung ghi chú vết duyệt khiếu nại
                    string ghiChuDuyet = $"Đã duyệt KN #{khieuNai.Makn}";
                    string ghiChuCu = lichSu.GhiChu ?? string.Empty;
                    int soKyTuChoGhiChuCu = Math.Max(0, 255 - ghiChuDuyet.Length - 3);
                    if (ghiChuCu.Length > soKyTuChoGhiChuCu)
                        ghiChuCu = ghiChuCu[..soKyTuChoGhiChuCu];

                    lichSu.GhiChu = string.IsNullOrEmpty(ghiChuCu)
                        ? ghiChuDuyet
                        : ghiChuCu + " | " + ghiChuDuyet;
                }
            }
            else
            {
                // 3b. THIẾT LẬP KHI TỪ CHỐI KHIẾU NẠI
                khieuNai.TrangThaiDuyet = false; // 2: Từ chối
                khieuNai.NguoiDuyet = maNguoiDuyet;
            }

            // 4. Lưu tất cả thay đổi vào CSDL trong 1 lần gọi
            _db.SaveChanges();

            // 5. Thông báo kết quả và chuyển hướng trang
            TempData["ThongBaoDuyetKhieuNai"] = dongY
                ? $"Đã chấp nhận khiếu nại #{maKn} và tự động cập nhật lại công."
                : $"Đã từ chối khiếu nại #{maKn}.";

            return RedirectToAction("Index");
        }
    }
}
