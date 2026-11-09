using He_Thong_Cham_Cong.Models;
using He_Thong_Cham_Cong.Service;
using He_Thong_Cham_Cong.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace He_Thong_Cham_Cong.Controllers;

public class ChamCongController : Controller
{
    private const double NguongNhanDien = 95.0;
    private static readonly TimeSpan ThoiGianChoPhep = TimeSpan.FromMinutes(5);
    private readonly HeThongChamCongContext db;
    private readonly FaceService dichVuKhuonMat;
    private readonly ILogger<ChamCongController> logger;

    public ChamCongController(
        HeThongChamCongContext db,
        FaceService dichVuKhuonMat,
        ILogger<ChamCongController> logger)
    {
        this.db = db;
        this.dichVuKhuonMat = dichVuKhuonMat;
        this.logger = logger;
    }

    public async Task<IActionResult> Index(DateOnly? ngayLamViec)
    {
        IQueryable<LichSuChamCong> query = db.LichSuChamCongs
            .AsNoTracking()
            .Include(ls => ls.PhanCong).ThenInclude(pc => pc.MaCaNavigation)
            .Include(ls => ls.PhanCong).ThenInclude(pc => pc.ManvNavigation);

        if (ngayLamViec.HasValue)
        {
            query = query.Where(ls => ls.NgayLamViec == ngayLamViec.Value);
        }

        ViewBag.NgayLamViec = ngayLamViec?.ToString("yyyy-MM-dd");
        ViewBag.TrangThais = TaoDanhSachTrangThai();
        return View(await query.OrderByDescending(ls => ls.NgayLamViec)
            .ThenBy(ls => ls.ThoiGianVaoThucTe)
            .ToListAsync());
    }

