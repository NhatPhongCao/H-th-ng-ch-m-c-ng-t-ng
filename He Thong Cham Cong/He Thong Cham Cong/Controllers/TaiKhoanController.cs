using He_Thong_Cham_Cong.Models;
using He_Thong_Cham_Cong.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace He_Thong_Cham_Cong.Controllers
{
    public class TaiKhoanController : Controller
    {
        private readonly HeThongChamCongContext db;

        public TaiKhoanController(HeThongChamCongContext db)
        {
            this.db = db;
        }
       
        [HttpGet]
        public IActionResult DangNhap()
        {
            return View();
        }
        [HttpPost]
        public async Task<IActionResult> DangNhap(TaiKhoan tk)
        {
            if (ModelState.IsValid)
            {
                TaiKhoan? check = await db.TaiKhoans.FirstOrDefaultAsync(x => x.MaNv == tk.MaNv && x.MatKhau == tk.MatKhau);
                if (check != null)
                {
                    if (check.TrangThai == 1)
                    {
                        var claims = new List<Claim>
                                {
                                    new Claim(ClaimTypes.Name,check.MaNv),
                                    new Claim(ClaimTypes.Role,check.MaCv)

                                };

                        var claimsIdentity = new ClaimsIdentity(
                               claims, CookieAuthenticationDefaults.AuthenticationScheme);

                        await HttpContext.SignInAsync(
                            CookieAuthenticationDefaults.AuthenticationScheme,
                            new ClaimsPrincipal(claimsIdentity));

                        return RedirectToAction("Index", "LichSuChamCongCaNhan");
                    }

                    else
                    {
                        ModelState.AddModelError("", "Tài khoản này đã ngừng hoạt động");
                    }
                    
                        
                }
                else
                {
                    ModelState.AddModelError("", "tên đăng nhập hoặc mật khẩu không đúng");
                }
               
                return View(tk);
                
            } 
            return View("DangNhap");


        }
        public async Task<IActionResult> DangXuat()
        {
            await HttpContext.SignOutAsync(
                CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("DangNhap");
        }
        public IActionResult FormReset()
        {
            ViewBag.MaNv = User.Identity.Name;
            return View();
        }
        public async Task<IActionResult> DoiMatKhau(TaiKhoanViewModel model)
        {
            if (ModelState.IsValid)
            {
               TaiKhoan? tk = await db.TaiKhoans.FindAsync(model.MaNv);
                if (tk != null)
                {
                    if (tk.MatKhau == model.MatKhau)
                    {
                        tk.MatKhau = model.MatKhauMoi;
                        db.TaiKhoans.Update(tk);
                        await db.SaveChangesAsync();
                        return RedirectToAction("DangNhap");
                    }
                    else
                    {
                        ModelState.AddModelError("MatKhau", "Mật khẩu hiện tại không đúng");
                    }
                }
                else
                {
                    ModelState.AddModelError("", "Tài khoản không tồn tại");
                }
            }
            return View("FormReset");
        }
        public async Task<IActionResult> Index(string? search, int? trangThai)
        {
            IQueryable<TaiKhoan> truyVan = db.TaiKhoans
                .AsNoTracking()
                .Include(nv => nv.MaNvNavigation)
                .Include(cv => cv.MaCvNavigation);
            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();
                truyVan = truyVan.Where(tk => tk.MaNv.Contains(search) || tk.MaNvNavigation!.HoTen.Contains(search));
            }
            if(trangThai.HasValue)
            {
                truyVan = truyVan.Where(tk => tk.TrangThai == trangThai.Value);
            }
            ViewBag.TuKhoa = search;
            ViewBag.TrangThai = trangThai;
            return View(await truyVan.ToListAsync());
        }
        public async Task<IActionResult> KhoaTaiKhoan(string id)
        {
            TaiKhoan? tk = await db.TaiKhoans.FindAsync(id);
            if (tk != null)
            {
                tk.TrangThai = 0;
                db.TaiKhoans.Update(tk);
                await db.SaveChangesAsync();
            }
            return RedirectToAction("Index");
        }
        public async Task<IActionResult> DoiTrangThai(string id)
        {
            TaiKhoan? tk = await db.TaiKhoans.FindAsync(id);
            if (tk != null)
            {
                if(tk.TrangThai == 1)
                {
                    DateOnly ngayHienTai = DateOnly.FromDateTime(DateTime.Now);
                    bool coPhanCongTrongNgay = await db.PhanCongs.AnyAsync(cc => cc.Manv == tk.MaNv && cc.NgayLamViec == ngayHienTai);
                    if(coPhanCongTrongNgay)
                    {
                        TempData["Loi"] = $"Không thể ngừng hoạt động tài khoản [{tk.MaNv}] vì nhân viên này có lịch phân công trong ngày hôm nay.";
                        return RedirectToAction("Index");
                    }
                    else
                    {
                        tk.TrangThai = 0;
                    }
                }
                else
                {
                    tk.TrangThai = 1;
                }
               
                await db.SaveChangesAsync();
                TempData["ThongBao"] = (tk.TrangThai == 1)
        ? $"Đã kích hoạt lại tài khoản [{tk.MaNv}]."
        : $"Đã ngừng hoạt động tài khoản [{tk.MaNv}].";
            }
            return RedirectToAction("Index");
        }
        public async Task<IActionResult> ResetPassword(string id)
        {
            TaiKhoan? tk =await db.TaiKhoans.FindAsync(id);
            if (tk != null)
            {
                NhanVien? nv = await db.NhanViens.FindAsync(tk.MaNv);
                if (nv != null)
                {
                    string ngaySinhStr = nv.NgaySinh.ToString("ddMMyyyy");
                    tk.MatKhau = $"{nv.MaNv}{ngaySinhStr}";
                    await db.SaveChangesAsync();
                    TempData["ThongBao"] = $"Đã khôi phục mật khẩu cho tài khoản {nv.MaNv}";
                }
            }
            return RedirectToAction("Index");
        }
        
    }
}
