using He_Thong_Cham_Cong.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace He_Thong_Cham_Cong.Controllers
{
    public class CaLamController : Controller
    {
        private HeThongChamCongContext db = new HeThongChamCongContext();
        public async Task<IActionResult> Index()
        {
            List<CaLamViec> ds = await db.CaLamViecs.ToListAsync();
            return View(ds);
        }
        public async Task<IActionResult> ChiTiet(string id)
        {
            List<NhanVien> ds = await db.NhanViens.Include(nv => nv.MaCaNavigation).Where(maca => maca.MaCa == id).ToListAsync();
            ViewBag.soLuong = ds.Count();
            return View(ds);
        }
    }
}
