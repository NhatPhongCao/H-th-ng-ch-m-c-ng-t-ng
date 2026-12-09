using He_Thong_Cham_Cong.Models;
using He_Thong_Cham_Cong.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;


namespace He_Thong_Cham_Cong.Controllers
{
    public class PhanCongController : Controller
    {
        private readonly HeThongChamCongContext db;

        public PhanCongController(HeThongChamCongContext db)
        {
            this.db = db;
        }
        public async Task<IActionResult> Index(string id, DateTime? date)
        {
            if (date == null)
            {
                date = DateTime.Today;
            }
            DateOnly ngayCanTim = DateOnly.FromDateTime(date.Value);
            List<PhanCong> ds = await db.PhanCongs.Include(nv => nv.ManvNavigation).Where(pc => pc.MaCa == id && pc.NgayLamViec == ngayCanTim).ToListAsync();
            ViewBag.soLuong = ds.Count();
            ViewBag.maCa = id;
            ViewBag.NgayChon = ngayCanTim.ToString("yyyy-MM-dd");
            return View(ds);
        }
        [HttpGet]
        public async Task<IActionResult> FormThietLap(string? id, ThietLapCaLamViewModel model)
        {
            model.MaCa ??= id;
            model.NgayBatDau ??= DateTime.Today;
            model.NgayKetThuc ??= DateTime.Today;
            ModelState.Clear();
            await NapDuLieuFormAsync(model);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LuuThietLap(ThietLapCaLamViewModel model)
        {
            if (model.NgayBatDau.HasValue && model.NgayKetThuc.HasValue &&
                model.NgayBatDau.Value.Date > model.NgayKetThuc.Value.Date)
            {
                ModelState.AddModelError("NgayKetThuc", "Ngày kết thúc phải bằng hoặc sau ngày bắt đầu.");
            }

            if (model.NgayBatDau < DateTime.Today)
            {
                ModelState.AddModelError("NgayBatDau", "Ngày bắt đầu không được là ngày trong quá khứ.");
            }

            if (!string.IsNullOrWhiteSpace(model.MaCa) &&
                !await db.CaLamViecs.AnyAsync(ca => ca.MaCa == model.MaCa))
            {
                ModelState.AddModelError("MaCa", "Ca làm được chọn không tồn tại.");
            }

            List<string> maNhanViens = (model.MaNhanViens ?? [])
                .Where(maNv => !string.IsNullOrWhiteSpace(maNv))
                .Distinct()
                .ToList();
            if (maNhanViens.Count == 0)
            {
                ModelState.AddModelError("MaNhanViens", "Vui lòng chọn ít nhất một nhân viên.");
            }

            if (!ModelState.IsValid)
            {
                await NapDuLieuFormAsync(model);
                return View("FormThietLap", model);
            }

            DateOnly ngayBatDau = DateOnly.FromDateTime(model.NgayBatDau!.Value.Date);
            DateOnly ngayKetThuc = DateOnly.FromDateTime(model.NgayKetThuc!.Value.Date);
            List<string> nhanVienHopLe = await db.NhanViens
                .Where(nv => maNhanViens.Contains(nv.MaNv) &&
                    db.TaiKhoans.Any(tk=>tk.MaNv == nv.MaNv && tk.TrangThai == 1) &&
                    !db.PhanCongs.Any(pc => pc.Manv == nv.MaNv &&
                        pc.NgayLamViec >= ngayBatDau && pc.NgayLamViec <= ngayKetThuc))
                .Select(nv => nv.MaNv)
                .ToListAsync();

            if (nhanVienHopLe.Count != maNhanViens.Count)
            {
                ModelState.AddModelError(nameof(model.MaNhanViens),
                    "Một hoặc nhiều nhân viên đã có ca trong khoảng ngày này hoặc không tồn tại. Vui lòng tải lại danh sách.");
                await NapDuLieuFormAsync(model);
                return View("FormThietLap", model);
            }

            var phanCongs = new List<PhanCong>();
            foreach (string maNv in nhanVienHopLe)
            {
                for (DateOnly ngay = ngayBatDau; ; ngay = ngay.AddDays(1))
                {
                    phanCongs.Add(new PhanCong
                    {
                        Manv = maNv,
                        MaCa = model.MaCa!,
                        NgayLamViec = ngay
                    });

                    if (ngay == ngayKetThuc)
                    {
                        break;
                    }
                }
            }

            try
            {
                db.PhanCongs.AddRange(phanCongs);
                await db.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError(string.Empty, "Không thể lưu phân công; dữ liệu có thể vừa được cập nhật. Vui lòng tải lại danh sách và thử lại.");
                await NapDuLieuFormAsync(model);
                return View("FormThietLap", model);
            }

            TempData["ThongBao"] = "Đã thiết lập ca làm cho nhân viên được chọn.";
            return RedirectToAction(nameof(Index), new
            {
                id = model.MaCa,
                date = ngayBatDau.ToString("yyyy-MM-dd")
            });
        }

        private async Task NapDuLieuFormAsync(ThietLapCaLamViewModel model)
        {
            var caLams = await db.CaLamViecs.AsNoTracking().OrderBy(ca => ca.MaCa).ToListAsync();
            model.DanhSachCa = caLams.Select(ca => new SelectListItem
            {
                Value = ca.MaCa,
                Text = $"{ca.MaCa} ({ca.GioBatDau:HH:mm} - {ca.GioKetThuc:HH:mm})",
                Selected = ca.MaCa == model.MaCa
            }).ToList();

            if (!model.NgayBatDau.HasValue || !model.NgayKetThuc.HasValue || string.IsNullOrWhiteSpace(model.MaCa))
            {
                return;
            }
            if(model.NgayBatDau.Value.Date< DateTime.Today)
            {
                ModelState.AddModelError("NgayBatDau", "Ngày bắt đầu không được là ngày trong quá khứ");
                return;
            }
            if (model.NgayBatDau.Value.Date > model.NgayKetThuc.Value.Date)
            {
                ModelState.AddModelError("NgayKetThuc", "Ngày kết thúc phải bằng hoặc sau ngày bắt đầu.");
                return;
            }

            if (!caLams.Any(ca => ca.MaCa == model.MaCa))
            {
                ModelState.AddModelError("MaCa", "Vui lòng chọn ca làm hợp lệ.");
                return;
            }

            DateOnly ngayBatDau = DateOnly.FromDateTime(model.NgayBatDau.Value.Date);
            DateOnly ngayKetThuc = DateOnly.FromDateTime(model.NgayKetThuc.Value.Date);
            model.DaTaiDanhSachNhanVien = true;
            model.DanhSachNhanVien = await db.NhanViens
                .Where(nv => db.TaiKhoans.Any(tk => tk.MaNv == nv.MaNv && tk.TrangThai == 1))
                .Where(nv => !db.PhanCongs.Any(pc => pc.Manv == nv.MaNv &&
                    pc.NgayLamViec >= ngayBatDau && pc.NgayLamViec <= ngayKetThuc))
                .OrderBy(nv => nv.HoTen)
                .ToListAsync();
        }

    }
}
