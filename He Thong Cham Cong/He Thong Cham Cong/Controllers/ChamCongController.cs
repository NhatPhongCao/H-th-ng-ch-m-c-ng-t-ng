using He_Thong_Cham_Cong.Models;
using He_Thong_Cham_Cong.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace He_Thong_Cham_Cong.Controllers;

[Authorize(Roles = "QL,TP")]
public class ChamCongController : Controller
{
    // Quy định dung sai: cho phép đi muộn tối đa 10 phút, về sớm tối đa 5 phút
    private const int SoPhutChoPhepDiMuon = 10;
    private const int SoPhutChoPhepVeSom = 5;

    private readonly HeThongChamCongContext _db;

    public ChamCongController(HeThongChamCongContext context)
    {
        _db = context;
    }

    // 1. Xem danh sách nhật ký chấm công (Quản lý xem tất cả, Trưởng phòng xem phòng ban mình)
    public IActionResult Index(DateOnly? ngayLamViec)
    {
        // Bước 1: Tạo truy vấn lấy lịch sử chấm công kèm thông tin phân công, ca làm và nhân viên
        IQueryable<LichSuChamCong> truyVan = _db.LichSuChamCongs
            .Include(ls => ls.PhanCong).ThenInclude(pc => pc.MaCaNavigation)
            .Include(ls => ls.PhanCong).ThenInclude(pc => pc.ManvNavigation);

        // Bước 2: Lọc theo ngày làm việc nếu người dùng có chọn ngày
        if (ngayLamViec.HasValue)
        {
            truyVan = truyVan.Where(ls => ls.NgayLamViec == ngayLamViec.Value);
        }

        // Bước 3: Nếu là Trưởng phòng thì chỉ lấy nhân viên thuộc cùng phòng ban
        if (User.IsInRole("TP"))
        {
            string? maTruongPhong = User.Identity?.Name;
            if (string.IsNullOrEmpty(maTruongPhong))
            {
                return Forbid();
            }

            NhanVien? truongPhong = _db.NhanViens.Find(maTruongPhong);
            if (truongPhong == null)
            {
                return Forbid();
            }

            truyVan = truyVan.Where(ls => ls.PhanCong.ManvNavigation.MaPb == truongPhong.MaPb);
        }

        // Bước 4: Sắp xếp mới nhất lên đầu và truyền dữ liệu sang View
        List<LichSuChamCong> danhSachChamCong = truyVan
            .OrderByDescending(ls => ls.NgayLamViec)
            .ThenBy(ls => ls.ThoiGianVaoThucTe)
            .ToList();

        if (ngayLamViec.HasValue)
        {
            ViewBag.NgayLamViec = ngayLamViec.Value.ToString("yyyy-MM-dd");
        }
        else
        {
            ViewBag.NgayLamViec = null;
        }
        ViewBag.TrangThais = TaoDanhSachTrangThai();

        return View(danhSachChamCong);
    }

    // 2. Hiển thị trang chấm công thủ công theo ca (chỉ dành cho Quản lý)
    [HttpGet]
    [Authorize(Roles = "QL")]
    public IActionResult Them(ChamCongThuCongTheoCaViewModel model)
    {
        // Bước 1: Mặc định chọn ngày hôm nay nếu người dùng chưa chọn ngày
        if (model.NgayLamViec == null)
        {
            model.NgayLamViec = DateTime.Today;
        }

        // Bước 2: Xóa thông báo lỗi mặc định khi mới mở trang và nạp danh sách ca / nhân viên
        ModelState.Clear();
        NapDanhSachThuCongTheoCa(model);

        return View(model);
    }

