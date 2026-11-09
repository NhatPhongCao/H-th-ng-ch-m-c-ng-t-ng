using He_Thong_Cham_Cong.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using static System.Runtime.InteropServices.JavaScript.JSType;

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
        public async Task<IActionResult> ChiTiet(string id, DateTime? ngay)
        {
            DateTime ngayCanTim = DateTime.Today;
            if (ngay != null)
            {
                ngayCanTim = ngay.Value;
            }
            List <PhanCong> ds = await db.PhanCongs
                .Where(pc => pc.MaCa == id && pc.NgayLamViec.ToShortDateString() == ngayCanTim.ToShortDateString()).ToListAsync();



            ViewBag.soLuong = ds.Count();
            return View(ds);
        }
    }
}
