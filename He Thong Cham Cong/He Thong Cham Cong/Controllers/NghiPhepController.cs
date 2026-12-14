using He_Thong_Cham_Cong.Models;
using He_Thong_Cham_Cong.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace He_Thong_Cham_Cong.Controllers
{
    public class NghiPhepController : Controller
    {
        private const long ChoDuyet = 0;
        private const long DaDuyet = 1;
        private const long TuChoi = 2;

        private readonly HeThongChamCongContext _db;

        public NghiPhepController(HeThongChamCongContext db)
        {
            _db = db;
        }

        // Nhân viên xem các đơn mình đã gửi.
        [Authorize(Roles = "NV,TP")]
        public IActionResult Index()
        {
            string? maNv = User.Identity?.Name;
            if (string.IsNullOrWhiteSpace(maNv)) return Challenge();

            List<DonNghiPhep> donNghis = _db.DonNghiPheps
                .Include(d => d.NguoiDuyetNavigation)
                .Where(d => d.MaNv == maNv)
                .OrderByDescending(d => d.NgayGui)
                .ToList();

            return View(donNghis);
        }

        // Mở biểu mẫu gửi đơn.
        [HttpGet]
        [Authorize(Roles = "NV,TP")]
        public IActionResult TaoDon()
        {
            return View(new TaoDonNghiPhepViewModel());
        }

        // Kiểm tra thông tin rồi lưu đơn ở trạng thái chờ duyệt.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "NV,TP")]
        public IActionResult TaoDon(TaoDonNghiPhepViewModel model)
        {
            string? maNv = User.Identity?.Name;
            if (string.IsNullOrWhiteSpace(maNv)) return Challenge();

            if (model.NgayBatDau.HasValue && model.NgayKetThuc.HasValue &&
                model.NgayBatDau.Value > model.NgayKetThuc.Value)
            {
                ModelState.AddModelError(nameof(model.NgayKetThuc),
                    "Ngày kết thúc phải bằng hoặc sau ngày bắt đầu.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            DateOnly ngayBatDau = model.NgayBatDau.GetValueOrDefault();
            DateOnly ngayKetThuc = model.NgayKetThuc.GetValueOrDefault();

            bool donBiTrung = _db.DonNghiPheps.Any(d =>
                d.MaNv == maNv &&
                (d.TrangThai == null || d.TrangThai == ChoDuyet || d.TrangThai == DaDuyet) &&
                d.NgayBatDau <= ngayKetThuc && d.NgayKetThuc >= ngayBatDau);

            if (donBiTrung)
            {
                ModelState.AddModelError(string.Empty,
                    "Khoảng ngày này đã có đơn đang chờ hoặc đã được duyệt.");
                return View(model);
            }

            DonNghiPhep donNghi = new DonNghiPhep
            {
                MaDonNghi = TaoMaDonNghi(),
                MaNv = maNv,
                NgayBatDau = ngayBatDau,
                NgayKetThuc = ngayKetThuc,
                LyDo = model.LyDo.Trim(),
                TrangThai = ChoDuyet,
                NguoiDuyet = null,
                NgayGui = DateOnly.FromDateTime(DateTime.Today)
            };

            _db.DonNghiPheps.Add(donNghi);
            try
            {
                _db.SaveChanges();
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError(string.Empty,
                    "Không thể lưu đơn nghỉ phép. Vui lòng tải lại trang và thử lại.");
                return View(model);
            }

            TempData["ThongBao"] = "Đã gửi đơn nghỉ phép, vui lòng chờ trưởng phòng xử lý.";
            return RedirectToAction("Index");
        }

        // QL xem tất cả đơn; TP chỉ xem đơn của nhân viên cùng phòng ban.
        [Authorize(Roles = "QL,TP")]
        public IActionResult DanhSachCanDuyet()
        {
            List<DonNghiPhep> ds = _db.DonNghiPheps.Include(d => d.MaNvNavigation).ToList();

            if (User.IsInRole("TP"))
            {
                string? maNvDangNhap = User.Identity?.Name;
                var truongPhong = _db.NhanViens.Find(maNvDangNhap);
                if (truongPhong == null || string.IsNullOrWhiteSpace(truongPhong.MaPb))
                    return Forbid();

                //truyVan = truyVan.Where(d =>
                //    d.MaNvNavigation.MaPb == truongPhong.MaPb &&
                //    d.MaNv != maNvDangNhap);
                ds = ds.Where(d =>
                    d.MaNvNavigation.MaPb == truongPhong.MaPb &&
                    d.MaNv != maNvDangNhap).ToList();
            }

            List<DonNghiPhep> donNghis = ds
                .OrderByDescending(d => d.NgayGui)
                .ToList();

            return View(donNghis);
        }

        // TP duyệt trong phòng ban; QL có thể duyệt trên toàn hệ thống.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "QL,TP")]
        public IActionResult XuLy(string id, bool dongY)
        {
            string? maNguoiDuyet = User.Identity?.Name;
            
            DonNghiPhep? donNghi = _db.DonNghiPheps
                .Include(d => d.MaNvNavigation)
                .FirstOrDefault(d => d.MaDonNghi == id);

            if (donNghi == null) return NotFound();

            if (donNghi.TrangThai != null && donNghi.TrangThai != ChoDuyet)
            {
                TempData["Loi"] = "Đơn nghỉ phép này đã được xử lý.";
                return RedirectToAction("DanhSachCanDuyet");
            }

            if (User.IsInRole("TP"))
            {
                NhanVien? truongPhong = _db.NhanViens.Find(maNguoiDuyet);
                if (truongPhong == null ||
                    string.IsNullOrWhiteSpace(truongPhong.MaPb) ||
                    donNghi.MaNvNavigation.MaPb != truongPhong.MaPb ||
                    donNghi.MaNv == maNguoiDuyet)
                {
                    return Forbid();
                }
            }

            if (dongY)
            {
                List<PhanCong> phanCongs = _db.PhanCongs
                    .Where(pc => pc.Manv == donNghi.MaNv &&
                        pc.NgayLamViec >= donNghi.NgayBatDau &&
                        pc.NgayLamViec <= donNghi.NgayKetThuc)
                    .OrderBy(pc => pc.NgayLamViec)
                    .ToList();

                if (phanCongs.Count == 0)
                {
                    TempData["Loi"] = "Không có ngày được phân công trong khoảng nghỉ này.";
                    return RedirectToAction("DanhSachCanDuyet");
                }

                // Một nhân viên chỉ được có một ca trong mỗi ngày.
                for (int i = 0; i < phanCongs.Count; i++)
                {
                    for (int j = i + 1; j < phanCongs.Count; j++)
                    {
                        if (phanCongs[i].NgayLamViec == phanCongs[j].NgayLamViec)
                        {
                            TempData["Loi"] = "Nhân viên có nhiều ca trong cùng ngày. Hãy kiểm tra phân công trước.";
                            return RedirectToAction("DanhSachCanDuyet");
                        }
                    }
                }

                bool daCoChamCong = _db.LichSuChamCongs.Any(ls =>
                    ls.MaNv == donNghi.MaNv &&
                    ls.NgayLamViec >= donNghi.NgayBatDau &&
                    ls.NgayLamViec <= donNghi.NgayKetThuc);

                if (daCoChamCong)
                {
                    TempData["Loi"] = "Khoảng nghỉ đã có bản ghi chấm công nên không thể duyệt.";
                    return RedirectToAction("DanhSachCanDuyet");
                }

                // Tạo một bản ghi Nghỉ phép cho từng ngày đã được phân công.
                foreach (PhanCong phanCong in phanCongs)
                {
                    LichSuChamCong lichSu = new LichSuChamCong
                    {
                        MaNv = phanCong.Manv,
                        MaCa = phanCong.MaCa,
                        NgayLamViec = phanCong.NgayLamViec,
                        ThoiGianVaoThucTe = null,
                        ThoiGianRaThucTe = null,
                        SoGioLam = null,
                        TrangThai = (int)AttendanceStatus.Leave,
                        GhiChu = "Nghỉ phép theo đơn " + donNghi.MaDonNghi
                    };

                    _db.LichSuChamCongs.Add(lichSu);
                }

                donNghi.TrangThai = DaDuyet;
            }
            else
            {
                donNghi.TrangThai = TuChoi;
            }

            donNghi.NguoiDuyet = maNguoiDuyet;
            try
            {
                _db.SaveChanges();
            }
            catch (DbUpdateException)
            {
                TempData["Loi"] = "Không thể lưu quyết định. Vui lòng tải lại danh sách và thử lại.";
                return RedirectToAction("DanhSachCanDuyet");
            }

            TempData["ThongBao"] = dongY
                ? "Đã duyệt đơn và tạo bản ghi nghỉ phép."
                : "Đã từ chối đơn nghỉ phép.";

            return RedirectToAction("DanhSachCanDuyet");
        }

        // Mã đơn có dạng số gồm 5 chữ số, ví dụ 00001.
        private string TaoMaDonNghi()
        {
            int so = 1;

            while (so <= 99999)
            {
                string maDon = so.ToString("D5");
                bool maDaDung = _db.DonNghiPheps.Any(d => d.MaDonNghi == maDon);

                if (!maDaDung)
                {
                    return maDon;
                }

                so++;
            }

            throw new InvalidOperationException("Không còn mã đơn nghỉ phép để sử dụng.");
        }
    }
}