    [HttpGet]
    public async Task<IActionResult> Them()
    {
        var model = new TaoNhatKyChamCongViewModel
        {
            NgayLamViec = DateTime.Today,
            ThoiGianVaoThucTe = DateTime.Now
        };
        await NapDanhSachTaoThuCongAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> LuuThuCong(TaoNhatKyChamCongViewModel model)
    {
        if (model.ThoiGianVaoThucTe.HasValue && model.ThoiGianRaThucTe.HasValue &&
            model.ThoiGianRaThucTe.Value < model.ThoiGianVaoThucTe.Value)
        {
            ModelState.AddModelError(nameof(model.ThoiGianRaThucTe), "Giờ ra phải bằng hoặc sau giờ vào.");
        }

        if (!Enum.IsDefined((AttendanceStatus)model.TrangThai))
        {
            ModelState.AddModelError(nameof(model.TrangThai), "Trạng thái không hợp lệ.");
        }

        if (ModelState.IsValid)
        {
            DateOnly ngay = DateOnly.FromDateTime(model.NgayLamViec!.Value.Date);
            bool coPhanCong = await db.PhanCongs.AnyAsync(pc =>
                pc.Manv == model.MaNv && pc.MaCa == model.MaCa && pc.NgayLamViec == ngay);
            if (!coPhanCong)
            {
                ModelState.AddModelError(string.Empty, "Nhân viên không được phân công ca này trong ngày đã chọn.");
            }
            else if (await db.LichSuChamCongs.AnyAsync(ls => ls.MaNv == model.MaNv && ls.NgayLamViec == ngay))
            {
                ModelState.AddModelError(string.Empty, "Nhật ký chấm công của nhân viên trong ngày này đã tồn tại.");
            }
        }

        if (!ModelState.IsValid)
        {
            await NapDanhSachTaoThuCongAsync(model);
            return View("Them", model);
        }

        DateOnly ngayLam = DateOnly.FromDateTime(model.NgayLamViec!.Value.Date);
        var nhatKy = new LichSuChamCong
        {
            MaNv = model.MaNv!,
            MaCa = model.MaCa!,
            NgayLamViec = ngayLam,
            ThoiGianVaoThucTe = model.ThoiGianVaoThucTe!.Value,
            ThoiGianRaThucTe = model.ThoiGianRaThucTe,
            SoGioLam = model.ThoiGianRaThucTe.HasValue
                ? Math.Max(0, (int)(model.ThoiGianRaThucTe.Value - model.ThoiGianVaoThucTe.Value).TotalHours)
                : null,
            TrangThai = model.TrangThai,
            GhiChu = model.GhiChu
        };

        db.LichSuChamCongs.Add(nhatKy);
        await db.SaveChangesAsync();
        TempData["ThongBao"] = "Đã thêm nhật ký chấm công.";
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
            TrangThai = nhatKy.TrangThai,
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

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChamCongTuDong(IFormFile? image)
    {
        if (image is null || image.Length == 0)
        {
            return Json(new { success = false, message = "Không nhận diện được khuôn mặt." });
        }

        string vectorMoi;
        try
        {
            vectorMoi = dichVuKhuonMat.TrichXuatVector(image);
        }
        catch (InvalidOperationException)
        {
            return Json(new { success = false, message = "Không nhận diện được khuôn mặt." });
        }
        catch (ArgumentException)
        {
            return Json(new { success = false, message = "Không nhận diện được khuôn mặt." });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Không thể xử lý ảnh chấm công.");
            return Json(new { success = false, message = "Không thể xử lý ảnh chấm công." });
        }

        var khuonMatKhop = await db.KhuonMats
            .AsNoTracking()
            .Include(km => km.MaNvNavigation)
            .ToListAsync();
        var nhanVienKhop = khuonMatKhop
            .Select(km => new
            {
                KhuonMat = km,
                DoTuongDong = dichVuKhuonMat.TinhDoTuongDong(km.Vector, vectorMoi)
            })
            .Where(item => item.DoTuongDong.HasValue)
            .OrderByDescending(item => item.DoTuongDong)
            .FirstOrDefault();

        if (nhanVienKhop is null || nhanVienKhop.DoTuongDong <= NguongNhanDien)
        {
            return Json(new { success = false, message = "Không nhận diện được khuôn mặt." });
        }

        DateTime thoiGianCham = DateTime.Now;
        DateOnly ngayHienTai = DateOnly.FromDateTime(thoiGianCham);
        DateOnly ngayTruoc = ngayHienTai.AddDays(-1);
        string maNv = nhanVienKhop.KhuonMat.MaNv;
        var phanCongs = await db.PhanCongs
            .AsNoTracking()
            .Include(pc => pc.MaCaNavigation)
            .Where(pc => pc.Manv == maNv && (pc.NgayLamViec == ngayHienTai || pc.NgayLamViec == ngayTruoc))
            .ToListAsync();

        if (phanCongs.Count == 0)
        {
            return Json(new { success = false, message = "ca làm của nhân viên không hợp lệ" });
        }

        var nhatKyMo = await db.LichSuChamCongs
            .Where(ls => ls.MaNv == maNv &&
                (ls.NgayLamViec == ngayHienTai || ls.NgayLamViec == ngayTruoc) &&
                ls.ThoiGianRaThucTe == null)
            .OrderByDescending(ls => ls.NgayLamViec)
            .FirstOrDefaultAsync();

        if (nhatKyMo is not null)
        {
            var phanCong = phanCongs.FirstOrDefault(pc =>
                pc.NgayLamViec == nhatKyMo.NgayLamViec && pc.MaCa == nhatKyMo.MaCa);
            if (phanCong is null)
            {
                return Json(new { success = false, message = "ca làm của nhân viên không hợp lệ" });
            }

            var (gioBatDau, gioKetThuc) = LayKhoangCa(phanCong);
            nhatKyMo.ThoiGianRaThucTe = thoiGianCham;
            nhatKyMo.SoGioLam = Math.Max(0, (int)(thoiGianCham - nhatKyMo.ThoiGianVaoThucTe).TotalHours);
            nhatKyMo.TrangThai = (int)TinhTrangThai(phanCong, nhatKyMo.ThoiGianVaoThucTe, thoiGianCham);
            await db.SaveChangesAsync();

            return Json(new
            {
                success = true,
                message = $"Xin chào '{nhanVienKhop.KhuonMat.MaNvNavigation.HoTen}'",
                eventType = "checkout",
                attendanceStatus = TenTrangThai((AttendanceStatus)nhatKyMo.TrangThai),
                similarity = nhanVienKhop.DoTuongDong.Value
            });
        }

        var caPhuHop = phanCongs
            .Select(pc => new { PhanCong = pc, KhoangCa = LayKhoangCa(pc) })
            .Where(item => thoiGianCham >= item.KhoangCa.Start - ThoiGianChoPhep &&
                thoiGianCham <= item.KhoangCa.End)
            .OrderBy(item => Math.Abs((item.KhoangCa.Start - thoiGianCham).TotalMinutes))
            .FirstOrDefault();

        if (caPhuHop is null)
        {
            return Json(new { success = false, message = "ca làm của nhân viên không hợp lệ" });
        }

        bool daChamCong = await db.LichSuChamCongs.AnyAsync(ls =>
            ls.MaNv == maNv && ls.NgayLamViec == caPhuHop.PhanCong.NgayLamViec);
        if (daChamCong)
        {
            return Json(new { success = false, message = "Nhân viên đã chấm công đủ cho ca này." });
        }

        var nhatKy = new LichSuChamCong
        {
            MaNv = maNv,
            NgayLamViec = caPhuHop.PhanCong.NgayLamViec,
            MaCa = caPhuHop.PhanCong.MaCa,
            ThoiGianVaoThucTe = thoiGianCham,
            TrangThai = (int)TinhTrangThai(caPhuHop.PhanCong, thoiGianCham, null)
        };

        db.LichSuChamCongs.Add(nhatKy);
        await db.SaveChangesAsync();

        return Json(new
        {
            success = true,
            message = $"Xin chào '{nhanVienKhop.KhuonMat.MaNvNavigation.HoTen}'",
            eventType = "checkin",
            attendanceStatus = TenTrangThai((AttendanceStatus)nhatKy.TrangThai),
            similarity = nhanVienKhop.DoTuongDong.Value
        });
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

    private async Task NapDanhSachTaoThuCongAsync(TaoNhatKyChamCongViewModel model)
    {
        model.DanhSachNhanVien = await db.NhanViens
            .AsNoTracking()
            .OrderBy(nv => nv.HoTen)
            .Select(nv => new SelectListItem
            {
                Value = nv.MaNv,
                Text = $"{nv.HoTen} ({nv.MaNv})",
                Selected = nv.MaNv == model.MaNv
            })
            .ToListAsync();
        model.DanhSachCa = await db.CaLamViecs
            .AsNoTracking()
            .OrderBy(ca => ca.MaCa)
            .Select(ca => new SelectListItem
            {
                Value = ca.MaCa,
                Text = $"{ca.MaCa} ({ca.GioBatDau:HH:mm} - {ca.GioKetThuc:HH:mm})",
                Selected = ca.MaCa == model.MaCa
            })
            .ToListAsync();
        model.DanhSachTrangThai = TaoDanhSachTrangThai(model.TrangThai);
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
