using He_Thong_Cham_Cong.Models;
using He_Thong_Cham_Cong.ViewModels;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace He_Thong_Cham_Cong.Controllers
{
    [Authorize(Roles = "QL,TP")]
    public class ThongKeController : Controller
    {
        private readonly HeThongChamCongContext _db;

        public ThongKeController(HeThongChamCongContext context)
        {
            _db = context;
        }

        public IActionResult Index(int? thang, int? nam, string? maPb)
        {
            int thangChon = thang ?? DateTime.Today.Month;
            int namChon = nam ?? DateTime.Today.Year;
            if (thangChon < 1 || thangChon > 12 || namChon < 2000 || namChon > 2100)
                return BadRequest("Tháng hoặc năm thống kê không hợp lệ.");

            ThongKeViewModel? model = TaoThongKe(thangChon, namChon, maPb);
            return model == null ? Forbid() : View(model);
        }

        public IActionResult XuatExcel(int? thang, int? nam, string? maPb)
        {
            int thangChon = thang ?? DateTime.Today.Month;
            int namChon = nam ?? DateTime.Today.Year;
            if (thangChon < 1 || thangChon > 12 || namChon < 2000 || namChon > 2100)
                return BadRequest("Tháng hoặc năm thống kê không hợp lệ.");

            ThongKeViewModel? model = TaoThongKe(thangChon, namChon, maPb);
            if (model == null) return Forbid();

            string tenPhamVi = "ToanHeThong";
            if (!string.IsNullOrWhiteSpace(model.MaPb)) tenPhamVi = model.MaPb;

            using var workbook = new XLWorkbook();
            var worksheet = workbook.Worksheets.Add("ThongKeChamCong");
            worksheet.Cell(1, 1).Value = "BÁO CÁO THỐNG KÊ CHẤM CÔNG";
            worksheet.Range(1, 1, 1, 9).Merge();
            worksheet.Cell(1, 1).Style.Font.Bold = true;
            worksheet.Cell(1, 1).Style.Font.FontSize = 16;
            worksheet.Cell(1, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            worksheet.Cell(2, 1).Value = $"Tháng {model.Thang}/{model.Nam}";
            worksheet.Range(2, 1, 2, 9).Merge();
            worksheet.Cell(2, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            string tenPhongBan = model.MaPb == null ? "Tất cả phòng ban" : _db.PhongBans.AsNoTracking().Where(pb => pb.MaPb == model.MaPb).Select(pb => pb.TenPb).FirstOrDefault() ?? model.MaPb;
            worksheet.Cell(3, 1).Value = $"Phạm vi: {tenPhongBan}";
            worksheet.Range(3, 1, 3, 9).Merge();
            worksheet.Cell(4, 1).Value = $"Xuất lúc: {DateTime.Now:dd/MM/yyyy HH:mm} | Người xuất: {User.Identity?.Name ?? "Không xác định"}";
            worksheet.Range(4, 1, 4, 9).Merge();

            worksheet.Cell(5, 1).Value = "Tổng lượt phân công";
            worksheet.Cell(5, 2).Value = model.TongLuotPhanCong;
            worksheet.Cell(5, 3).Value = "Đi làm";
            worksheet.Cell(5, 4).Value = model.TongLuotDiLam;
            worksheet.Cell(5, 5).Value = "Nghỉ phép";
            worksheet.Cell(5, 6).Value = model.TongLuotNghiPhep;
            worksheet.Cell(5, 7).Value = "Thiếu chấm công";
            worksheet.Cell(5, 8).Value = model.TongLuotThieuChamCong;
            worksheet.Cell(6, 1).Value = "Đi muộn";
            worksheet.Cell(6, 2).Value = model.TongLuotDiMuon;
            worksheet.Cell(6, 3).Value = "Về sớm";
            worksheet.Cell(6, 4).Value = model.TongLuotVeSom;
            worksheet.Cell(6, 5).Value = "Tổng giờ làm";
            worksheet.Cell(6, 6).Value = model.TongSoGioLam;

            int cot = 1;
            worksheet.Cell(8, cot++).Value = "Mã nhân viên";
            worksheet.Cell(8, cot++).Value = "Họ tên";
            if (model.HienCotPhongBan) worksheet.Cell(8, cot++).Value = "Phòng ban";
            worksheet.Cell(8, cot++).Value = "Lượt phân công";
            worksheet.Cell(8, cot++).Value = "Lượt đi làm";
            worksheet.Cell(8, cot++).Value = "Lượt nghỉ phép";
            worksheet.Cell(8, cot++).Value = "Lượt thiếu chấm công";
            worksheet.Cell(8, cot++).Value = "Lượt đi muộn";
            worksheet.Cell(8, cot++).Value = "Lượt về sớm";
            worksheet.Cell(8, cot).Value = "Tổng giờ làm";
            int soCot = cot;
            worksheet.Range(8, 1, 8, soCot).Style.Font.Bold = true;
            worksheet.Range(8, 1, 8, soCot).Style.Fill.BackgroundColor = XLColor.LightBlue;

            int dong = 9;
            foreach (var nv in model.DanhSachNhanVien)
            {
                cot = 1;
                worksheet.Cell(dong, cot++).Value = nv.MaNv;
                worksheet.Cell(dong, cot++).Value = nv.HoTen;
                if (model.HienCotPhongBan) worksheet.Cell(dong, cot++).Value = nv.TenPhongBan;
                worksheet.Cell(dong, cot++).Value = nv.LuotPhanCong;
                worksheet.Cell(dong, cot++).Value = nv.LuotDiLam;
                worksheet.Cell(dong, cot++).Value = nv.LuotNghiPhep;
                worksheet.Cell(dong, cot++).Value = nv.LuotThieuChamCong;
                worksheet.Cell(dong, cot++).Value = nv.LuotDiMuon;
                worksheet.Cell(dong, cot++).Value = nv.LuotVeSom;
                worksheet.Cell(dong, cot).Value = nv.TongSoGioLam;
                dong++;
            }

            if (dong > 9)
                worksheet.Range(8, 1, dong - 1, soCot).SetAutoFilter();
            worksheet.SheetView.FreezeRows(8);
            worksheet.Columns(1, soCot).AdjustToContents();
            worksheet.Column(soCot).Style.NumberFormat.Format = "0.##";

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            string tenTep = $"ThongKeChamCong_{tenPhamVi}_Thang{model.Thang}_{model.Nam}.xlsx";
            return File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", tenTep);
        }

        private ThongKeViewModel? TaoThongKe(int thang, int nam, string? maPb)
        {
            bool laQuanLy = User.IsInRole("QL");
            if (!laQuanLy)
            {
                string? maNv = User.Identity?.Name;
                string? maPhongBan = _db.PhongBans.AsNoTracking()
                    .Where(pb => pb.TruongPhong == maNv)
                    .Select(pb => pb.MaPb)
                    .FirstOrDefault();
                if (string.IsNullOrWhiteSpace(maNv) || maPhongBan == null)
                    return null;

                // Không dùng mã phòng ban do trình duyệt gửi lên đối với TP.
                maPb = maPhongBan;
            }

            var phongBans = _db.PhongBans.AsNoTracking().OrderBy(pb => pb.TenPb);
            DateOnly ngayDauThang = new(nam, thang, 1);
            var truyVan = _db.PhanCongs.AsNoTracking()
                .Where(pc => pc.NgayLamViec >= ngayDauThang && pc.NgayLamViec < ngayDauThang.AddMonths(1));
            if (maPb != null)
                truyVan = truyVan.Where(pc => pc.ManvNavigation.MaPb == maPb);

            var phanCongs = truyVan
                .Include(pc => pc.ManvNavigation).ThenInclude(nv => nv.MaPbNavigation)
                .Include(pc => pc.MaCaNavigation)
                .Include(pc => pc.LichSuChamCongs)
                .OrderBy(pc => pc.ManvNavigation.HoTen)
                .ThenBy(pc => pc.NgayLamViec)
                .ToList();

            DateTime thoiDiemHienTai = DateTime.Now;

            var model = new ThongKeViewModel
            {
                Thang = thang,
                Nam = nam,
                MaPb = maPb,
                HienCotPhongBan = laQuanLy,
                DanhSachPhongBan = laQuanLy
                    ? phongBans.Select(pb => new SelectListItem { Value = pb.MaPb, Text = pb.TenPb, Selected = pb.MaPb == maPb }).ToList()
                    : new List<SelectListItem>()
            };

            foreach (var nhom in phanCongs.GroupBy(pc => pc.Manv))
            {
                var nhanVien = nhom.First().ManvNavigation;
                var cacLuot = nhom.ToList();
                int demTrangThai(int trangThai) => cacLuot.Count(pc => pc.LichSuChamCongs.Any(ls => ls.TrangThai == trangThai));
                int diMuon = cacLuot.Count(pc => pc.LichSuChamCongs.Any(ls => ls.TrangThai == (int)AttendanceStatus.Late || ls.TrangThai == (int)AttendanceStatus.LateAndEarly));
                int veSom = cacLuot.Count(pc => pc.LichSuChamCongs.Any(ls => ls.TrangThai == (int)AttendanceStatus.EarlyLeave || ls.TrangThai == (int)AttendanceStatus.LateAndEarly));
                int diLam = cacLuot.Count(pc => pc.LichSuChamCongs.Any(ls => ls.TrangThai == (int)AttendanceStatus.OnTime || ls.TrangThai == (int)AttendanceStatus.Late || ls.TrangThai == (int)AttendanceStatus.EarlyLeave || ls.TrangThai == (int)AttendanceStatus.LateAndEarly));
                decimal soGioLam = cacLuot.Sum(pc => pc.LichSuChamCongs.Where(ls => ls.TrangThai != (int)AttendanceStatus.Leave).Sum(ls => ls.SoGioLam ?? 0));

                model.DanhSachNhanVien.Add(new ThongKeNhanVienViewModel
                {
                    MaNv = nhom.Key,
                    HoTen = nhanVien.HoTen,
                    TenPhongBan = nhanVien.MaPbNavigation?.TenPb ?? "Chưa phân phòng",
                    LuotPhanCong = cacLuot.Count,
                    LuotDiLam = diLam,
                    LuotNghiPhep = demTrangThai((int)AttendanceStatus.Leave),
                    LuotThieuChamCong = cacLuot.Count(pc => !pc.LichSuChamCongs.Any() && DaKetThucCa(pc, thoiDiemHienTai)),
                    LuotDiMuon = diMuon,
                    LuotVeSom = veSom,
                    TongSoGioLam = soGioLam
                });
            }

            model.TongLuotPhanCong = model.DanhSachNhanVien.Sum(nv => nv.LuotPhanCong);
            model.TongLuotDiLam = model.DanhSachNhanVien.Sum(nv => nv.LuotDiLam);
            model.TongLuotNghiPhep = model.DanhSachNhanVien.Sum(nv => nv.LuotNghiPhep);
            model.TongLuotThieuChamCong = model.DanhSachNhanVien.Sum(nv => nv.LuotThieuChamCong);
            model.TongLuotDiMuon = model.DanhSachNhanVien.Sum(nv => nv.LuotDiMuon);
            model.TongLuotVeSom = model.DanhSachNhanVien.Sum(nv => nv.LuotVeSom);
            model.TongSoGioLam = model.DanhSachNhanVien.Sum(nv => nv.TongSoGioLam);
            return model;
        }

        // Chỉ tính thiếu chấm công khi ca làm việc đã kết thúc so với thời điểm hiện tại (có cộng 1 ngày cho ca qua đêm).
        private static bool DaKetThucCa(PhanCong phanCong, DateTime thoiDiemHienTai)
        {
            DateTime batDauCa = phanCong.NgayLamViec.ToDateTime(phanCong.MaCaNavigation.GioBatDau);
            DateTime ketThucCa = phanCong.NgayLamViec.ToDateTime(phanCong.MaCaNavigation.GioKetThuc);
            if (ketThucCa <= batDauCa)
            {
                ketThucCa = ketThucCa.AddDays(1);
            }

            return ketThucCa <= thoiDiemHienTai;
        }
    }
}