    // 5. Xử lý chấm công VÀO thủ công cho các nhân viên được chọn (chỉ dành cho Quản lý)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "QL")]
    public IActionResult ChamCongVaoThuCong(ChamCongThuCongTheoCaViewModel model)
    {
        // Bước 1: Lọc danh sách mã nhân viên được tích chọn (bỏ rỗng và bỏ trùng)
        List<string> danhSachMaNvChon = new List<string>();
        if (model.MaNhanViens != null)
        {
            foreach (string maNv in model.MaNhanViens)
            {
                if (!string.IsNullOrWhiteSpace(maNv) && !danhSachMaNvChon.Contains(maNv))
                {
                    danhSachMaNvChon.Add(maNv);
                }
            }
        }

        // Bước 2: Kiểm tra điều kiện đầu vào (nhân viên, ca làm, quyền truy cập)
        if (danhSachMaNvChon.Count == 0)
        {
            ModelState.AddModelError(nameof(model.MaNhanViens), "Vui lòng chọn ít nhất một nhân viên cần chấm công.");
        }

        if (!string.IsNullOrWhiteSpace(model.MaCa))
        {
            CaLamViec? caLam = _db.CaLamViecs.FirstOrDefault(ca => ca.MaCa == model.MaCa);
            if (caLam == null)
            {
                ModelState.AddModelError(nameof(model.MaCa), "Ca làm được chọn không tồn tại.");
            }
        }

        if (ModelState.IsValid)
        {
            foreach (string maNv in danhSachMaNvChon)
            {
                if (!CoQuyenTruyCapNhanVien(maNv))
                {
                    ModelState.AddModelError(
                        nameof(model.MaNhanViens),
                        "Bạn không có quyền chấm công cho một hoặc nhiều nhân viên đã chọn.");
                    break;
                }
            }
        }

        if (!ModelState.IsValid)
        {
            NapDanhSachThuCongTheoCa(model);
            return View("Them", model);
        }

        // Bước 3: Kiểm tra từng nhân viên đã được phân công ca và chưa chấm công trong ngày
        DateOnly ngayLam = DateOnly.FromDateTime(model.NgayLamViec!.Value.Date);

        List<PhanCong> danhSachPhanCong = _db.PhanCongs
            .Include(pc => pc.MaCaNavigation)
            .Where(pc => pc.NgayLamViec == ngayLam
                      && pc.MaCa == model.MaCa
                      && danhSachMaNvChon.Contains(pc.Manv))
            .ToList();

        List<string> danhSachMaNvDaCoNhatKy = _db.LichSuChamCongs
            .Where(ls => ls.NgayLamViec == ngayLam && danhSachMaNvChon.Contains(ls.MaNv))
            .Select(ls => ls.MaNv)
            .ToList();

        List<PhanCong> danhSachPhanCongHopLe = new List<PhanCong>();
        foreach (PhanCong pc in danhSachPhanCong)
        {
            if (!danhSachMaNvDaCoNhatKy.Contains(pc.Manv))
            {
                danhSachPhanCongHopLe.Add(pc);
            }
        }

        if (danhSachPhanCongHopLe.Count != danhSachMaNvChon.Count)
        {
            ModelState.AddModelError(
                nameof(model.MaNhanViens),
                "Một hoặc nhiều nhân viên không còn đủ điều kiện (chưa được phân công hoặc đã có nhật ký). Hãy tải lại danh sách.");
            NapDanhSachThuCongTheoCa(model);
            return View("Them", model);
        }

        // Bước 4: Tạo bản ghi chấm công vào cho từng nhân viên và lưu xuống CSDL
        DateTime thoiGianVao = DateTime.Now;
        foreach (PhanCong pc in danhSachPhanCongHopLe)
        {
            LichSuChamCong nhatKyMoi = new LichSuChamCong
            {
                MaNv = pc.Manv,
                MaCa = pc.MaCa,
                NgayLamViec = pc.NgayLamViec,
                ThoiGianVaoThucTe = thoiGianVao,
                TrangThai = TinhTrangThaiChamCong(pc, thoiGianVao, null),
                GhiChu = "chấm công thủ công"
            };
            _db.LichSuChamCongs.Add(nhatKyMoi);
        }

        try
        {
            _db.SaveChanges();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                string.Empty,
                "Không thể lưu nhật ký; có thể một nhân viên vừa được chấm công. Hãy tải lại danh sách.");
            NapDanhSachThuCongTheoCa(model);
            return View("Them", model);
        }

