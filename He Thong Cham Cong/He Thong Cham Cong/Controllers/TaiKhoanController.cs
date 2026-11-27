using Emgu.CV.Features2D;
using He_Thong_Cham_Cong.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace He_Thong_Cham_Cong.Controllers
{
    public class TaiKhoanController : Controller
    {
        HeThongChamCongContext db = new HeThongChamCongContext();
       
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
    }
}
