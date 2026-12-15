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

            NhanVien? nv = _db.NhanViens
                .Include(n => n.MaPbNavigation)
                .FirstOrDefault(n => n.MaNv == manv);

            if (nv == null)
            {
                return NotFound();
            }

            CNhanVien nvTam = CNhanVien.ChuyenDoi(nv);
            ViewBag.PhongBan = nv.MaPbNavigation?.TenPb ?? "chưa phân phòng";
            
           

            return View(nvTam);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "QL,NV,TP")]
        public IActionResult CapNhat(CNhanVien nv)
        {
            
            
            var nhanVienHienTai = _db.NhanViens.AsNoTracking()
                .Include(n => n.MaPbNavigation)
                .FirstOrDefault(n => n.MaNv == nv.MaNv);
            if (nhanVienHienTai == null)
            {
                return NotFound();
            }
          

            if (!ModelState.IsValid)
            {
                NapDuLieuPhongBanFormCapNhat(nhanVienHienTai, nv.MaPb);
                return View("FormCapNhat", nv);
            }

           
            try
            {
                
                _db.Update(CNhanVien.ChuyenDoi(nv));

                
                _db.SaveChanges();

                
            }
            catch (Exception)
            {
                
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
