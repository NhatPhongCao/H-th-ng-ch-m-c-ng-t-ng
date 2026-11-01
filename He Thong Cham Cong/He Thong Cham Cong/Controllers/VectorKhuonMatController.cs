using Emgu.CV.Face;
using He_Thong_Cham_Cong.Models;
using He_Thong_Cham_Cong.Service;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Xml;

namespace He_Thong_Cham_Cong.Controllers
{
    public class VectorKhuonMatController : Controller
    {
        HeThongChamCongContext db = new HeThongChamCongContext();
        FaceService dichVu;
        
        public VectorKhuonMatController(FaceService DichVu, HeThongChamCongContext DB)
        {
            dichVu = DichVu;
            db = DB;
        }
        
        public async Task<IActionResult> Index(string id)
        {
            List<VectorKhuonMat> ds = await db.VectorKhuonMats.Include(nv => nv.MaNvNavigation).Where(nv=>nv.MaNv==id).ToListAsync();
            
            
            ViewBag.ID = id;
            return View(ds);
        }
        public async Task<IActionResult> FormThem(string id)
        {
            CVectorKhuonMat v = new CVectorKhuonMat
            {
                MaNv = id

            }; 
           


            return View(v);
        }
        public async Task<IActionResult> Them(CVectorKhuonMat v, IFormFile fileAnh)
        {
            ModelState.Remove("Vector");
            ModelState.Remove("MaNvNavigation");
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

                await db.VectorKhuonMats.AddAsync(CVectorKhuonMat.ChuyenDoi(v));
                await db.SaveChangesAsync();
                
            }
            catch(InvalidCastException ex)
            {
                ModelState.AddModelError("", ex.Message);
            }
            catch(Exception ex)
            {
                ModelState.AddModelError("", "Đã xảy ra lỗi khi lưu: " + ex.Message);
            }
            return RedirectToAction("Index", new { id = v.MaNv });
        }
        public async Task<IActionResult> Xoa(int id)
        {
            VectorKhuonMat? v = await db.VectorKhuonMats.FindAsync(id);
            if (v != null)
            {
                db.VectorKhuonMats.Remove(v);
                db.SaveChanges();
            }
            return RedirectToAction("Index",new NhanVien { MaNv=v.MaNv});
        }
    }
}
