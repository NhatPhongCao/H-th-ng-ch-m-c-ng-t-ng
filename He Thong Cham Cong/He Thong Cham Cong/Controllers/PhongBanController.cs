using He_Thong_Cham_Cong.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace He_Thong_Cham_Cong.Controllers
{
    // QL và TP được vào chức năng phòng ban.
    // Các action thêm, sửa, xóa, chuyển nhân viên chỉ dành cho QL.
    [Authorize(Roles = "QL,TP")]
    public class PhongBanController : Controller
    {
        private readonly HeThongChamCongContext _db;

        public PhongBanController(HeThongChamCongContext db)
        {
            _db = db;
        }

        // Hiển thị danh sách phòng ban (lọc trực tiếp ở câu truy vấn SQL cho TP).
        public IActionResult Index()
        {
            IQueryable<PhongBan> truyVan = _db.PhongBans
                .Include(p => p.NhanViens)
                .Include(p => p.TruongPhongNavigation);

            if (User.IsInRole("TP"))
            {
                string? maNhanVien = User.Identity?.Name;
                if (string.IsNullOrWhiteSpace(maNhanVien))
                {
                    return Forbid();
                }

                truyVan = truyVan.Where(p => p.TruongPhong == maNhanVien);
            }

            var danhSachPhongBan = truyVan
                .OrderBy(p => p.TenPb)
                .ToList();

            return View(danhSachPhongBan);
        }

        // Xem thông tin một phòng ban.
        public IActionResult ChiTiet(string? id)
        {
            IQueryable<PhongBan> truyVan = _db.PhongBans
                .Include(p => p.NhanViens)
                .Include(p => p.TruongPhongNavigation);

            PhongBan? pb;

            if (User.IsInRole("TP"))
            {
                string? maNhanVien = User.Identity?.Name;
                if (string.IsNullOrWhiteSpace(maNhanVien))
                {
                    return Forbid();
                }

                pb = truyVan.FirstOrDefault(p => p.TruongPhong == maNhanVien);
                if (pb == null)
                {
                    return Forbid();
                }

                // Chặn TP cố tình truyền id của phòng ban khác trên URL.
                if (!string.IsNullOrWhiteSpace(id) &&
                    !string.Equals(id.Trim(), pb.MaPb, StringComparison.OrdinalIgnoreCase))
                {
                    return Forbid();
                }
            }
            else if (User.IsInRole("QL"))
            {
                if (string.IsNullOrWhiteSpace(id))
                {
                    return NotFound();
                }

                string maPb = id.Trim();
                pb = truyVan.FirstOrDefault(p => p.MaPb == maPb);
                if (pb == null)
                {
                    return NotFound();
                }

                var phongBanKhacs = _db.PhongBans
                    .AsNoTracking()
                    .Where(p => p.MaPb != pb.MaPb)
                    .OrderBy(p => p.TenPb)
                    .ToList();
                ViewBag.DanhSachPhongBanDich = new SelectList(phongBanKhacs, "MaPb", "TenPb");
            }
            else
            {
                return Forbid();
            }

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
            phongBan.MaPb = phongBan.MaPb?.Trim() ?? string.Empty;
            phongBan.TenPb = phongBan.TenPb?.Trim() ?? string.Empty;
            phongBan.MoTa = string.IsNullOrWhiteSpace(phongBan.MoTa) ? null : phongBan.MoTa.Trim();

            if (string.IsNullOrWhiteSpace(phongBan.MaPb) &&
                (!ModelState.ContainsKey(nameof(phongBan.MaPb)) || ModelState[nameof(phongBan.MaPb)]!.Errors.Count == 0))
            {
                ModelState.AddModelError(nameof(phongBan.MaPb), "Vui lòng nhập mã phòng ban.");
            }

            if (string.IsNullOrWhiteSpace(phongBan.TenPb) &&
                (!ModelState.ContainsKey(nameof(phongBan.TenPb)) || ModelState[nameof(phongBan.TenPb)]!.Errors.Count == 0))
            {
                ModelState.AddModelError(nameof(phongBan.TenPb), "Vui lòng nhập tên phòng ban.");
            }

            if (!string.IsNullOrWhiteSpace(phongBan.MaPb) &&
                _db.PhongBans.Any(p => p.MaPb == phongBan.MaPb))
            {
                ModelState.AddModelError(nameof(phongBan.MaPb), "Mã phòng ban đã tồn tại.");
            }

            if (!string.IsNullOrWhiteSpace(phongBan.TenPb) &&
                _db.PhongBans.Any(p => p.TenPb == phongBan.TenPb))
            {
                ModelState.AddModelError(nameof(phongBan.TenPb), "Tên phòng ban đã được sử dụng.");
            }

            if (!ModelState.IsValid)
            {
                return View(phongBan);
            }

            // Phòng ban mới chưa có nhân viên nên chưa thể bổ nhiệm trưởng phòng.
            phongBan.TruongPhong = null;
            phongBan.Soluong = 0;

            _db.PhongBans.Add(phongBan);
            _db.SaveChanges();

            TempData["ThongBao"] = "Đã thêm phòng ban mới. Hãy gán nhân viên vào phòng và bổ nhiệm trưởng phòng.";
            return RedirectToAction("Index");
        }

        // Lấy dữ liệu phòng ban để đưa lên biểu mẫu sửa.
        [Authorize(Roles = "QL")]
        public IActionResult Sua(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return NotFound();
            }

            string maPb = id.Trim();
            var phongBan = _db.PhongBans.FirstOrDefault(p => p.MaPb == maPb);
            if (phongBan == null)
            {
                return NotFound();
            }

            NapDanhSachNhanVien(phongBan.MaPb, phongBan.TruongPhong, phongBan.TruongPhong);
            return View(phongBan);
        }

        // Lưu tên, mô tả và trưởng phòng mới trong Transaction.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "QL")]
        public IActionResult Sua(string id, PhongBan duLieuGuiLen)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return NotFound();
            }

            string maPb = id.Trim();
            var phongBan = _db.PhongBans
                .Include(p => p.NhanViens)
                .FirstOrDefault(p => p.MaPb == maPb);

            if (phongBan == null)
            {
                return NotFound();
            }

            // Không cho sửa mã phòng ban từ biểu mẫu và chuẩn hóa chuỗi đầu vào.
            duLieuGuiLen.MaPb = maPb;
            duLieuGuiLen.TenPb = duLieuGuiLen.TenPb?.Trim() ?? string.Empty;
            duLieuGuiLen.MoTa = string.IsNullOrWhiteSpace(duLieuGuiLen.MoTa) ? null : duLieuGuiLen.MoTa.Trim();
            string? maTruongPhongMoi = string.IsNullOrWhiteSpace(duLieuGuiLen.TruongPhong)
                ? null
                : duLieuGuiLen.TruongPhong.Trim();
            duLieuGuiLen.TruongPhong = maTruongPhongMoi;

            if (string.IsNullOrWhiteSpace(duLieuGuiLen.TenPb) &&
                (!ModelState.ContainsKey(nameof(duLieuGuiLen.TenPb)) || ModelState[nameof(duLieuGuiLen.TenPb)]!.Errors.Count == 0))
            {
                ModelState.AddModelError(nameof(duLieuGuiLen.TenPb), "Vui lòng nhập tên phòng ban.");
            }

            bool tenDaDuocDung = !string.IsNullOrWhiteSpace(duLieuGuiLen.TenPb) &&
                _db.PhongBans.Any(p => p.MaPb != maPb && p.TenPb == duLieuGuiLen.TenPb);
            if (tenDaDuocDung)
            {
                ModelState.AddModelError(nameof(duLieuGuiLen.TenPb), "Tên phòng ban đã được sử dụng.");
            }

            var ungViens = LayUngVienTruongPhong(maPb);
            bool batBuocCoTruongPhong = !string.IsNullOrWhiteSpace(phongBan.TruongPhong) || ungViens.Count > 0;

            if (maTruongPhongMoi == null)
            {
                if (batBuocCoTruongPhong)
                {
                    ModelState.AddModelError(nameof(duLieuGuiLen.TruongPhong),
                        "Phòng ban phải có đúng một trưởng phòng. Vui lòng chọn nhân viên đủ điều kiện thuộc phòng ban này.");
                }
            }
            else
            {
                bool laNhanVienCuaPhong = _db.NhanViens.Any(n =>
                    n.MaNv == maTruongPhongMoi && n.MaPb == maPb);
                var taiKhoanUngVien = _db.TaiKhoans.AsNoTracking()
                    .FirstOrDefault(t => t.MaNv == maTruongPhongMoi);
                bool dangQuanLyPhongKhac = _db.PhongBans.Any(p =>
                    p.MaPb != maPb && p.TruongPhong == maTruongPhongMoi);

                if (!laNhanVienCuaPhong)
                {
                    ModelState.AddModelError(nameof(duLieuGuiLen.TruongPhong),
                        "Trưởng phòng bắt buộc phải là nhân viên đang thuộc chính phòng ban này.");
                }
                else if (taiKhoanUngVien == null || taiKhoanUngVien.TrangThai != 1)
                {
                    ModelState.AddModelError(nameof(duLieuGuiLen.TruongPhong),
                        "Nhân viên được chọn phải có tài khoản đang hoạt động.");
                }
                else if (string.Equals(taiKhoanUngVien.MaCv, "QL", StringComparison.OrdinalIgnoreCase))
                {
                    ModelState.AddModelError(nameof(duLieuGuiLen.TruongPhong),
                        "Không được bổ nhiệm tài khoản đang giữ vai trò Quản lý (QL) làm trưởng phòng.");
                }

                if (dangQuanLyPhongKhac)
                {
                    ModelState.AddModelError(nameof(duLieuGuiLen.TruongPhong),
                        "Nhân viên này đang là trưởng phòng của phòng ban khác.");
                }
            }

            if (!ModelState.IsValid)
            {
                NapDanhSachNhanVien(maPb, phongBan.TruongPhong, maTruongPhongMoi);
                return View(duLieuGuiLen);
            }

            using var transaction = _db.Database.BeginTransaction();
            try
            {
                string? maTruongPhongCu = phongBan.TruongPhong;

                // Nếu thay trưởng phòng, người cũ trở lại vai trò NV.
                if (!string.Equals(maTruongPhongCu, maTruongPhongMoi, StringComparison.OrdinalIgnoreCase) &&
                    !string.IsNullOrWhiteSpace(maTruongPhongCu))
                {
                    var taiKhoanCu = _db.TaiKhoans.Find(maTruongPhongCu);
                    if (taiKhoanCu != null && string.Equals(taiKhoanCu.MaCv, "TP", StringComparison.OrdinalIgnoreCase))
                    {
                        CapNhatVaiTro(taiKhoanCu, "NV");
                    }
                }

                // Người được chọn làm trưởng phòng nhận vai trò TP (đã chặn QL ở bước kiểm tra trên).
                if (!string.IsNullOrWhiteSpace(maTruongPhongMoi))
                {
                    var taiKhoanMoi = _db.TaiKhoans.Find(maTruongPhongMoi);
                    if (taiKhoanMoi != null)
                    {
                        CapNhatVaiTro(taiKhoanMoi, "TP");
                    }
                }

                phongBan.TenPb = duLieuGuiLen.TenPb;
                phongBan.MoTa = duLieuGuiLen.MoTa;
                phongBan.TruongPhong = maTruongPhongMoi;

                _db.SaveChanges();

                // Đồng bộ lại sĩ số thực tế từ bảng Nhan_Vien sau khi đã lưu thay đổi.
                phongBan.Soluong = _db.NhanViens.Count(n => n.MaPb == maPb);
                _db.SaveChanges();

                transaction.Commit();
            }
            catch (DbUpdateException)
            {
                transaction.Rollback();
                ModelState.AddModelError(string.Empty,
                    "Không thể cập nhật phòng ban do xung đột dữ liệu ràng buộc. Vui lòng kiểm tra lại thông tin trưởng phòng.");
                NapDanhSachNhanVien(maPb, phongBan.TruongPhong, maTruongPhongMoi);
                return View(duLieuGuiLen);
            }

            TempData["ThongBao"] = "Đã cập nhật thông tin phòng ban.";
            return RedirectToAction("Index");
        }

        // Chuyển nhân viên sang phòng ban khác trực tiếp từ màn hình Chi tiết phòng ban.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "QL")]
        public IActionResult ChuyenNhanVien(string maNv, string maPbDich, string? returnMaPb)
        {
            string maPbQuayVe = string.IsNullOrWhiteSpace(returnMaPb) ? string.Empty : returnMaPb.Trim();

            if (string.IsNullOrWhiteSpace(maNv) || string.IsNullOrWhiteSpace(maPbDich))
            {
                TempData["Loi"] = "Vui lòng chọn nhân viên và phòng ban đích hợp lệ.";
                return string.IsNullOrEmpty(maPbQuayVe)
                    ? RedirectToAction("Index")
                    : RedirectToAction("ChiTiet", new { id = maPbQuayVe });
            }

            string maNvChuan = maNv.Trim();
            string maPbDichChuan = maPbDich.Trim();

            var nhanVien = _db.NhanViens.FirstOrDefault(n => n.MaNv == maNvChuan);
            if (nhanVien == null)
            {
                TempData["Loi"] = "Không tìm thấy nhân viên cần chuyển.";
                return string.IsNullOrEmpty(maPbQuayVe)
                    ? RedirectToAction("Index")
                    : RedirectToAction("ChiTiet", new { id = maPbQuayVe });
            }

            string? maPbCu = nhanVien.MaPb;
            if (string.IsNullOrEmpty(maPbQuayVe) && !string.IsNullOrWhiteSpace(maPbCu))
            {
                maPbQuayVe = maPbCu;
            }

            if (string.Equals(maPbCu, maPbDichChuan, StringComparison.OrdinalIgnoreCase))
            {
                TempData["Loi"] = "Nhân viên đã thuộc phòng ban này.";
                return RedirectToAction("ChiTiet", new { id = maPbDichChuan });
            }

            var phongBanDich = _db.PhongBans.FirstOrDefault(p => p.MaPb == maPbDichChuan);
            if (phongBanDich == null)
            {
                TempData["Loi"] = "Phòng ban đích không tồn tại.";
                return string.IsNullOrEmpty(maPbQuayVe)
                    ? RedirectToAction("Index")
                    : RedirectToAction("ChiTiet", new { id = maPbQuayVe });
            }

            bool dangLaTruongPhong = _db.PhongBans.Any(p => p.TruongPhong == nhanVien.MaNv);
            if (dangLaTruongPhong)
            {
                TempData["Loi"] = $"Nhân viên {nhanVien.HoTen} ({nhanVien.MaNv}) đang là trưởng phòng. Hãy bổ nhiệm trưởng phòng thay thế trước khi chuyển phòng.";
                return string.IsNullOrEmpty(maPbQuayVe)
                    ? RedirectToAction("Index")
                    : RedirectToAction("ChiTiet", new { id = maPbQuayVe });
            }

            using var transaction = _db.Database.BeginTransaction();
            try
            {
                nhanVien.MaPb = phongBanDich.MaPb;
                _db.SaveChanges();

                // Sau khi lưu Nhan_Vien, đếm lại sĩ số thực tế từ DB cho cả phòng cũ và phòng mới.
                if (!string.IsNullOrWhiteSpace(maPbCu))
                {
                    var phongBanCu = _db.PhongBans.FirstOrDefault(p => p.MaPb == maPbCu);
                    if (phongBanCu != null)
                    {
                        phongBanCu.Soluong = _db.NhanViens.Count(n => n.MaPb == phongBanCu.MaPb);
                    }
                }

                phongBanDich.Soluong = _db.NhanViens.Count(n => n.MaPb == phongBanDich.MaPb);
                _db.SaveChanges();

                transaction.Commit();
            }
            catch (DbUpdateException)
            {
                transaction.Rollback();
                TempData["Loi"] = "Lỗi cơ sở dữ liệu khi chuyển phòng ban. Vui lòng thử lại.";
                return string.IsNullOrEmpty(maPbQuayVe)
                    ? RedirectToAction("Index")
                    : RedirectToAction("ChiTiet", new { id = maPbQuayVe });
            }

            TempData["ThongBao"] = $"Đã chuyển nhân viên {nhanVien.HoTen} ({nhanVien.MaNv}) sang phòng {phongBanDich.TenPb}.";
            return string.IsNullOrEmpty(maPbQuayVe)
                ? RedirectToAction("ChiTiet", new { id = phongBanDich.MaPb })
                : RedirectToAction("ChiTiet", new { id = maPbQuayVe });
        }

        // Chỉ xóa phòng ban chưa có nhân viên và chưa gán trưởng phòng.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "QL")]
        public IActionResult Xoa(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return NotFound();
            }

            string maPb = id.Trim();
            var phongBan = _db.PhongBans
                .Include(p => p.NhanViens)
                .FirstOrDefault(p => p.MaPb == maPb);

            if (phongBan == null)
            {
                return NotFound();
            }

            if (phongBan.NhanViens.Count > 0)
            {
                TempData["Loi"] = "Không thể xóa phòng ban đang có nhân viên.";
                return RedirectToAction("Index");
            }

            if (!string.IsNullOrWhiteSpace(phongBan.TruongPhong))
            {
                TempData["Loi"] = "Không thể xóa phòng ban đang có trưởng phòng.";
                return RedirectToAction("Index");
            }

            try
            {
                _db.PhongBans.Remove(phongBan);
                _db.SaveChanges();
                TempData["ThongBao"] = "Đã xóa phòng ban.";
            }
            catch (DbUpdateException)
            {
                TempData["Loi"] = "Không thể xóa phòng ban do đang có dữ liệu liên kết.";
            }

            return RedirectToAction("Index");
        }

        // Lấy danh sách ứng viên đủ điều kiện làm trưởng phòng (thuộc phòng, tài khoản hoạt động, không phải QL, chưa quản lý phòng khác).
        private List<NhanVien> LayUngVienTruongPhong(string maPhongBan)
        {
            return _db.NhanViens
                .Include(n => n.TaiKhoan)
                .Where(n => n.MaPb == maPhongBan
                    && n.TaiKhoan != null
                    && n.TaiKhoan.TrangThai == 1
                    && n.TaiKhoan.MaCv != "QL"
                    && !_db.PhongBans.Any(p => p.MaPb != maPhongBan && p.TruongPhong == n.MaNv))
                .OrderBy(n => n.HoTen)
                .ToList();
        }

        // Đưa danh sách ứng viên đủ điều kiện vào hộp chọn trưởng phòng.
        private void NapDanhSachNhanVien(string maPhongBan, string? maTruongPhongDangLuu, string? maTruongPhongChon)
        {
            var ungViens = LayUngVienTruongPhong(maPhongBan);
            ViewBag.DanhSachNhanVien = new SelectList(ungViens, "MaNv", "HoTen", maTruongPhongChon);
            ViewBag.ChoPhepChuaPhanCong = string.IsNullOrWhiteSpace(maTruongPhongDangLuu) && ungViens.Count == 0;
            ViewBag.SoUngVien = ungViens.Count;
        }

        // Đổi vai trò tài khoản và cập nhật số lượng của vai trò cũ/mới.
        private void CapNhatVaiTro(TaiKhoan taiKhoan, string maVaiTroMoi)
        {
            string? maVaiTroCu = taiKhoan.MaCv;
            if (string.Equals(maVaiTroCu, maVaiTroMoi, StringComparison.OrdinalIgnoreCase))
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
