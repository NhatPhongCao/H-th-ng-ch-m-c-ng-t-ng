using He_Thong_Cham_Cong.Models;
using He_Thong_Cham_Cong.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace He_Thong_Cham_Cong.Controllers
{
    
    public class TaiKhoanController : Controller
    {
        private readonly HeThongChamCongContext _db;

        public TaiKhoanController(HeThongChamCongContext context)
        {
            _db = context;
        }

        [AllowAnonymous]
        [HttpGet]
        public IActionResult DangNhap()
        {
            return View();
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DangNhap(TaiKhoan tk)
        {
            if (!ModelState.IsValid)
            {
                return View(tk);
            }

            var taiKhoan = await _db.TaiKhoans
                .FirstOrDefaultAsync(x => x.MaNv == tk.MaNv && x.MatKhau == tk.MatKhau);

            if (taiKhoan == null)
            {
                ModelState.AddModelError(string.Empty, "Tên đăng nhập hoặc mật khẩu không đúng");
                return View(tk);
            }

            if (taiKhoan.TrangThai != 1)
            {
                ModelState.AddModelError(string.Empty, "Tài khoản này đã ngừng hoạt động");
                return View(tk);
            }

            if (string.IsNullOrWhiteSpace(taiKhoan.MaCv))
            {
                ModelState.AddModelError(string.Empty, "Tài khoản chưa được gán chức vụ.");
                return View(tk);
            }

            var claims = new[]
            {
                new Claim(ClaimTypes.Name, taiKhoan.MaNv),
                new Claim(ClaimTypes.Role, taiKhoan.MaCv),
                
            };
            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity));

            return RedirectToAction("Index", "LichSuChamCongCaNhan");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DangXuat()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("DangNhap");
        }

        [HttpGet]
        [Authorize(Roles = "QL,TP,NV")]
        public IActionResult FormReset()
        {
            return View(new TaiKhoanViewModel { MaNv = User.Identity?.Name ?? string.Empty });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "QL,TP,NV")]
        public async Task<IActionResult> DoiMatKhau(TaiKhoanViewModel model)
        {
            string? maNvDangNhap = User.Identity?.Name;
            if (string.IsNullOrWhiteSpace(maNvDangNhap) || model.MaNv != maNvDangNhap)
                return Forbid();

            if (!ModelState.IsValid)
            {
                model.MaNv = maNvDangNhap;
                return View("FormReset", model);
            }

            var taiKhoan = await _db.TaiKhoans.FindAsync(model.MaNv);
            if (taiKhoan == null)
            {
                ModelState.AddModelError(string.Empty, "Tài khoản không tồn tại");
                return View("FormReset", model);
            }

            if (taiKhoan.MatKhau != model.MatKhau)
            {
                ModelState.AddModelError("MatKhau", "Mật khẩu hiện tại không đúng");
                model.MaNv = maNvDangNhap;
                return View("FormReset", model);
            }

            taiKhoan.MatKhau = model.MatKhauMoi;
            await _db.SaveChangesAsync();
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("DangNhap");
        }
        [Authorize(Roles = "QL")]
        public async Task<IActionResult> Index(string? search, int? trangThai)
        {
            IQueryable<TaiKhoan> truyVan = _db.TaiKhoans
                .AsNoTracking()
                .Include(nv => nv.MaNvNavigation)
                .Include(cv => cv.MaCvNavigation);
            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();
                truyVan = truyVan.Where(tk => tk.MaNv.Contains(search) || tk.MaNvNavigation!.HoTen.Contains(search));
            }
            if (trangThai.HasValue)
            {
                truyVan = truyVan.Where(tk => tk.TrangThai == trangThai.Value);
            }
            ViewBag.TuKhoa = search;
            ViewBag.TrangThai = trangThai;
            return View(await truyVan.ToListAsync());
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "QL")]
        public async Task<IActionResult> KhoaTaiKhoan(string id)
        {
            TaiKhoan? tk = await _db.TaiKhoans.FindAsync(id);
            if (tk != null && tk.TrangThai == 1)
            {
                if (string.Equals(id, User.Identity?.Name, StringComparison.OrdinalIgnoreCase))
                {
                    TempData["Loi"] = "Bạn không thể tự khóa tài khoản đang sử dụng.";
                    return RedirectToAction("Index");
                }

                DateOnly ngayHienTai = DateOnly.FromDateTime(DateTime.Now);
                bool coPhanCongSapToi = await _db.PhanCongs
                    .AnyAsync(pc => pc.Manv == tk.MaNv && pc.NgayLamViec >= ngayHienTai);
                if (coPhanCongSapToi)
                {
                    TempData["Loi"] = $"Không thể ngừng hoạt động tài khoản [{tk.MaNv}] vì nhân viên này còn lịch phân công hôm nay hoặc trong tương lai.";
                    return RedirectToAction("Index");
                }

                tk.TrangThai = 0;
                await _db.SaveChangesAsync();
            }
            return RedirectToAction("Index");
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "QL")]
        public async Task<IActionResult> DoiTrangThai(string id)
        {
            TaiKhoan? tk = await _db.TaiKhoans.FindAsync(id);
            if (tk != null)
            {
                if(tk.TrangThai == 1)
                {
                    if (string.Equals(id, User.Identity?.Name, StringComparison.OrdinalIgnoreCase))
                    {
                        TempData["Loi"] = "Bạn không thể tự khóa tài khoản đang sử dụng.";
                        return RedirectToAction("Index");
                    }

                    DateOnly ngayHienTai = DateOnly.FromDateTime(DateTime.Now);
                    bool coPhanCongSapToi = await _db.PhanCongs
                        .AnyAsync(pc => pc.Manv == tk.MaNv && pc.NgayLamViec >= ngayHienTai);
                    if (coPhanCongSapToi)
                    {
                        TempData["Loi"] = $"Không thể ngừng hoạt động tài khoản [{tk.MaNv}] vì nhân viên này còn lịch phân công hôm nay hoặc trong tương lai.";
                        return RedirectToAction("Index");
                    }
                    tk.TrangThai = 0;
                }
                else
                {
                    tk.TrangThai = 1;
                }
               
                await _db.SaveChangesAsync();
                TempData["ThongBao"] = (tk.TrangThai == 1)
        ? $"Đã kích hoạt lại tài khoản [{tk.MaNv}]."
        : $"Đã ngừng hoạt động tài khoản [{tk.MaNv}].";
            }
            return RedirectToAction("Index");
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize (Roles ="QL")]
        
        public async Task<IActionResult> ResetPassword(string id)
        {
            TaiKhoan? tk = await _db.TaiKhoans.FindAsync(id);
            if (tk != null)
            {
                NhanVien? nv = await _db.NhanViens.FindAsync(tk.MaNv);
                if (nv != null)
                {
                    string ngaySinhStr = nv.NgaySinh.ToString("ddMMyyyy");
                    tk.MatKhau = $"{nv.MaNv}{ngaySinhStr}";
                    await _db.SaveChangesAsync();
                    TempData["ThongBao"] = $"Đã khôi phục mật khẩu cho tài khoản {nv.MaNv}";
                }
            }
            return RedirectToAction("Index");
        }

    }
}
