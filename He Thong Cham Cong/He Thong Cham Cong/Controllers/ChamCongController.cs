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

    private static readonly TimeSpan ThoiGianChoPhepDiMuon = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan ThoiGianChoPhepVeSom = TimeSpan.FromMinutes(5);
    private readonly HeThongChamCongContext _db;

    public ChamCongController(HeThongChamCongContext context)
    {
        _db = context;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "QL")]
    public IActionResult ChamCongRaThuCong(ChamCongThuCongTheoCaViewModel model)
    {
        List<string> maNhanViens = (model.MaNhanViens ?? [])
            .Where(maNv => !string.IsNullOrWhiteSpace(maNv))
            .Distinct()
            .ToList();

        if (maNhanViens.Count == 0)
        {
            ModelState.AddModelError(nameof(model.MaNhanViens), "Vui lòng chọn ít nhất một nhân viên cần chấm ra.");
        }

        if (ModelState.IsValid && !CoQuyenTruyCapNhanVien(maNhanViens))
        {
            ModelState.AddModelError(nameof(model.MaNhanViens), "Bạn không có quyền chấm công cho một hoặc nhiều nhân viên đã chọn.");
        }

        if (!string.IsNullOrWhiteSpace(model.MaCa) &&
            !_db.CaLamViecs.Any(ca => ca.MaCa == model.MaCa))
        {
            ModelState.AddModelError(nameof(model.MaCa), "Ca làm được chọn không tồn tại.");
        }

        if (!ModelState.IsValid)
        {
            NapDanhSachThuCongTheoCa(model);
            return View("Them", model);
        }

        DateOnly ngay = DateOnly.FromDateTime(model.NgayLamViec!.Value.Date);
        var nhatKys = _db.LichSuChamCongs
            .Include(ls => ls.PhanCong).ThenInclude(pc => pc.MaCaNavigation)
            .Where(ls => ls.NgayLamViec == ngay && ls.MaCa == model.MaCa &&
                maNhanViens.Contains(ls.MaNv) && ls.ThoiGianVaoThucTe.HasValue &&
                ls.ThoiGianRaThucTe == null && ls.TrangThai != (int)AttendanceStatus.Leave)
            .ToList();

        if (nhatKys.Count != maNhanViens.Count)
        {
            ModelState.AddModelError(nameof(model.MaNhanViens),
                "Một hoặc nhiều nhân viên chưa chấm vào, đã chấm ra hoặc không thuộc ca đã chọn.");
            NapDanhSachThuCongTheoCa(model);
            return View("Them", model);
        }

        DateTime thoiGianRa = DateTime.Now;
        foreach (var nhatKy in nhatKys)
        {
            nhatKy.ThoiGianRaThucTe = thoiGianRa;
            DateTime thoiGianVao = nhatKy.ThoiGianVaoThucTe!.Value;
            double soGioLamTron = Math.Ceiling((thoiGianRa - thoiGianVao).TotalMinutes / 30) * 0.5;
            nhatKy.SoGioLam = (decimal)Math.Max(0, soGioLamTron);
            nhatKy.TrangThai = (int)TinhTrangThai(
                nhatKy.PhanCong, thoiGianVao, thoiGianRa);
        }

        _db.SaveChanges();
        TempData["ThongBao"] = $"Đã chấm ra thủ công cho {nhatKys.Count} nhân viên.";
        return RedirectToAction(nameof(Index), new { ngayLamViec = ngay });
    }

    public IActionResult Index(DateOnly? ngayLamViec)
    {
        var ds = _db.LichSuChamCongs
           .Include(ls => ls.PhanCong).ThenInclude(pc => pc.MaCaNavigation)
           .Include(ls => ls.PhanCong).ThenInclude(pc => pc.ManvNavigation)
           .OrderByDescending(ls => ls.NgayLamViec)
           .ThenBy(ls => ls.ThoiGianVaoThucTe)
           .ToList();

        if (ngayLamViec.HasValue)
        {
            ds = ds.Where(ls => ls.NgayLamViec == ngayLamViec.Value).ToList();
        }

        // Trưởng phòng chỉ xem nhân viên thuộc phòng ban của mình
        if (User.IsInRole("TP"))
        {
            var truongPhong = _db.NhanViens.Find(User.Identity?.Name);
            if (truongPhong == null) return Forbid();
            ds = ds.Where(ls => ls.PhanCong.ManvNavigation.MaPb == truongPhong.MaPb).ToList();
        }

        ViewBag.NgayLamViec = ngayLamViec?.ToString("yyyy-MM-dd");
        ViewBag.TrangThais = TaoDanhSachTrangThai();
        return View(ds);
    }

    [HttpGet]
    [Authorize(Roles = "QL")]
    public IActionResult Them(ChamCongThuCongTheoCaViewModel model)
    {
        model.NgayLamViec ??= DateTime.Today;
        ModelState.Clear();
        NapDanhSachThuCongTheoCa(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "QL")]
    public IActionResult ChamCongVaoThuCong(ChamCongThuCongTheoCaViewModel model)
    {
        List<string> maNhanViens = (model.MaNhanViens ?? [])
            .Where(maNv => !string.IsNullOrWhiteSpace(maNv))
            .Distinct()
            .ToList();
        if (maNhanViens.Count == 0)
        {
            ModelState.AddModelError(nameof(model.MaNhanViens), "Vui lòng chọn ít nhất một nhân viên cần chấm công.");
        }

        if (!string.IsNullOrWhiteSpace(model.MaCa) &&
            !_db.CaLamViecs.Any(ca => ca.MaCa == model.MaCa))
        {
            ModelState.AddModelError(nameof(model.MaCa), "Ca làm được chọn không tồn tại.");
        }

        if (ModelState.IsValid)
        {
            if (!CoQuyenTruyCapNhanVien(maNhanViens))
            {
                ModelState.AddModelError(nameof(model.MaNhanViens), "Bạn không có quyền chấm công cho một hoặc nhiều nhân viên đã chọn.");
            }
        }

        if (ModelState.IsValid)
        {
            DateOnly ngay = DateOnly.FromDateTime(model.NgayLamViec!.Value.Date);
            List<PhanCong> phanCongsHopLe = _db.PhanCongs
                .AsNoTracking()
                .Include(pc => pc.MaCaNavigation)
                .Where(pc => pc.NgayLamViec == ngay && pc.MaCa == model.MaCa &&
                    !_db.LichSuChamCongs.Any(ls => ls.MaNv == pc.Manv && ls.NgayLamViec == ngay))
                .ToList();
            var maNhanViensHopLe = phanCongsHopLe.Select(pc => pc.Manv).ToHashSet();
            if (maNhanViens.Any(maNv => !maNhanViensHopLe.Contains(maNv)))
            {
                ModelState.AddModelError(nameof(model.MaNhanViens),
                    "Một hoặc nhiều nhân viên không còn đủ điều kiện (chưa được phân công hoặc đã có nhật ký). Hãy tải lại danh sách.");
            }
        }

        if (!ModelState.IsValid)
        {
            NapDanhSachThuCongTheoCa(model);
            return View("Them", model);
        }

        DateOnly ngayLam = DateOnly.FromDateTime(model.NgayLamViec!.Value.Date);
        var phanCongsDaChon = _db.PhanCongs
            .AsNoTracking()
            .Include(pc => pc.MaCaNavigation)
            .Where(pc => pc.NgayLamViec == ngayLam && pc.MaCa == model.MaCa && maNhanViens.Contains(pc.Manv) &&
                !_db.LichSuChamCongs.Any(ls => ls.MaNv == pc.Manv && ls.NgayLamViec == ngayLam))
            .ToList();

        if (phanCongsDaChon.Count != maNhanViens.Count)
        {
            ModelState.AddModelError(nameof(model.MaNhanViens), "Danh sách nhân viên vừa thay đổi. Hãy tải lại và thử lại.");
            NapDanhSachThuCongTheoCa(model);
            return View("Them", model);
        }

        DateTime thoiGianVao = DateTime.Now;
        _db.LichSuChamCongs.AddRange(phanCongsDaChon.Select(pc => new LichSuChamCong
        {
            MaNv = pc.Manv,
            MaCa = pc.MaCa,
            NgayLamViec = pc.NgayLamViec,
            ThoiGianVaoThucTe = thoiGianVao,
            TrangThai = (int)TinhTrangThai(pc, thoiGianVao, null),
            GhiChu = "chấm công thủ công"
        }));

        try
        {
            _db.SaveChanges();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(string.Empty, "Không thể lưu nhật ký; có thể một nhân viên vừa được chấm công. Hãy tải lại danh sách.");
            NapDanhSachThuCongTheoCa(model);
            return View("Them", model);
        }

        TempData["ThongBao"] = $"Đã chấm công thủ công cho {phanCongsDaChon.Count} nhân viên.";
        return RedirectToAction(nameof(Index), new { ngayLamViec = ngayLam });

    }


    [HttpGet]
    public IActionResult Sua(string maNv, DateOnly ngayLamViec)
    {
        var nhatKy = _db.LichSuChamCongs
            .AsNoTracking()
            .Include(ls => ls.PhanCong).ThenInclude(pc => pc.ManvNavigation)
            .FirstOrDefault(ls => ls.MaNv == maNv && ls.NgayLamViec == ngayLamViec);
        if (nhatKy is null)
        {
            return NotFound();
        }
        if (!CoQuyenTruyCapNhanVien(nhatKy.MaNv)) return Forbid();

        return View(new SuaNhatKyChamCongViewModel
        {
            MaNv = nhatKy.MaNv,
            NgayLamViec = nhatKy.NgayLamViec,
            HoTen = nhatKy.PhanCong.ManvNavigation.HoTen,
            MaCa = nhatKy.MaCa,
            ThoiGianVaoThucTe = nhatKy.ThoiGianVaoThucTe,
            ThoiGianRaThucTe = nhatKy.ThoiGianRaThucTe,
            
            GhiChu = nhatKy.GhiChu,
            DanhSachTrangThai = TaoDanhSachTrangThai(nhatKy.TrangThai)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Sua(
        string maNv,
        DateOnly ngayLamViec,
        SuaNhatKyChamCongViewModel model)
    {
        if (!Enum.IsDefined((AttendanceStatus)model.TrangThai))
        {
            ModelState.AddModelError(nameof(model.TrangThai), "Trạng thái không hợp lệ.");
        }

        var nhatKy = _db.LichSuChamCongs
            .FirstOrDefault(ls => ls.MaNv == maNv && ls.NgayLamViec == ngayLamViec);
        if (nhatKy is null)
        {
            return NotFound();
        }
        if (!CoQuyenTruyCapNhanVien(nhatKy.MaNv)) return Forbid();

        if (model.TrangThai == (int)AttendanceStatus.Leave &&
            nhatKy.TrangThai != (int)AttendanceStatus.Leave)
        {
            ModelState.AddModelError(nameof(model.TrangThai),
                "Trạng thái nghỉ phép chỉ được tạo khi đơn nghỉ phép được duyệt.");
        }

        if (nhatKy.TrangThai == (int)AttendanceStatus.Leave &&
            model.TrangThai != (int)AttendanceStatus.Leave)
        {
            ModelState.AddModelError(nameof(model.TrangThai),
                "Không thể đổi trạng thái của bản ghi nghỉ phép đã được duyệt.");
        }

        if (!ModelState.IsValid)
        {
            model.MaNv = nhatKy.MaNv;
            model.NgayLamViec = nhatKy.NgayLamViec;
            model.MaCa = nhatKy.MaCa;
            model.ThoiGianVaoThucTe = nhatKy.ThoiGianVaoThucTe;
            model.ThoiGianRaThucTe = nhatKy.ThoiGianRaThucTe;
            var nhanVien = _db.NhanViens.AsNoTracking()
                .Where(nv => nv.MaNv == maNv)
                .Select(nv => nv.HoTen)
                .First();
            model.HoTen = nhanVien;
            model.DanhSachTrangThai = TaoDanhSachTrangThai(nhatKy.TrangThai);
            return View(model);
        }

        nhatKy.TrangThai = model.TrangThai;
        nhatKy.GhiChu = model.GhiChu;
        _db.SaveChanges();
        TempData["ThongBao"] = "Đã cập nhật trạng thái và ghi chú.";
        return RedirectToAction(nameof(Index), new { ngayLamViec });
    }

    private static (DateTime Start, DateTime End) LayKhoangCa(PhanCong phanCong)
    {
        DateTime batDau = phanCong.NgayLamViec.ToDateTime(phanCong.MaCaNavigation.GioBatDau);
        DateTime ketThuc = phanCong.NgayLamViec.ToDateTime(phanCong.MaCaNavigation.GioKetThuc);
        if (ketThuc <= batDau)
        {
            ketThuc = ketThuc.AddDays(1);
        }

        return (batDau, ketThuc);
    }

    private static AttendanceStatus TinhTrangThai(
        PhanCong phanCong,
        DateTime thoiGianVao,
        DateTime? thoiGianRa)
    {
        var (gioBatDau, gioKetThuc) = LayKhoangCa(phanCong);
        bool diMuon = thoiGianVao > gioBatDau.Add(ThoiGianChoPhepDiMuon);
        bool veSom = thoiGianRa.HasValue && thoiGianRa.Value < gioKetThuc.Subtract(ThoiGianChoPhepVeSom);

        if (diMuon && veSom)
        {
            return AttendanceStatus.LateAndEarly;
        }

        if (diMuon)
        {
            return AttendanceStatus.Late;
        }

        if (veSom)
        {
            return AttendanceStatus.EarlyLeave;
        }

        return AttendanceStatus.OnTime;
    }

    private void NapDanhSachThuCongTheoCa(ChamCongThuCongTheoCaViewModel model)
    {
        var caLams = _db.CaLamViecs.OrderBy(ca => ca.MaCa).ToList();
        model.DanhSachCa = caLams.Select(ca => new SelectListItem
        {
            Value = ca.MaCa,
            Text = $"{ca.MaCa} ({ca.GioBatDau:HH:mm} - {ca.GioKetThuc:HH:mm})",
            Selected = ca.MaCa == model.MaCa
        }).ToList();

        if (!model.NgayLamViec.HasValue || string.IsNullOrWhiteSpace(model.MaCa))
            return;

        DateOnly ngay = DateOnly.FromDateTime(model.NgayLamViec.Value.Date);
        var phanCongs = _db.PhanCongs
            .Include(pc => pc.ManvNavigation)
            .Include(pc => pc.LichSuChamCongs)
            .Where(pc => pc.NgayLamViec == ngay && pc.MaCa == model.MaCa)
            .OrderBy(pc => pc.ManvNavigation.HoTen)
            .ToList();

        if (User.IsInRole("TP"))
        {
            var truongPhong = _db.NhanViens.Find(User.Identity?.Name);
            if (truongPhong == null) return;
            phanCongs = phanCongs.Where(pc => pc.ManvNavigation.MaPb == truongPhong.MaPb).ToList();
        }

        model.DaTaiDanhSachNhanVien = true;
        model.DanhSachNhanVien = phanCongs.Select(pc => new NhanVienChamCongThuCongItemViewModel
        {
            MaNv = pc.Manv,
            HoTen = pc.ManvNavigation.HoTen,
            DaChamCong = pc.LichSuChamCongs.Any(),
            DaChamCongRa = pc.LichSuChamCongs.Any(ls => ls.ThoiGianRaThucTe.HasValue),
            DuocChon = !pc.LichSuChamCongs.Any() && model.MaNhanViens.Contains(pc.Manv)
        }).ToList();
    }

    private bool CoQuyenTruyCapNhanVien(string maNv)
    {
        if (!User.IsInRole("TP")) return User.IsInRole("QL");
        var truongPhong = _db.NhanViens.AsNoTracking()
            .Where(nv => nv.MaNv == User.Identity!.Name)
            .Select(nv => nv.MaPb)
            .SingleOrDefault();
        if (truongPhong is null) return false;
        return _db.NhanViens.AsNoTracking()
            .Any(nv => nv.MaNv == maNv && nv.MaPb == truongPhong);
    }

    private bool CoQuyenTruyCapNhanVien(IEnumerable<string> maNvs)
    {
        foreach (string maNv in maNvs)
        {
            if (!CoQuyenTruyCapNhanVien(maNv)) return false;
        }
        return true;
    }

    private static List<SelectListItem> TaoDanhSachTrangThai(int? trangThaiChon = null)
    {
        return Enum.GetValues<AttendanceStatus>()
            .Where(trangThai => trangThai != AttendanceStatus.Leave ||
                trangThaiChon == (int)AttendanceStatus.Leave)
            .Select(trangThai => new SelectListItem
            {
                Value = ((int)trangThai).ToString(),
                Text = trangThai switch
                {
                    AttendanceStatus.OnTime => "Đúng giờ",
                    AttendanceStatus.Late => "Đi muộn",
                    AttendanceStatus.EarlyLeave => "Về sớm",
                    AttendanceStatus.Leave => "Nghỉ phép",
                    AttendanceStatus.LateAndEarly => "Đi muộn và về sớm",
                    _ => trangThai.ToString()
                },
                Selected = trangThaiChon == (int)trangThai
            })
            .ToList();
    }
}
