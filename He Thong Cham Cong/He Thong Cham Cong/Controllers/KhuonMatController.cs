using Emgu.CV.Face;
using He_Thong_Cham_Cong.Models;
using He_Thong_Cham_Cong.Service;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using System.Xml;

namespace He_Thong_Cham_Cong.Controllers
{
    [Authorize(Roles = "QL")]
    public class KhuonMatController : Controller
    {
        private readonly HeThongChamCongContext db;
        private readonly FaceService dichVu;
        
        public KhuonMatController(FaceService dichVu, HeThongChamCongContext db)
        {
            this.dichVu = dichVu;
            this.db = db;
        }
        
        public IActionResult Index(string id)
        {
            List<KhuonMat> ds = db.KhuonMats.Include(nv => nv.MaNvNavigation).Where(nv=>nv.MaNv==id).ToList();
            
            
            ViewBag.ID = id;
            return View(ds);
        }
        public IActionResult FormThem(string id)
        {
            CKhuonMat v = new CKhuonMat
            {
                MaNv = id

            }; 
           


            return View(v);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Them(CKhuonMat v, IFormFile fileAnh)
        {
            
            if (fileAnh == null || fileAnh.Length == 0 || fileAnh.Length > 10 * 1024 * 1024)
            {
                ModelState.AddModelError("", "Ảnh không hợp lệ hoặc vượt quá 10 MB.");
                return View("FormThem", v);
            }
            try
            {
                string chuoiVector = dichVu.TrichXuatVector(fileAnh);
                v.Vector = chuoiVector;
                v.NgayTao = DateTime.Now;
                

                db.KhuonMats.Add(CKhuonMat.ChuyenDoi(v));
                db.SaveChanges();
                
            }
            catch(InvalidCastException ex)
            {
                ModelState.AddModelError("", ex.Message);
                return View("FormThem", v);
            }
            catch(Exception ex)
            {
                ModelState.AddModelError("", "Đã xảy ra lỗi khi lưu: " + ex.Message);
                return View("FormThem", v);
            }
            return RedirectToAction("Index", new { id = v.MaNv });
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Xoa(int id)
        {
            KhuonMat? v = db.KhuonMats.Find(id);
            if (v != null)
            {
                db.KhuonMats.Remove(v);
                db.SaveChanges();
            }
            return RedirectToAction("Index", new { id = v?.MaNv });
        }
    }
}
