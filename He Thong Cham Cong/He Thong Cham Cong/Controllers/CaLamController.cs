using He_Thong_Cham_Cong.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace He_Thong_Cham_Cong.Controllers
{
    public class CaLamController : Controller
    {
        private readonly HeThongChamCongContext db;

        public CaLamController(HeThongChamCongContext db)
        {
            this.db = db;
        }
        public async Task<IActionResult> Index()
        {
            List<CaLamViec> ds = await db.CaLamViecs.ToListAsync();
            return View(ds);
        }
        public async Task<IActionResult> ChiTiet(string id, DateTime? ngay)
        {
            DateOnly ngayCanTim = DateOnly.FromDateTime(ngay ?? DateTime.Today);
            List<PhanCong> ds = await db.PhanCongs
                .Where(pc => pc.MaCa == id && pc.NgayLamViec == ngayCanTim)
                .ToListAsync();

            ViewBag.soLuong = ds.Count;
            return View(ds);
        }
    }
}
