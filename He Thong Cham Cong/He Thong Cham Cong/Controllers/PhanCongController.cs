using He_Thong_Cham_Cong.Models;
using He_Thong_Cham_Cong.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;


namespace He_Thong_Cham_Cong.Controllers
{
    [Authorize(Roles = "QL")]
    public class PhanCongController : Controller
    {
        private readonly HeThongChamCongContext _db;

        public PhanCongController(HeThongChamCongContext context)
        {
            _db = context;
        }
        public IActionResult Index(string id, DateTime? date)
        {
            DateOnly ngayCanTim = DateOnly.FromDateTime(date ?? DateTime.Today);
            var phanCongs = _db.PhanCongs
                .Include(pc => pc.ManvNavigation)
                .Where(pc => pc.MaCa == id && pc.NgayLamViec == ngayCanTim)
                .ToList();

            ViewBag.soLuong = phanCongs.Count;
            ViewBag.maCa = id;
            ViewBag.NgayChon = ngayCanTim.ToString("yyyy-MM-dd");
            return View(phanCongs);
        }
        [HttpGet]
        public IActionResult FormThietLap(string? id, ThietLapCaLamViewModel model)
        {
            model.MaCa ??= id;
            model.NgayBatDau ??= DateTime.Today;
            model.NgayKetThuc ??= DateTime.Today;
            ModelState.Clear();
            NapDuLieuForm(model);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult LuuThietLap(ThietLapCaLamViewModel model)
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
                !_db.CaLamViecs.Any(ca => ca.MaCa == model.MaCa))
            {
                ModelState.AddModelError("MaCa", "Ca làm được chọn không tồn tại.");
            }
            

            var maNhanViens = (model.MaNhanViens ?? [])
                .Where(maNv => !string.IsNullOrWhiteSpace(maNv))
                .Distinct()
                .ToList();
            if (maNhanViens.Count == 0)
            {
                ModelState.AddModelError("MaNhanViens", "Vui lòng chọn ít nhất một nhân viên.");
            }

            if (!ModelState.IsValid)
            {
                NapDuLieuForm(model);
                return View("FormThietLap", model);
            }

            DateOnly ngayBatDau = DateOnly.FromDateTime(model.NgayBatDau!.Value.Date);
            DateOnly ngayKetThuc = DateOnly.FromDateTime(model.NgayKetThuc!.Value.Date);
            var nhanVienHopLe = _db.NhanViens
                .Where(nv => maNhanViens.Contains(nv.MaNv) &&
                    _db.TaiKhoans.Any(tk => tk.MaNv == nv.MaNv && tk.TrangThai == 1) &&
                    !_db.PhanCongs.Any(pc => pc.Manv == nv.MaNv &&
                        pc.NgayLamViec >= ngayBatDau && pc.NgayLamViec <= ngayKetThuc))
                .Select(nv => nv.MaNv)
                .ToList();

            if (nhanVienHopLe.Count != maNhanViens.Count)
            {
                ModelState.AddModelError(nameof(model.MaNhanViens),
                    "Một hoặc nhiều nhân viên đã có ca trong khoảng ngày này hoặc không tồn tại. Vui lòng tải lại danh sách.");
                NapDuLieuForm(model);
                return View("FormThietLap", model);
            }

            var phanCongsMoi = new List<PhanCong>();
            foreach (string maNv in nhanVienHopLe)
            {
                for (DateOnly ngay = ngayBatDau; ; ngay = ngay.AddDays(1))
                {
                    phanCongsMoi.Add(new PhanCong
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
                _db.PhanCongs.AddRange(phanCongsMoi);
                _db.SaveChanges();
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError(string.Empty, "Không thể lưu phân công; dữ liệu có thể vừa được cập nhật. Vui lòng tải lại danh sách và thử lại.");
                NapDuLieuForm(model);
                return View("FormThietLap", model);
            }

            TempData["ThongBao"] = "Đã thiết lập ca làm cho nhân viên được chọn.";
            return RedirectToAction(nameof(Index), new
            {
                id = model.MaCa,
                date = ngayBatDau.ToString("yyyy-MM-dd")
            });
        }

        private void NapDuLieuForm(ThietLapCaLamViewModel model)
        {
            var caLams = _db.CaLamViecs.AsNoTracking().OrderBy(ca => ca.MaCa).ToList();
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
            if (model.NgayBatDau.Value.Date < DateTime.Today)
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
            model.DanhSachNhanVien = _db.NhanViens
                .Where(nv => _db.TaiKhoans.Any(tk => tk.MaNv == nv.MaNv && tk.TrangThai == 1))
                .Where(nv => !_db.PhanCongs.Any(pc => pc.Manv == nv.MaNv &&
                    pc.NgayLamViec >= ngayBatDau && pc.NgayLamViec <= ngayKetThuc))
                .OrderBy(nv => nv.HoTen)
                .ToList();
        }

    }
}
