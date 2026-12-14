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
        public IActionResult Index(string?  tuKhoa)
        {
            IQueryable<NhanVien> truyVan = _db.NhanViens.Include(n => n.MaPbNavigation).AsNoTracking();

            if (tuKhoa!=null)
            {
                tuKhoa = tuKhoa.Trim();
                truyVan = truyVan.Where(n => n.MaNv.Contains(tuKhoa) ||
                    n.HoTen.Contains(tuKhoa) || n.Sdt.Contains(tuKhoa));
            }

            return View(truyVan.ToList());
        }
        [Authorize(Roles = "QL,NV,TP")]
        public IActionResult ChiTiet(string manv)
        {
            NhanVien? nv = _db.NhanViens.Include(n => n.MaPbNavigation).FirstOrDefault(n => n.MaNv == manv);
            if ((User.IsInRole("NV") || User.IsInRole("TP")) &&
                !string.Equals(User.Identity?.Name, manv, StringComparison.OrdinalIgnoreCase))
                return Forbid();
            if (nv == null) return NotFound();
            return View(nv);
        }
        [Authorize(Roles = "QL")]
        public IActionResult FormThem()
        {
            var chucVus = _db.ChucVus.ToList();
            ViewBag.cv = new SelectList(chucVus, "MaCv", "ChucVu1");
            ViewBag.PhongBans = new SelectList(_db.PhongBans.OrderBy(p => p.TenPb).ToList(), "MaPb", "TenPb");
            return View();

        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "QL")]
        public IActionResult Them(CNhanVien n)
        {
            if (string.IsNullOrWhiteSpace(n.MaPb) || !_db.PhongBans.Any(p => p.MaPb == n.MaPb))
            {
                ModelState.AddModelError(nameof(n.MaPb), "Vui lòng chọn phòng ban hợp lệ.");
                ViewBag.PhongBans = new SelectList(_db.PhongBans.OrderBy(p => p.TenPb).ToList(), "MaPb", "TenPb", n.MaPb);
                return View("FormThem", n);
            }
            try
            {
                _db.NhanViens.Add(CNhanVien.ChuyenDoi(n));
                string matKhauMacDinh = $"{n.MaNv}{n.NgaySinh:ddMMyyyy}";
                TaiKhoan taiKhoanMoi = new TaiKhoan
                {
                    MaNv = n.MaNv,
                    MatKhau = matKhauMacDinh,
                    MaCv = "NV",
                    TrangThai =1
                };
                _db.TaiKhoans.Add(taiKhoanMoi);
                ChucVu? cv = _db.ChucVus.Find("NV");
                if (cv != null)
                {
                    cv.Soluong++;
                }
                var phongBan = _db.PhongBans.Find(n.MaPb);
                if (phongBan != null)
                    phongBan.Soluong = (phongBan.Soluong ?? 0) + 1;
                _db.SaveChanges();
            }
            catch (Exception )
            {
                ModelState.AddModelError("", "Lỗi không thêm được nhân viên vui lòng thử lại");
                ViewBag.cv = new SelectList(_db.ChucVus.ToList(), "MaCv", "ChucVu1");
                ViewBag.PhongBans = new SelectList(
                    _db.PhongBans.OrderBy(p => p.TenPb).ToList(), "MaPb", "TenPb", n.MaPb);
                return View("FormThem", n);
            }
            return RedirectToAction("Index");

        }
        [Authorize(Roles = "QL,NV,TP")]
        public IActionResult FormCapNhat(string? id)
        {
            string? manv = id ?? User.Identity?.Name;
            if (string.IsNullOrWhiteSpace(manv)) return Unauthorized();
            if ((User.IsInRole("NV") || User.IsInRole("TP")) &&
                !string.Equals(User.Identity?.Name, manv, StringComparison.OrdinalIgnoreCase)) return Forbid();

            NhanVien? nv = _db.NhanViens.Include(n => n.MaPbNavigation).FirstOrDefault(n => n.MaNv == manv);
            if (nv != null)
            {
                CNhanVien nvTam = CNhanVien.ChuyenDoi(nv);
                if (User.IsInRole("QL"))
                    ViewBag.PhongBans = new SelectList(_db.PhongBans.OrderBy(p => p.TenPb).ToList(), "MaPb", "TenPb", nv.MaPb);
                else
                    ViewBag.TenPhongBan = nv.MaPbNavigation?.TenPb ?? "Chưa phân phòng";
                return View(nvTam);
            }
            return View("ChiTiet", nv);
               

        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "QL,NV,TP")]
        public IActionResult CapNhat(CNhanVien nv)
        {
            if ((User.IsInRole("NV") || User.IsInRole("TP")) &&
                !string.Equals(User.Identity?.Name, nv.MaNv, StringComparison.OrdinalIgnoreCase))
                return Forbid();

            // Lấy nhân viên đang có trong cơ sở dữ liệu để cập nhật trực tiếp bản ghi đó.
            var nhanVienHienTai = _db.NhanViens
                .Include(n => n.MaPbNavigation)
                .FirstOrDefault(n => n.MaNv == nv.MaNv);
            if (nhanVienHienTai == null) return NotFound();

            string? maPhongBanCu = nhanVienHienTai.MaPb;
            string? maPhongBanMoi = string.IsNullOrWhiteSpace(nv.MaPb)
                ? null
                : nv.MaPb.Trim();

            // Nhân viên thường không được tự đổi phòng ban.
            if (User.IsInRole("NV"))
                maPhongBanMoi = maPhongBanCu;

            if (maPhongBanMoi != null && !_db.PhongBans.Any(p => p.MaPb == maPhongBanMoi))
            {
                ModelState.AddModelError(nameof(nv.MaPb), "Phòng ban được chọn không tồn tại.");
            }

            bool laTruongPhong = _db.PhongBans.Any(p => p.TruongPhong == nv.MaNv);
            if (laTruongPhong && maPhongBanCu != maPhongBanMoi)
            {
                ModelState.AddModelError(nameof(nv.MaPb),
                    "Hãy đổi trưởng phòng của phòng hiện tại trước khi chuyển nhân viên này.");
            }

            if (!ModelState.IsValid)
            {
                if (User.IsInRole("QL"))
                    ViewBag.PhongBans = new SelectList(_db.PhongBans.OrderBy(p => p.TenPb).ToList(), "MaPb", "TenPb", nv.MaPb);
                else
                    ViewBag.TenPhongBan = nhanVienHienTai.MaPbNavigation?.TenPb ?? "Chưa phân phòng";
                return View("FormCapNhat", nv);
            }

            try
            {
                // Cập nhật từng thông tin nhân viên.
                nhanVienHienTai.HoTen = nv.HoTen;
                nhanVienHienTai.NgaySinh = nv.NgaySinh;
                nhanVienHienTai.GioiTinh = nv.GioiTinh;
                nhanVienHienTai.Email = nv.Email;
                nhanVienHienTai.Sdt = nv.Sdt;
                nhanVienHienTai.DiaChi = nv.DiaChi;

                // Chỉ quản lý mới được đổi phòng ban.
                if (User.IsInRole("QL"))
                {
                    nhanVienHienTai.MaPb = maPhongBanMoi;
                    nhanVienHienTai.MaPbNavigation = maPhongBanMoi == null
                        ? null
                        : _db.PhongBans.Find(maPhongBanMoi);

                    // Nếu nhân viên chuyển phòng, cập nhật số lượng của hai phòng.
                    if (maPhongBanCu != maPhongBanMoi)
                    {
                        var phongBanCu = maPhongBanCu == null ? null : _db.PhongBans.Find(maPhongBanCu);
                        var phongBanMoiEntity = maPhongBanMoi == null ? null : _db.PhongBans.Find(maPhongBanMoi);

                        if (phongBanCu != null)
                            phongBanCu.Soluong = Math.Max(0, (phongBanCu.Soluong ?? 0) - 1);

                        if (phongBanMoiEntity != null)
                            phongBanMoiEntity.Soluong = (phongBanMoiEntity.Soluong ?? 0) + 1;
                    }
                }

                _db.SaveChanges();
            }
            catch (Exception)
            {
                ModelState.AddModelError("", "Lỗi không thể cập nhật nhân viên");
                if (User.IsInRole("QL"))
                    ViewBag.PhongBans = new SelectList(_db.PhongBans.OrderBy(p => p.TenPb).ToList(), "MaPb", "TenPb", nv.MaPb);
                else
                    ViewBag.TenPhongBan = nhanVienHienTai.MaPbNavigation?.TenPb ?? "Chưa phân phòng";
                return View("FormCapNhat", nv);
            }

            if (User.IsInRole("QL"))
            {
                TempData["ThongBao"] = "Đã cập nhật thông tin nhân viên.";
                return RedirectToAction("Index");
            }

            TempData["ThongBao"] = "Đã cập nhật thông tin của bạn.";
            ViewBag.TenPhongBan = nhanVienHienTai.MaPbNavigation?.TenPb ?? "Chưa phân phòng";
            return View("FormCapNhat", nv);
        }
        [Authorize(Roles = "QL")]
        public IActionResult ThietLapCaLam(string id)
        {
            NhanVien? nv = _db.NhanViens.Find(id);
            if (nv == null) return NotFound();

            CNhanVien n = CNhanVien.ChuyenDoi(nv);

            List<CaLamViec> ds = _db.CaLamViecs.ToList();

            ViewBag.CaLams = new SelectList(ds, "MaCa", "GioBatDau");

            return View(n);
        }
        
      }
}
