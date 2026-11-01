using Microsoft.AspNetCore.Mvc;


using He_Thong_Cham_Cong.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc.Rendering;
using Emgu.CV.CvEnum;
namespace He_Thong_Cham_Cong.Controllers
{
    public class NhanVienController : Controller
    {
        HeThongChamCongContext db = new HeThongChamCongContext();

        public async Task<IActionResult> Index()
        {
            List<NhanVien> ds = await db.NhanViens.Include(ca=>ca.MaCaNavigation).ToListAsync();

            return View(ds);
        }
        public async Task<IActionResult> ChiTiet(string manv)
        {
            NhanVien? nv = await db.NhanViens.Include(ca=>ca.MaCaNavigation).FirstOrDefaultAsync(nv=>nv.MaNv==manv);
            if (nv == null)
            {
                return RedirectToAction("Index");
            }
            return View(nv);
        }
        public async Task<IActionResult> CanhBao(string id)
        {


                NhanVien? nv = await db.NhanViens.FindAsync(id);
                if (nv == null)
                {
                    return RedirectToAction("Index");
                }
              
                 TempData["XacNhan"] = $"Bạn có thật sự muốn xóa nhân viên {nv.HoTen}";

                return RedirectToAction("ChiTiet",nv);



        }
        public async Task<IActionResult> Xoa(string id)
        {


            NhanVien? nv = await db.NhanViens.FindAsync(id);
            if (nv == null)
            {
                return RedirectToAction("Index");
            }

            try
            {
                db.NhanViens.Remove(nv);
                await db.SaveChangesAsync();
            }
            catch(Exception)
            {
                ModelState.AddModelError("", "Không thể xóa nhân viên vì còn dữ liệu hoạt động trong hệ thống");
                return View("ChiTiet", nv);
            }

            return RedirectToAction("Index");

        }
        
        public async Task<IActionResult> FormThem()
        {
            List<PhongBan> ds = await db.PhongBans.ToListAsync();
            ViewBag.PhongBans = new SelectList(ds,"MaPb","TenPhongBan") ;
            return View();

        }
        public async Task<IActionResult> Them(CNhanVien n)
        {
            try
            {
                await db.NhanViens.AddAsync(CNhanVien.ChuyenDoi(n));
                await db.SaveChangesAsync();
            }
            catch (Exception )
            {
                ModelState.AddModelError("", "Lỗi không thêm được nhân viên vui lòng thử lại");
                return View("FormThem");
            }
            return RedirectToAction("Index");

        }
        public async Task<IActionResult> FormCapNhat(string id)
        {
            NhanVien? nv = await db.NhanViens.FindAsync(id);
            if (nv != null)
            {
                CNhanVien nvTam = CNhanVien.ChuyenDoi(nv);
                List<PhongBan> ds = await db.PhongBans.ToListAsync();
                ViewBag.PhongBans = new SelectList(ds, "MaPb", "TenPhongBan");
                return View(nvTam);
            }
            return View("ChiTiet", nv);
               

        }
        public async Task<IActionResult> CapNhat(CNhanVien nv)
        {
            try
            {
                NhanVien nvSauCapNhat = CNhanVien.ChuyenDoi(nv);
                db.Update(nvSauCapNhat);
                db.SaveChanges();
            }catch(Exception)
            {
                ModelState.AddModelError("", "Lỗi không thể cập nhật nhân viên");
                return View("FormCapNhat", nv);
            }
            return RedirectToAction("Index");
        }
        public async Task<IActionResult> ThietLapCaLam(string id)
        {
            NhanVien? nv = await db.NhanViens.FindAsync(id);
            if (nv == null) return NotFound();

            CNhanVien n = CNhanVien.ChuyenDoi(nv);

            List<CaLamViec> ds = await db.CaLamViecs.ToListAsync();

            // Sử dụng tên thuộc tính mới "ThoiGianHienThi"
            ViewBag.CaLams = new SelectList(ds, "MaCa", "GioBatDau");

            return View(n);
        }
        public async Task<IActionResult> LuuThietLapCaLam(CNhanVien nv)

        {
            NhanVien? n = await db.NhanViens.FindAsync(nv.MaNv);
            n.MaCa = nv.MaCa;
            db.Update(n);
            await db.SaveChangesAsync();
            return RedirectToAction("Index");
        }
      }
}