        TempData["ThongBao"] = $"Đã chấm công thủ công cho {danhSachPhanCongHopLe.Count} nhân viên.";
        return RedirectToAction(nameof(Index), new { ngayLamViec = ngayLam });
    }

    // 6. Xử lý chấm công RA thủ công cho các nhân viên được chọn (chỉ dành cho Quản lý)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "QL")]
    public IActionResult ChamCongRaThuCong(ChamCongThuCongTheoCaViewModel model)
    {
        // Bước 1: Lọc danh sách mã nhân viên được tích chọn (bỏ rỗng và bỏ trùng)
        List<string> danhSachMaNvChon = new List<string>();
        if (model.MaNhanViens != null)
        {
            foreach (string maNv in model.MaNhanViens)
            {
                if (!string.IsNullOrWhiteSpace(maNv) && !danhSachMaNvChon.Contains(maNv))
                {
                    danhSachMaNvChon.Add(maNv);
                }
            }
        }

        // Bước 2: Kiểm tra điều kiện đầu vào (nhân viên, quyền truy cập, ca làm)
        if (danhSachMaNvChon.Count == 0)
        {
            ModelState.AddModelError(nameof(model.MaNhanViens), "Vui lòng chọn ít nhất một nhân viên cần chấm ra.");
        }

        if (ModelState.IsValid)
        {
            foreach (string maNv in danhSachMaNvChon)
            {
                if (!CoQuyenTruyCapNhanVien(maNv))
                {
                    ModelState.AddModelError(
                        nameof(model.MaNhanViens),
                        "Bạn không có quyền chấm công cho một hoặc nhiều nhân viên đã chọn.");
                    break;
                }
            }
        }

        if (!string.IsNullOrWhiteSpace(model.MaCa))
        {
            CaLamViec? caLam = _db.CaLamViecs.FirstOrDefault(ca => ca.MaCa == model.MaCa);
            if (caLam == null)
            {
                ModelState.AddModelError(nameof(model.MaCa), "Ca làm được chọn không tồn tại.");
            }
        }

        if (!ModelState.IsValid)
        {
            NapDanhSachThuCongTheoCa(model);
            return View("Them", model);
        }

        // Bước 3: Tìm các bản ghi đã chấm vào, chưa chấm ra và không phải Nghỉ phép
        DateOnly ngayLam = DateOnly.FromDateTime(model.NgayLamViec!.Value.Date);
        int trangThaiNghiPhep = (int)AttendanceStatus.Leave;

        List<LichSuChamCong> danhSachNhatKy = _db.LichSuChamCongs
            .Include(ls => ls.PhanCong).ThenInclude(pc => pc.MaCaNavigation)
            .Where(ls => ls.NgayLamViec == ngayLam
                      && ls.MaCa == model.MaCa
                      && danhSachMaNvChon.Contains(ls.MaNv)
                      && ls.ThoiGianVaoThucTe != null
                      && ls.ThoiGianRaThucTe == null
                      && ls.TrangThai != trangThaiNghiPhep)
            .ToList();

        if (danhSachNhatKy.Count != danhSachMaNvChon.Count)
        {
            ModelState.AddModelError(
                nameof(model.MaNhanViens),
                "Một hoặc nhiều nhân viên chưa chấm vào, đã chấm ra hoặc không thuộc ca đã chọn.");
            NapDanhSachThuCongTheoCa(model);
            return View("Them", model);
        }

        // Bước 4: Cập nhật giờ ra, tính số giờ làm (làm tròn lên theo nấc 0.5 giờ) và tính lại trạng thái
        DateTime thoiGianRa = DateTime.Now;
        foreach (LichSuChamCong nhatKy in danhSachNhatKy)
        {
            DateTime thoiGianVao = nhatKy.ThoiGianVaoThucTe!.Value;
            double tongSoPhut = (thoiGianRa - thoiGianVao).TotalMinutes;
            double soGioLamTron = Math.Ceiling(tongSoPhut / 30.0) * 0.5;
            if (soGioLamTron < 0)
            {
                soGioLamTron = 0;
            }

            nhatKy.ThoiGianRaThucTe = thoiGianRa;
            nhatKy.SoGioLam = (decimal)soGioLamTron;
            nhatKy.TrangThai = TinhTrangThaiChamCong(nhatKy.PhanCong, thoiGianVao, thoiGianRa);
        }

        _db.SaveChanges();
        TempData["ThongBao"] = $"Đã chấm ra thủ công cho {danhSachNhatKy.Count} nhân viên.";
        return RedirectToAction(nameof(Index), new { ngayLamViec = ngayLam });
    }

    // ==================== CÁC HÀM PHỤ HỖ TRỢ ====================

    // Hàm phụ 1: Kiểm tra quyền thao tác trên nhân viên (QL xem tất cả, TP chỉ xem cùng phòng ban)
    private bool CoQuyenTruyCapNhanVien(string maNv)
    {
        if (!User.IsInRole("TP"))
        {
            return User.IsInRole("QL");
        }

        string? maTruongPhong = User.Identity?.Name;
        if (string.IsNullOrEmpty(maTruongPhong))
        {
            return false;
        }

        NhanVien? truongPhong = _db.NhanViens.FirstOrDefault(nv => nv.MaNv == maTruongPhong);
        if (truongPhong == null || string.IsNullOrEmpty(truongPhong.MaPb))
        {
            return false;
        }

        NhanVien? nhanVien = _db.NhanViens.FirstOrDefault(nv => nv.MaNv == maNv);
        if (nhanVien == null)
        {
            return false;
        }

        return nhanVien.MaPb == truongPhong.MaPb;
    }

    // Hàm phụ 2: Tính trạng thái chấm công dựa trên giờ ca làm và thời gian vào/ra thực tế
    private int TinhTrangThaiChamCong(PhanCong phanCong, DateTime thoiGianVao, DateTime? thoiGianRa)
    {
        // Ghép ngày làm việc với giờ bắt đầu và giờ kết thúc của ca
        DateTime gioBatDauCa = phanCong.NgayLamViec.ToDateTime(phanCong.MaCaNavigation.GioBatDau);
        DateTime gioKetThucCa = phanCong.NgayLamViec.ToDateTime(phanCong.MaCaNavigation.GioKetThuc);

        // Nếu giờ kết thúc nhỏ hơn hoặc bằng giờ bắt đầu (ca đêm qua ngày hôm sau) thì cộng thêm 1 ngày
        if (gioKetThucCa <= gioBatDauCa)
        {
            gioKetThucCa = gioKetThucCa.AddDays(1);
        }

        // Kiểm tra đi muộn (quá 10 phút) và về sớm (trước 5 phút)
        DateTime mocGioiHanDiMuon = gioBatDauCa.AddMinutes(SoPhutChoPhepDiMuon);
        DateTime mocGioiHanVeSom = gioKetThucCa.AddMinutes(-SoPhutChoPhepVeSom);

        bool biDiMuon = thoiGianVao > mocGioiHanDiMuon;
        bool biVeSom = false;
        if (thoiGianRa.HasValue && thoiGianRa.Value < mocGioiHanVeSom)
        {
            biVeSom = true;
        }

        if (biDiMuon && biVeSom)
        {
            return (int)AttendanceStatus.LateAndEarly;
        }
        if (biDiMuon)
        {
            return (int)AttendanceStatus.Late;
        }
        if (biVeSom)
        {
            return (int)AttendanceStatus.EarlyLeave;
        }

        return (int)AttendanceStatus.OnTime;
    }

    // Hàm phụ 3: Nạp danh sách ca làm và danh sách nhân viên phân công theo ca cho trang Chấm công thủ công
    private void NapDanhSachThuCongTheoCa(ChamCongThuCongTheoCaViewModel model)
    {
        // Tạo danh sách lựa chọn ca làm việc
        List<CaLamViec> danhSachCa = _db.CaLamViecs.OrderBy(ca => ca.MaCa).ToList();
        List<SelectListItem> danhSachChonCa = new List<SelectListItem>();

        foreach (CaLamViec ca in danhSachCa)
        {
            danhSachChonCa.Add(new SelectListItem
            {
                Value = ca.MaCa,
                Text = $"{ca.MaCa} ({ca.GioBatDau:HH:mm} - {ca.GioKetThuc:HH:mm})",
                Selected = ca.MaCa == model.MaCa
            });
        }
        model.DanhSachCa = danhSachChonCa;

        // Nếu chưa chọn đủ ngày làm việc và ca làm thì dừng tại đây
        if (!model.NgayLamViec.HasValue || string.IsNullOrWhiteSpace(model.MaCa))
        {
            return;
        }

        // Lấy danh sách phân công theo ngày và ca đã chọn
        DateOnly ngayLam = DateOnly.FromDateTime(model.NgayLamViec.Value.Date);
        List<PhanCong> danhSachPhanCong = _db.PhanCongs
            .Include(pc => pc.ManvNavigation)
            .Include(pc => pc.LichSuChamCongs)
            .Where(pc => pc.NgayLamViec == ngayLam && pc.MaCa == model.MaCa)
            .OrderBy(pc => pc.ManvNavigation.HoTen)
            .ToList();

        // Nếu là Trưởng phòng thì chỉ giữ lại nhân viên cùng phòng ban
        if (User.IsInRole("TP"))
        {
            string? maTruongPhong = User.Identity?.Name;
            if (string.IsNullOrEmpty(maTruongPhong))
            {
                return;
            }

            NhanVien? truongPhong = _db.NhanViens.Find(maTruongPhong);
            if (truongPhong == null)
            {
                return;
            }

            List<PhanCong> phanCongCungPhong = new List<PhanCong>();
            foreach (PhanCong pc in danhSachPhanCong)
            {
                if (pc.ManvNavigation.MaPb == truongPhong.MaPb)
                {
                    phanCongCungPhong.Add(pc);
                }
            }
            danhSachPhanCong = phanCongCungPhong;
        }

        // Chuyển sang danh sách hiển thị trạng thái chấm vào / chấm ra của từng nhân viên
        List<NhanVienChamCongThuCongItemViewModel> danhSachHienThi = new List<NhanVienChamCongThuCongItemViewModel>();
        foreach (PhanCong pc in danhSachPhanCong)
        {
            bool daChamCong = pc.LichSuChamCongs.Count > 0;
            bool daChamCongRa = false;

            foreach (LichSuChamCong ls in pc.LichSuChamCongs)
            {
                if (ls.ThoiGianRaThucTe.HasValue)
                {
                    daChamCongRa = true;
                    break;
                }
            }

            bool duocChon = false;
            if (!daChamCong && model.MaNhanViens != null && model.MaNhanViens.Contains(pc.Manv))
            {
                duocChon = true;
            }

            danhSachHienThi.Add(new NhanVienChamCongThuCongItemViewModel
            {
                MaNv = pc.Manv,
                HoTen = pc.ManvNavigation.HoTen,
                DaChamCong = daChamCong,
                DaChamCongRa = daChamCongRa,
                DuocChon = duocChon
            });
        }

        model.DaTaiDanhSachNhanVien = true;
        model.DanhSachNhanVien = danhSachHienThi;
    }

    // Hàm phụ 4: Tạo danh sách trạng thái chấm công cho ô chọn (ẩn Nghỉ phép nếu bản ghi không phải Nghỉ phép)
    private List<SelectListItem> TaoDanhSachTrangThai(int? trangThaiChon = null)
    {
        List<SelectListItem> danhSach = new List<SelectListItem>();

        danhSach.Add(new SelectListItem
        {
            Value = ((int)AttendanceStatus.OnTime).ToString(),
            Text = "Đúng giờ",
            Selected = trangThaiChon == (int)AttendanceStatus.OnTime
        });
        danhSach.Add(new SelectListItem
        {
            Value = ((int)AttendanceStatus.Late).ToString(),
            Text = "Đi muộn",
            Selected = trangThaiChon == (int)AttendanceStatus.Late
        });
        danhSach.Add(new SelectListItem
        {
            Value = ((int)AttendanceStatus.EarlyLeave).ToString(),
            Text = "Về sớm",
            Selected = trangThaiChon == (int)AttendanceStatus.EarlyLeave
        });

        if (trangThaiChon == (int)AttendanceStatus.Leave)
        {
            danhSach.Add(new SelectListItem
            {
                Value = ((int)AttendanceStatus.Leave).ToString(),
                Text = "Nghỉ phép",
                Selected = true
            });
        }

        danhSach.Add(new SelectListItem
        {
            Value = ((int)AttendanceStatus.LateAndEarly).ToString(),
            Text = "Đi muộn và về sớm",
            Selected = trangThaiChon == (int)AttendanceStatus.LateAndEarly
        });

        return danhSach;
    }
}
