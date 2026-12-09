using Emgu.CV.Face;
using He_Thong_Cham_Cong.Models;
using He_Thong_Cham_Cong.Service;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Xml;

namespace He_Thong_Cham_Cong.Controllers
{
    public class KhuonMatController : Controller
    {
        private readonly HeThongChamCongContext db;
        private readonly FaceService dichVu;
        
        public KhuonMatController(FaceService dichVu, HeThongChamCongContext db)
        {
            this.dichVu = dichVu;
            this.db = db;
        }
        
        public async Task<IActionResult> Index(string id)
        {
            List<KhuonMat> ds = await db.KhuonMats.Include(nv => nv.MaNvNavigation).Where(nv=>nv.MaNv==id).ToListAsync();
            
            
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
        public async Task<IActionResult> Them(CKhuonMat v, IFormFile fileAnh)
        {
            
            if (fileAnh == null || fileAnh.Length == 0)
            {
                ModelState.AddModelError("", "Ảnh không hợp lệ");
                return View("FormThem", v);
            }
            try
            {
                string chuoiVector = dichVu.TrichXuatVector(fileAnh);
                v.Vector = chuoiVector;
                v.NgayTao = DateTime.Now;
                

                await db.KhuonMats.AddAsync(CKhuonMat.ChuyenDoi(v));
                await db.SaveChangesAsync();
                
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
        public async Task<IActionResult> Xoa(int id)
        {
            KhuonMat? v = await db.KhuonMats.FindAsync(id);
            if (v != null)
            {
                db.KhuonMats.Remove(v);
                await db.SaveChangesAsync();
            }
            return RedirectToAction("Index", new { id = v?.MaNv });
        }
    }
}
