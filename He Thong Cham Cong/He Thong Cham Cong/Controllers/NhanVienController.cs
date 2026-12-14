using Microsoft.AspNetCore.Authorization;
using He_Thong_Cham_Cong.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace He_Thong_Cham_Cong.Controllers
{
    [Authorize(Roles = "QL,NV,TP")]
    public class NhanVienController : Controller
    {
        private readonly HeThongChamCongContext _db;

        public NhanVienController(HeThongChamCongContext context)
        {
            _db = context;
        }

        [Authorize(Roles = "QL")]
        public IActionResult Index(string? tuKhoa)
        {
            IQueryable<NhanVien> truyVan = _db.NhanViens
                .Include(n => n.MaPbNavigation)
                .AsNoTracking();

            if (!string.IsNullOrWhiteSpace(tuKhoa))
            {
                tuKhoa = tuKhoa.Trim();
                ViewBag.TuKhoa = tuKhoa;
                truyVan = truyVan.Where(n => n.MaNv.Contains(tuKhoa) ||
                    n.HoTen.Contains(tuKhoa) || n.Sdt.Contains(tuKhoa));
            }

            return View(truyVan.ToList());
        }

        [Authorize(Roles = "QL,NV,TP")]
        public IActionResult ChiTiet(string manv)
        {
            if ((User.IsInRole("NV") || User.IsInRole("TP")) &&
                !string.Equals(User.Identity?.Name, manv, StringComparison.OrdinalIgnoreCase))
            {
                return Forbid();
            }

            NhanVien? nv = _db.NhanViens
                .Include(n => n.MaPbNavigation)
                .FirstOrDefault(n => n.MaNv == manv);

            if (nv == null)
            {
                return NotFound();
            }

            return View(nv);
        }

        [Authorize(Roles = "QL")]
        public IActionResult FormThem()
        {
            NapDanhMucFormThem(null);
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "QL")]
        public IActionResult Them(CNhanVien n)
        {
            n.MaNv = n.MaNv?.Trim() ?? string.Empty;
            n.MaPb = n.MaPb?.Trim() ?? string.Empty;
            n.HoTen = n.HoTen?.Trim() ?? string.Empty;
            n.Email = n.Email?.Trim() ?? string.Empty;
            n.Sdt = n.Sdt?.Trim() ?? string.Empty;
            n.DiaChi = string.IsNullOrWhiteSpace(n.DiaChi) ? null : n.DiaChi.Trim();

            if (string.IsNullOrWhiteSpace(n.MaNv))
            {
                ModelState.AddModelError(nameof(n.MaNv), "Vui lòng nhập mã nhân viên.");
            }
            else if (_db.NhanViens.Any(x => x.MaNv == n.MaNv))
            {
                ModelState.AddModelError(nameof(n.MaNv), "Mã nhân viên đã tồn tại.");
            }

            if (string.IsNullOrWhiteSpace(n.MaPb) || !_db.PhongBans.Any(p => p.MaPb == n.MaPb))
            {
                ModelState.AddModelError(nameof(n.MaPb), "Vui lòng chọn phòng ban hợp lệ.");
            }

            if (!ModelState.IsValid)
            {
                NapDanhMucFormThem(n.MaPb);
                return View("FormThem", n);
            }

            using var transaction = _db.Database.BeginTransaction();
            try
            {
                _db.NhanViens.Add(CNhanVien.ChuyenDoi(n));
                string matKhauMacDinh = $"{n.MaNv}{n.NgaySinh:ddMMyyyy}";
                TaiKhoan taiKhoanMoi = new TaiKhoan
                {
                    MaNv = n.MaNv,
                    MatKhau = matKhauMacDinh,
                    MaCv = "NV",
                    TrangThai = 1
                };
                _db.TaiKhoans.Add(taiKhoanMoi);

                // Lưu Nhan_Vien và Tai_Khoan trước rồi mới đếm thực tế từ DB.
                _db.SaveChanges();

                var phongBan = _db.PhongBans.FirstOrDefault(p => p.MaPb == n.MaPb);
                if (phongBan != null)
                {
                    phongBan.Soluong = _db.NhanViens.Count(nv => nv.MaPb == phongBan.MaPb);
                }

                ChucVu? cv = _db.ChucVus.Find("NV");
                if (cv != null)
                {
                    cv.Soluong = _db.TaiKhoans.Count(tk => tk.MaCv == "NV");
                }

                _db.SaveChanges();
                transaction.Commit();
            }
            catch (Exception)
            {
                transaction.Rollback();
                ModelState.AddModelError(string.Empty, "Lỗi không thêm được nhân viên, vui lòng kiểm tra lại dữ liệu.");
                NapDanhMucFormThem(n.MaPb);
                return View("FormThem", n);
            }

            TempData["ThongBao"] = "Đã thêm nhân viên mới.";
            return RedirectToAction("Index");
        }

        [Authorize(Roles = "QL,NV,TP")]
        public IActionResult FormCapNhat(string? id)
        {
            string? manv = id ?? User.Identity?.Name;
            if (string.IsNullOrWhiteSpace(manv))
            {
                return Unauthorized();
            }

            if ((User.IsInRole("NV") || User.IsInRole("TP")) &&
                !string.Equals(User.Identity?.Name, manv, StringComparison.OrdinalIgnoreCase))
            {
                return Forbid();
            }

            NhanVien? nv = _db.NhanViens
                .Include(n => n.MaPbNavigation)
                .FirstOrDefault(n => n.MaNv == manv);

            if (nv == null)
            {
                return NotFound();
            }

            CNhanVien nvTam = CNhanVien.ChuyenDoi(nv);
            if (User.IsInRole("QL"))
            {
                ViewBag.PhongBans = new SelectList(
                    _db.PhongBans.OrderBy(p => p.TenPb).ToList(), "MaPb", "TenPb", nv.MaPb);
            }
            else
            {
                ViewBag.TenPhongBan = nv.MaPbNavigation?.TenPb ?? "Chưa phân phòng";
            }

            return View(nvTam);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "QL,NV,TP")]
        public IActionResult CapNhat(CNhanVien nv)
        {
            if ((User.IsInRole("NV") || User.IsInRole("TP")) &&
                !string.Equals(User.Identity?.Name, nv.MaNv, StringComparison.OrdinalIgnoreCase))
            {
                return Forbid();
            }

            var nhanVienHienTai = _db.NhanViens
                .Include(n => n.MaPbNavigation)
                .FirstOrDefault(n => n.MaNv == nv.MaNv);
            if (nhanVienHienTai == null)
            {
                return NotFound();
            }

            string? maPhongBanCu = nhanVienHienTai.MaPb;
            string? maPhongBanMoi;

            // Chỉ QL mới được phép thay đổi phòng ban; cả NV và TP đều giữ nguyên phòng ban hiện tại.
            if (!User.IsInRole("QL"))
            {
                maPhongBanMoi = maPhongBanCu;
                nv.MaPb = maPhongBanCu ?? string.Empty;
                ModelState.Remove(nameof(nv.MaPb));
            }
            else
            {
                maPhongBanMoi = string.IsNullOrWhiteSpace(nv.MaPb) ? null : nv.MaPb.Trim();

                if (string.IsNullOrWhiteSpace(maPhongBanMoi) || !_db.PhongBans.Any(p => p.MaPb == maPhongBanMoi))
                {
                    ModelState.AddModelError(nameof(nv.MaPb),
                        "Vui lòng chọn phòng ban hợp lệ. Mỗi nhân viên phải thuộc đúng một phòng ban.");
                }

                bool laTruongPhong = _db.PhongBans.Any(p => p.TruongPhong == nhanVienHienTai.MaNv);
                if (laTruongPhong && !string.Equals(maPhongBanCu, maPhongBanMoi, StringComparison.OrdinalIgnoreCase))
                {
                    ModelState.AddModelError(nameof(nv.MaPb),
                        "Hãy đổi trưởng phòng của phòng hiện tại trước khi chuyển nhân viên này.");
                }
            }

            if (!ModelState.IsValid)
            {
                NapDuLieuPhongBanFormCapNhat(nhanVienHienTai, nv.MaPb);
                return View("FormCapNhat", nv);
            }

            using var transaction = _db.Database.BeginTransaction();
            try
            {
                nhanVienHienTai.HoTen = nv.HoTen.Trim();
                nhanVienHienTai.NgaySinh = nv.NgaySinh;
                nhanVienHienTai.GioiTinh = nv.GioiTinh;
                nhanVienHienTai.Email = nv.Email.Trim();
                nhanVienHienTai.Sdt = nv.Sdt.Trim();
                nhanVienHienTai.DiaChi = string.IsNullOrWhiteSpace(nv.DiaChi) ? null : nv.DiaChi.Trim();

                bool daDoiPhongBan = false;
                if (User.IsInRole("QL"))
                {
                    daDoiPhongBan = !string.Equals(maPhongBanCu, maPhongBanMoi, StringComparison.OrdinalIgnoreCase);
                    nhanVienHienTai.MaPb = maPhongBanMoi;
                }

                // Lưu thay đổi Nhan_Vien trước, sau đó đếm lại sĩ số thực tế từ DB.
                _db.SaveChanges();

                if (User.IsInRole("QL") && daDoiPhongBan)
                {
                    if (!string.IsNullOrWhiteSpace(maPhongBanCu))
                    {
                        var phongBanCu = _db.PhongBans.FirstOrDefault(p => p.MaPb == maPhongBanCu);
                        if (phongBanCu != null)
                        {
                            phongBanCu.Soluong = _db.NhanViens.Count(x => x.MaPb == phongBanCu.MaPb);
                        }
                    }

                    if (!string.IsNullOrWhiteSpace(maPhongBanMoi))
                    {
                        var phongBanMoiEntity = _db.PhongBans.FirstOrDefault(p => p.MaPb == maPhongBanMoi);
                        if (phongBanMoiEntity != null)
                        {
                            phongBanMoiEntity.Soluong = _db.NhanViens.Count(x => x.MaPb == phongBanMoiEntity.MaPb);
                        }
                    }

                    _db.SaveChanges();
                }

                transaction.Commit();
            }
            catch (Exception)
            {
                transaction.Rollback();
                ModelState.AddModelError(string.Empty, "Lỗi không thể cập nhật nhân viên.");
                NapDuLieuPhongBanFormCapNhat(nhanVienHienTai, nv.MaPb);
                return View("FormCapNhat", nv);
            }

            if (User.IsInRole("QL"))
            {
                TempData["ThongBao"] = "Đã cập nhật thông tin nhân viên.";
                return RedirectToAction("Index");
            }

            TempData["ThongBao"] = "Đã cập nhật thông tin của bạn.";
            return RedirectToAction("FormCapNhat");
        }

        [Authorize(Roles = "QL")]
        public IActionResult ThietLapCaLam(string id)
        {
            NhanVien? nv = _db.NhanViens.Find(id);
            if (nv == null)
            {
                return NotFound();
            }

            CNhanVien n = CNhanVien.ChuyenDoi(nv);
            List<CaLamViec> ds = _db.CaLamViecs.ToList();
            ViewBag.CaLams = new SelectList(ds, "MaCa", "GioBatDau");

            return View(n);
        }

        private void NapDanhMucFormThem(string? maPbChon)
        {
            ViewBag.cv = new SelectList(_db.ChucVus.ToList(), "MaCv", "ChucVu1");
            ViewBag.PhongBans = new SelectList(
                _db.PhongBans.OrderBy(p => p.TenPb).ToList(), "MaPb", "TenPb", maPbChon);
        }

        private void NapDuLieuPhongBanFormCapNhat(NhanVien nhanVienHienTai, string? maPbChon)
        {
            if (User.IsInRole("QL"))
            {
                ViewBag.PhongBans = new SelectList(
                    _db.PhongBans.OrderBy(p => p.TenPb).ToList(), "MaPb", "TenPb", maPbChon);
            }
            else
            {
                ViewBag.TenPhongBan = nhanVienHienTai.MaPbNavigation?.TenPb ?? "Chưa phân phòng";
            }
        }
    }
}
