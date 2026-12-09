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
        public async Task<IActionResult> Index()
        {
            List<KhieuNai> ds = await _db.KhieuNais.ToListAsync();
            return View(ds);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GuiKhieuNai(GuiKhieuNaiViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["LoiGuiKhieuNai"] = "Vui lòng điền đầy đủ lý do khiếu nại.";
                return RedirectToAction("Index", "LichSuChamCongCaNhan");
            }

            var tonTaiChamCong = await _db.LichSuChamCongs.AnyAsync(ls =>
                ls.MaNv == model.MaNv &&
                ls.NgayLamViec == model.NgayChamCong &&
                ls.MaCa == model.MaCa);

            if (!tonTaiChamCong)
            {
                TempData["LoiGuiKhieuNai"] = "Không tìm thấy bản ghi chấm công tương ứng với khiếu nại.";
                return RedirectToAction("Index", "LichSuChamCongCaNhan");
            }

            string? duongDanFile = null;

            // Lưu file vào wwwroot/uploads/khieu-nai/
            if (model.FileMinhChung != null && model.FileMinhChung.Length > 0)
            {
                string folderPath = Path.Combine(_webHost.WebRootPath, "uploads", "khieu-nai");
                if (!Directory.Exists(folderPath)) Directory.CreateDirectory(folderPath);

                string ext = Path.GetExtension(model.FileMinhChung.FileName);
                string fileName = $"KN_{model.MaNv}_{DateTime.Now:yyyy-MM-dd}_{Guid.NewGuid().ToString("N")[..4]}{ext}";
                string fullPath = Path.Combine(folderPath, fileName);

                using (var stream = new FileStream(fullPath, FileMode.Create))
                {
                    await model.FileMinhChung.CopyToAsync(stream);
                }

                duongDanFile = $"/uploads/khieu-nai/{fileName}";
            }

            var kn = new KhieuNai
            {
                Manv = model.MaNv,
                NgayLamViec = model.NgayChamCong,
                Maca = model.MaCa,
                LyDo = model.LyDo,
                MinhChung = duongDanFile,
                TrangThaiDuyet = null // 0: Chờ duyệt
            };

            _db.KhieuNais.Add(kn);
            await _db.SaveChangesAsync();

            TempData["ThongBaoGuiKhieuNai"] = "Đã gửi khiếu nại thành công.";
            return RedirectToAction("Index", "LichSuChamCongCaNhan");
        }
        [HttpPost]
        [Authorize(Roles = "QL")] // Chỉ Quản lý mới được phép thực hiện
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DuyetKhieuNai(int maKn, bool dongY)
        {
            // 1. Tìm bản ghi khiếu nại theo Mã khiếu nại
            var khieuNai = await _db.KhieuNais.FindAsync(maKn);
            if (khieuNai == null)
            {
                TempData["LoiDuyetKhieuNai"] = "Không tìm thấy thông tin khiếu nại!";
                return RedirectToAction("index");
            }

            // 2. Lấy mã Quản lý đang đăng nhập
            string maNguoiDuyet = User.Identity?.Name ?? "";

            if (dongY)
            {
                // 3a. THIẾT LẬP KHI CHẤP NHẬN KHIẾU NẠI
                khieuNai.TrangThaiDuyet = true; // 1: Đã duyệt / Chấp nhận
                khieuNai.NguoiDuyet = maNguoiDuyet;

                // Dựa vào bộ 3 (Manv, NgayLamViec, Maca) để tìm bản ghi Chấm công tương ứng
                var lichSu = await _db.LichSuChamCongs.FirstOrDefaultAsync(ls =>
                    ls.MaNv == khieuNai.Manv &&
                    ls.NgayLamViec == khieuNai.NgayLamViec &&
                    ls.MaCa == khieuNai.Maca);

                if (lichSu != null)
                {
                    // Tự động cập nhật trạng thái chấm công thành Đúng giờ (OnTime = 1)
                    lichSu.TrangThai = 1;

                    // Ghi bổ sung ghi chú vết duyệt khiếu nại
                    lichSu.GhiChu = (string.IsNullOrEmpty(lichSu.GhiChu) ? "" : lichSu.GhiChu + " | ")
                                  + $"Đã duyệt KN #{khieuNai.Makn}";
                }
            }
            else
            {
                // 3b. THIẾT LẬP KHI TỪ CHỐI KHIẾU NẠI
                khieuNai.TrangThaiDuyet = false; // 2: Từ chối
                khieuNai.NguoiDuyet = maNguoiDuyet;
            }

            // 4. Lưu tất cả thay đổi vào CSDL trong 1 lần gọi
            await _db.SaveChangesAsync();

            // 5. Thông báo kết quả và chuyển hướng trang
            TempData["ThongBaoDuyetKhieuNai"] = dongY
                ? $"Đã chấp nhận khiếu nại #{maKn} và tự động cập nhật lại công."
                : $"Đã từ chối khiếu nại #{maKn}.";

            return RedirectToAction("Index");
        }
    }
}
