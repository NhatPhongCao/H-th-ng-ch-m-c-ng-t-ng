using He_Thong_Cham_Cong.Models;
using He_Thong_Cham_Cong.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace He_Thong_Cham_Cong.Controllers;

public class ChamCongController : Controller
{
    private static readonly TimeSpan ThoiGianChoPhep = TimeSpan.FromMinutes(5);
    private readonly HeThongChamCongContext db;

    public ChamCongController(HeThongChamCongContext db)
    {
        this.db = db;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChamCongRaThuCong(ChamCongThuCongTheoCaViewModel model)
    {
        List<string> maNhanViens = (model.MaNhanViens ?? [])
            .Where(maNv => !string.IsNullOrWhiteSpace(maNv))
            .Distinct()
            .ToList();

        if (maNhanViens.Count == 0)
        {
            ModelState.AddModelError(nameof(model.MaNhanViens), "Vui lòng chọn ít nhất một nhân viên cần chấm ra.");
        }

        if (!string.IsNullOrWhiteSpace(model.MaCa) &&
            !await db.CaLamViecs.AnyAsync(ca => ca.MaCa == model.MaCa))
        {
            ModelState.AddModelError(nameof(model.MaCa), "Ca làm được chọn không tồn tại.");
        }

        if (!ModelState.IsValid)
        {
            await NapDanhSachThuCongTheoCaAsync(model);
            return View("Them", model);
        }

        DateOnly ngay = DateOnly.FromDateTime(model.NgayLamViec!.Value.Date);
        var nhatKys = await db.LichSuChamCongs
            .Include(ls => ls.PhanCong).ThenInclude(pc => pc.MaCaNavigation)
            .Where(ls => ls.NgayLamViec == ngay && ls.MaCa == model.MaCa &&
                maNhanViens.Contains(ls.MaNv) && ls.ThoiGianRaThucTe == null)
            .ToListAsync();

        if (nhatKys.Count != maNhanViens.Count)
        {
            ModelState.AddModelError(nameof(model.MaNhanViens),
                "Một hoặc nhiều nhân viên chưa chấm vào, đã chấm ra hoặc không thuộc ca đã chọn.");
            await NapDanhSachThuCongTheoCaAsync(model);
            return View("Them", model);
        }

        DateTime thoiGianRa = DateTime.Now;
        foreach (var nhatKy in nhatKys)
        {
            nhatKy.ThoiGianRaThucTe = thoiGianRa;
            nhatKy.SoGioLam = Math.Max(0, (int)(thoiGianRa - nhatKy.ThoiGianVaoThucTe).TotalHours);
            nhatKy.TrangThai = (int)TinhTrangThai(
                nhatKy.PhanCong, nhatKy.ThoiGianVaoThucTe, thoiGianRa);
        }

        await db.SaveChangesAsync();
        TempData["ThongBao"] = $"Đã chấm ra thủ công cho {nhatKys.Count} nhân viên.";
        return RedirectToAction(nameof(Index), new { ngayLamViec = ngay });
    }

    public async Task<IActionResult> Index(DateOnly? ngayLamViec)
    {
        DateOnly ngay = ngayLamViec ?? DateOnly.FromDateTime(DateTime.Today);

        var query = db.LichSuChamCongs
        .AsNoTracking()
        .Where(ls => ls.NgayLamViec == ngay) // Đã sửa lỗi tại đây
        .Include(ls => ls.PhanCong).ThenInclude(pc => pc.MaCaNavigation)
        .Include(ls => ls.PhanCong).ThenInclude(pc => pc.ManvNavigation);

        ViewBag.NgayLamViec = ngay.ToString("yyyy-MM-dd");
        ViewBag.TrangThais = TaoDanhSachTrangThai();

        var result = await query
            .OrderByDescending(ls => ls.NgayLamViec)
            .ThenBy(ls => ls.ThoiGianVaoThucTe)
            .ToListAsync();
        
        return View(result);
    }

    [HttpGet]
    public async Task<IActionResult> Them(ChamCongThuCongTheoCaViewModel model)
    {
        model.NgayLamViec ??= DateTime.Today;
        ModelState.Clear();
        await NapDanhSachThuCongTheoCaAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChamCongVaoThuCong(ChamCongThuCongTheoCaViewModel model)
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
            !await db.CaLamViecs.AnyAsync(ca => ca.MaCa == model.MaCa))
        {
            ModelState.AddModelError(nameof(model.MaCa), "Ca làm được chọn không tồn tại.");
        }

        if (ModelState.IsValid)
        {
            DateOnly ngay = DateOnly.FromDateTime(model.NgayLamViec!.Value.Date);
            List<PhanCong> phanCongsHopLe = await db.PhanCongs
                .AsNoTracking()
                .Include(pc => pc.MaCaNavigation)
                .Where(pc => pc.NgayLamViec == ngay && pc.MaCa == model.MaCa &&
                    !db.LichSuChamCongs.Any(ls => ls.MaNv == pc.Manv && ls.NgayLamViec == ngay))
                .ToListAsync();
            var maNhanViensHopLe = phanCongsHopLe.Select(pc => pc.Manv).ToHashSet();
            if (maNhanViens.Any(maNv => !maNhanViensHopLe.Contains(maNv)))
            {
                ModelState.AddModelError(nameof(model.MaNhanViens),
                    "Một hoặc nhiều nhân viên không còn đủ điều kiện (chưa được phân công hoặc đã có nhật ký). Hãy tải lại danh sách.");
            }
        }

        if (!ModelState.IsValid)
        {
            await NapDanhSachThuCongTheoCaAsync(model);
            return View("Them", model);
        }

        DateOnly ngayLam = DateOnly.FromDateTime(model.NgayLamViec!.Value.Date);
        var phanCongsDaChon = await db.PhanCongs
            .AsNoTracking()
            .Include(pc => pc.MaCaNavigation)
            .Where(pc => pc.NgayLamViec == ngayLam && pc.MaCa == model.MaCa && maNhanViens.Contains(pc.Manv) &&
                !db.LichSuChamCongs.Any(ls => ls.MaNv == pc.Manv && ls.NgayLamViec == ngayLam))
            .ToListAsync();

        if (phanCongsDaChon.Count != maNhanViens.Count)
        {
            ModelState.AddModelError(nameof(model.MaNhanViens), "Danh sách nhân viên vừa thay đổi. Hãy tải lại và thử lại.");
            await NapDanhSachThuCongTheoCaAsync(model);
            return View("Them", model);
        }

        DateTime thoiGianVao = DateTime.Now;
        db.LichSuChamCongs.AddRange(phanCongsDaChon.Select(pc => new LichSuChamCong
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
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(string.Empty, "Không thể lưu nhật ký; có thể một nhân viên vừa được chấm công. Hãy tải lại danh sách.");
            await NapDanhSachThuCongTheoCaAsync(model);
            return View("Them", model);
        }

        TempData["ThongBao"] = $"Đã chấm công thủ công cho {phanCongsDaChon.Count} nhân viên.";
        return RedirectToAction(nameof(Index), new { ngayLamViec = ngayLam });

    }


    [HttpGet]
    public async Task<IActionResult> Sua(string maNv, DateOnly ngayLamViec)
    {
        var nhatKy = await db.LichSuChamCongs
            .AsNoTracking()
            .Include(ls => ls.PhanCong).ThenInclude(pc => pc.ManvNavigation)
            .FirstOrDefaultAsync(ls => ls.MaNv == maNv && ls.NgayLamViec == ngayLamViec);
        if (nhatKy is null)
        {
            return NotFound();
        }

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
    public async Task<IActionResult> Sua(
        string maNv,
        DateOnly ngayLamViec,
        SuaNhatKyChamCongViewModel model)
    {
        if (!Enum.IsDefined((AttendanceStatus)model.TrangThai))
        {
            ModelState.AddModelError(nameof(model.TrangThai), "Trạng thái không hợp lệ.");
        }

        var nhatKy = await db.LichSuChamCongs
            .FirstOrDefaultAsync(ls => ls.MaNv == maNv && ls.NgayLamViec == ngayLamViec);
        if (nhatKy is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            model.MaNv = nhatKy.MaNv;
            model.NgayLamViec = nhatKy.NgayLamViec;
            model.MaCa = nhatKy.MaCa;
            model.ThoiGianVaoThucTe = nhatKy.ThoiGianVaoThucTe;
            model.ThoiGianRaThucTe = nhatKy.ThoiGianRaThucTe;
            var nhanVien = await db.NhanViens.AsNoTracking()
                .Where(nv => nv.MaNv == maNv)
                .Select(nv => nv.HoTen)
                .FirstAsync();
            model.HoTen = nhanVien;
            model.DanhSachTrangThai = TaoDanhSachTrangThai(model.TrangThai);
            return View(model);
        }

        nhatKy.TrangThai = model.TrangThai;
        nhatKy.GhiChu = model.GhiChu;
        await db.SaveChangesAsync();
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
        bool diMuon = thoiGianVao > gioBatDau.Add(ThoiGianChoPhep);
        bool veSom = thoiGianRa.HasValue && thoiGianRa.Value < gioKetThuc.Subtract(ThoiGianChoPhep);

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

    private static string TenTrangThai(AttendanceStatus trangThai)
    {
        return trangThai switch
        {
            AttendanceStatus.OnTime => "Đúng giờ",
            AttendanceStatus.Late => "Đi muộn",
            AttendanceStatus.EarlyLeave => "Về sớm",
            AttendanceStatus.Leave => "Nghỉ phép",
            AttendanceStatus.LateAndEarly => "Đi muộn và về sớm",
            _ => "Không xác định"
        };
    }

    private async Task NapDanhSachThuCongTheoCaAsync(ChamCongThuCongTheoCaViewModel model)
    {
        var caLams = await db.CaLamViecs
            .AsNoTracking()
            .OrderBy(ca => ca.MaCa)
            .ToListAsync();
        model.DanhSachCa = caLams.Select(ca => new SelectListItem
        {
            Value = ca.MaCa,
            Text = $"{ca.MaCa} ({ca.GioBatDau:HH:mm} - {ca.GioKetThuc:HH:mm})",
            Selected = ca.MaCa == model.MaCa
        }).ToList();

        if (!model.NgayLamViec.HasValue || string.IsNullOrWhiteSpace(model.MaCa) ||
            !caLams.Any(ca => ca.MaCa == model.MaCa))
        {
            return;
        }

        DateOnly ngay = DateOnly.FromDateTime(model.NgayLamViec.Value.Date);
        var phanCongs = await db.PhanCongs
            .AsNoTracking()
            .Include(pc => pc.ManvNavigation)
            .Include(pc => pc.LichSuChamCongs)
            .Where(pc => pc.NgayLamViec == ngay && pc.MaCa == model.MaCa)
            .OrderBy(pc => pc.ManvNavigation.HoTen)
            .ToListAsync();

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

    private static List<SelectListItem> TaoDanhSachTrangThai(int? trangThaiChon = null)
    {
        return Enum.GetValues<AttendanceStatus>()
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
