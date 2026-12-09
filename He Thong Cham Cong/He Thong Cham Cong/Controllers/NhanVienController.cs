using Microsoft.AspNetCore.Authorization;
using He_Thong_Cham_Cong.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc.Rendering;
namespace He_Thong_Cham_Cong.Controllers
{
    //[Authorize(Roles ="QL")]
    public class NhanVienController : Controller
    {
        private readonly HeThongChamCongContext db;

        public NhanVienController(HeThongChamCongContext db)
        {
            this.db = db;
        }

        public async Task<IActionResult> Index(string?  tuKhoa)
        {
            IQueryable<NhanVien> truyVan = db.NhanViens.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(tuKhoa))
            {
                tuKhoa = tuKhoa.Trim();
                truyVan = truyVan.Where(n => n.MaNv.Contains(tuKhoa) ||
                    n.HoTen.Contains(tuKhoa) || n.Sdt.Contains(tuKhoa));
            }

            return View(await truyVan.ToListAsync());
        }
        public async Task<IActionResult> ChiTiet(string manv)
        {
            NhanVien? nv = await db.NhanViens.FindAsync(manv);
            if (nv == null)
            {
                return RedirectToAction("Index");
            }
            return View(nv);
        }
        //public async Task<IActionResult> CanhBao(string id)
        //{


        //        NhanVien? nv = await db.NhanViens.FindAsync(id);
        //        if (nv == null)
        //        {
        //            return RedirectToAction("Index");
        //        }
              
        //         TempData["XacNhan"] = $"Bạn có thật sự muốn xóa nhân viên {nv.HoTen}";

        //        return RedirectToAction("ChiTiet",nv);



        //}
  
        //public async Task<IActionResult> Xoa(string id)
        //{


        //    NhanVien? nv = await db.NhanViens.FindAsync(id);
        //    if (nv == null)
        //    {
        //        return RedirectToAction("Index");
        //    }

        //    try
        //    {
                
        //        db.NhanViens.Remove(nv);
        //        await db.SaveChangesAsync();
        //    }
        //    catch(Exception)
        //    {
        //        ModelState.AddModelError("", "Không thể xóa nhân viên vì còn dữ liệu hoạt động trong hệ thống");
        //        return View("ChiTiet", nv);
        //    }

        //    return RedirectToAction("Index");

        //}
        
        public async Task<IActionResult> FormThem()
        {
            List<ChucVu> dsCV = await db.ChucVus.ToListAsync();
            ViewBag.cv = new SelectList(dsCV, "MaCv", "ChucVu1");
            return View();

        }
        public async Task<IActionResult> Them(CNhanVien n)
        {
            try
            {
                await db.NhanViens.AddAsync(CNhanVien.ChuyenDoi(n));
                string ngaySinhStr = n.NgaySinh.ToString("ddMMyyyy");
                string matKhauMacDinh = $"{n.MaNv}{ngaySinhStr}";
                TaiKhoan taiKhoanMoi = new TaiKhoan
                {
                    MaNv = n.MaNv,
                    MatKhau = matKhauMacDinh,
                    MaCv = "NV",
                    TrangThai =1
                };
                await db.TaiKhoans.AddAsync(taiKhoanMoi);
                ChucVu? cv = await db.ChucVus.FindAsync("NV");
                if (cv != null)
                {
                    cv.Soluong++;
                }
                await db.SaveChangesAsync();
            }
            catch (Exception )
            {
                ModelState.AddModelError("", "Lỗi không thêm được nhân viên vui lòng thử lại");
                return View("FormThem");
            }
            return RedirectToAction("Index");

        }
        [Authorize(Roles = "QL,NV")]
        public async Task<IActionResult> FormCapNhat(string? id)
        {
            string manv = id ?? User.Identity.Name;
            NhanVien? nv = await db.NhanViens.FindAsync(manv);
            if (nv != null)
            {
                CNhanVien nvTam = CNhanVien.ChuyenDoi(nv);
               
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
                await db.SaveChangesAsync();
            }catch(Exception)
            {
                ModelState.AddModelError("", "Lỗi không thể cập nhật nhân viên");
                return View("FormCapNhat", nv);
            }
            if(User.IsInRole("QL"))
                return RedirectToAction("Index");
            return View("FormCapNhat", nv);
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
        
      }
}
