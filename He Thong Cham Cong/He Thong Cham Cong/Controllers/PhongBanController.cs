using He_Thong_Cham_Cong.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace He_Thong_Cham_Cong.Controllers
{
    // QL và TP được vào chức năng phòng ban.
    // Các action thêm, sửa, xóa bên dưới chỉ dành cho QL.
    [Authorize(Roles = "QL,TP")]
    public class PhongBanController : Controller
    {
        private readonly HeThongChamCongContext _db;

        public PhongBanController(HeThongChamCongContext db)
        {
            _db = db;
        }

        // Hiển thị danh sách phòng ban.
        // Trưởng phòng chỉ nhìn thấy phòng do mình phụ trách.
        public IActionResult Index()
        {
            var danhSachPhongBan = _db.PhongBans
                .Include(p => p.NhanViens)
                .Include(p => p.TruongPhongNavigation)
                .ToList();

            if (User.IsInRole("TP"))
            {
                string maNhanVien = User.Identity?.Name ?? "";
                danhSachPhongBan = danhSachPhongBan
                    .Where(p => p.TruongPhong == maNhanVien)
                    .ToList();
            }

            return View(danhSachPhongBan.OrderBy(p => p.TenPb).ToList());
        }

        // Xem thông tin một phòng ban.
        public IActionResult ChiTiet(string? id)
        {

            var phongBan = _db.PhongBans
                .Include(p => p.NhanViens)
                .Include(p => p.TruongPhongNavigation);
            PhongBan? pb= new PhongBan();
            if (User.IsInRole("TP"))
            {
                string? maNhanVien = User.Identity?.Name;
                pb = string.IsNullOrWhiteSpace(maNhanVien)
                    ? null
                    : phongBan.FirstOrDefault(p => p.TruongPhong == maNhanVien);
            }
            if(User.IsInRole("QL"))
            {
               pb = phongBan.FirstOrDefault(p => p.MaPb == id);
            }

            if (pb == null)
            {
                return NotFound();
            }

            // Không cho TP xem phòng ban khác.
            //if (User.IsInRole("TP") && phongBan.TruongPhong != User.Identity?.Name)
            //{
            //    return Forbid();
            //}

            return View(pb);
        }

        // Mở biểu mẫu thêm phòng ban.
        [Authorize(Roles = "QL")]
        public IActionResult Them()
        {
            return View(new PhongBan());
        }

        // Nhận dữ liệu từ biểu mẫu và lưu phòng ban mới.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "QL")]
        public IActionResult Them(PhongBan phongBan)
        {
            bool maDaTonTai = _db.PhongBans.Any(p => p.MaPb == phongBan.MaPb);
            if (maDaTonTai)
            {
                ModelState.AddModelError("MaPb", "Mã phòng ban đã tồn tại.");
            }

            if (!ModelState.IsValid)
            {
                return View(phongBan);
            }

            // Phòng ban mới chưa có trưởng phòng và chưa có nhân viên.
            phongBan.TruongPhong = null;
            phongBan.Soluong = 0;

            _db.PhongBans.Add(phongBan);
            _db.SaveChanges();

            TempData["ThongBao"] = "Đã thêm phòng ban.";
            return RedirectToAction("Index");
        }

        // Lấy dữ liệu phòng ban để đưa lên biểu mẫu sửa.
        [Authorize(Roles = "QL")]
        public IActionResult Sua(string id)
        {
            var phongBan = _db.PhongBans.FirstOrDefault(p => p.MaPb == id);
            if (phongBan == null)
            {
                return NotFound();
            }

            NapDanhSachNhanVien(phongBan.MaPb, phongBan.TruongPhong);
            return View(phongBan);
        }

        // Lưu tên, mô tả và trưởng phòng mới.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "QL")]
        public IActionResult Sua(string id, PhongBan duLieuGuiLen)
        {
            var phongBan = _db.PhongBans
                .Include(p => p.NhanViens)
                .FirstOrDefault(p => p.MaPb == id);

            if (phongBan == null)
            {
                return NotFound();
            }

            // Không cho sửa mã phòng ban từ biểu mẫu.
            duLieuGuiLen.MaPb = id;

            bool tenDaDuocDung = _db.PhongBans.Any(p =>
                p.MaPb != id && p.TenPb == duLieuGuiLen.TenPb);
            if (tenDaDuocDung)
            {
                ModelState.AddModelError("TenPb", "Tên phòng ban đã được sử dụng.");
            }

            // Trưởng phòng phải thuộc chính phòng này và phải có tài khoản.
            if (!string.IsNullOrWhiteSpace(duLieuGuiLen.TruongPhong))
            {
                bool laNhanVienCuaPhong = _db.NhanViens.Any(n =>
                    n.MaNv == duLieuGuiLen.TruongPhong && n.MaPb == id);
                bool coTaiKhoan = _db.TaiKhoans.Any(t => t.MaNv == duLieuGuiLen.TruongPhong);
                bool dangQuanLyPhongKhac = _db.PhongBans.Any(p =>
                    p.MaPb != id && p.TruongPhong == duLieuGuiLen.TruongPhong);

                if (!laNhanVienCuaPhong || !coTaiKhoan)
                {
                    ModelState.AddModelError("TruongPhong", "Hãy chọn nhân viên thuộc phòng ban này và có tài khoản.");
                }

                if (dangQuanLyPhongKhac)
                {
                    ModelState.AddModelError("TruongPhong", "Nhân viên này đang là trưởng phòng của phòng khác.");
                }
            }

            if (!ModelState.IsValid)
            {
                NapDanhSachNhanVien(id, duLieuGuiLen.TruongPhong);
                return View(duLieuGuiLen);
            }

            // Nếu thay trưởng phòng, người cũ trở lại vai trò NV.
            string? maTruongPhongCu = phongBan.TruongPhong;
            string? maTruongPhongMoi = duLieuGuiLen.TruongPhong;

            if (maTruongPhongCu != maTruongPhongMoi && !string.IsNullOrWhiteSpace(maTruongPhongCu))
            {
                var taiKhoanCu = _db.TaiKhoans.Find(maTruongPhongCu);
                if (taiKhoanCu != null && taiKhoanCu.MaCv == "TP")
                {
                    CapNhatVaiTro(taiKhoanCu, "NV");
                }
            }

            // Người được chọn làm trưởng phòng nhận vai trò TP.
            if (!string.IsNullOrWhiteSpace(maTruongPhongMoi))
            {
                var taiKhoanMoi = _db.TaiKhoans.Find(maTruongPhongMoi);
                if (taiKhoanMoi != null && taiKhoanMoi.MaCv != "QL")
                {
                    CapNhatVaiTro(taiKhoanMoi, "TP");
                }
            }

            phongBan.TenPb = duLieuGuiLen.TenPb;
            phongBan.MoTa = duLieuGuiLen.MoTa;
            phongBan.TruongPhong = duLieuGuiLen.TruongPhong;
            phongBan.Soluong = phongBan.NhanViens.Count;

            _db.SaveChanges();

            TempData["ThongBao"] = "Đã cập nhật phòng ban.";
            return RedirectToAction("Index");
        }

        // Chỉ xóa phòng ban chưa có nhân viên.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "QL")]
        public IActionResult Xoa(string id)
        {
            var phongBan = _db.PhongBans
                .Include(p => p.NhanViens)
                .FirstOrDefault(p => p.MaPb == id);

            if (phongBan == null)
            {
                return NotFound();
            }

            if (phongBan.NhanViens.Count > 0)
            {
                TempData["Loi"] = "Không thể xóa phòng ban đang có nhân viên.";
                return RedirectToAction("Index");
            }

            _db.PhongBans.Remove(phongBan);
            _db.SaveChanges();

            TempData["ThongBao"] = "Đã xóa phòng ban.";
            return RedirectToAction("Index");
        }

        // Đưa danh sách nhân viên trong phòng vào hộp chọn trưởng phòng.
        private void NapDanhSachNhanVien(string maPhongBan, string? maTruongPhong)
        {
            var nhanViens = _db.NhanViens
                .Where(n => n.MaPb == maPhongBan)
                .OrderBy(n => n.HoTen)
                .ToList();

            ViewBag.DanhSachNhanVien = new SelectList(
                nhanViens, "MaNv", "HoTen", maTruongPhong);
        }

        // Đổi vai trò tài khoản và cập nhật số lượng của vai trò cũ/mới.
        private void CapNhatVaiTro(TaiKhoan taiKhoan, string maVaiTroMoi)
        {
            string? maVaiTroCu = taiKhoan.MaCv;
            if (maVaiTroCu == maVaiTroMoi)
            {
                return;
            }

            if (!string.IsNullOrWhiteSpace(maVaiTroCu))
            {
                var vaiTroCu = _db.ChucVus.Find(maVaiTroCu);
                if (vaiTroCu != null && vaiTroCu.Soluong.HasValue)
                {
                    vaiTroCu.Soluong = Math.Max(0, vaiTroCu.Soluong.Value - 1);
                }
            }

            var vaiTroMoi = _db.ChucVus.Find(maVaiTroMoi);
            if (vaiTroMoi != null)
            {
                vaiTroMoi.Soluong = (vaiTroMoi.Soluong ?? 0) + 1;
            }

            taiKhoan.MaCv = maVaiTroMoi;
        }
    }
}
