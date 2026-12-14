using He_Thong_Cham_Cong.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace He_Thong_Cham_Cong.Controllers
{
    [Authorize(Roles = "QL")]
    public class CaLamController : Controller
    {
        private readonly HeThongChamCongContext _db;

        public CaLamController(HeThongChamCongContext context)
        {
            _db = context;
        }
        public IActionResult Index()
        {
            var caLams = _db.CaLamViecs.ToList();
            return View(caLams);
        }
        public IActionResult ChiTiet(string id, DateTime? ngay)
        {
            DateOnly ngayCanTim = DateOnly.FromDateTime(ngay ?? DateTime.Today);
            var phanCongs = _db.PhanCongs
                .Where(pc => pc.MaCa == id && pc.NgayLamViec == ngayCanTim)
                .ToList();

            ViewBag.soLuong = phanCongs.Count;
            return View(phanCongs);
        }
    }
}
