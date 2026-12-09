using ClosedXML.Excel;
using He_Thong_Cham_Cong.Models;
using He_Thong_Cham_Cong.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Linq;
using System.Threading.Tasks;
namespace He_Thong_Cham_Cong.Controllers
{
    [Authorize(Roles = "NV,QL")]
    public class LichSuChamCongCaNhanController : Controller
    {
        private readonly HeThongChamCongContext db;

        public LichSuChamCongCaNhanController(HeThongChamCongContext db)
        {
            this.db = db;
        }

        public async Task<IActionResult> Index(string? manv, int? thang,int? nam)
        {
            
            string nvHienTai = manv ?? User.Identity?.Name;
            if (string.IsNullOrEmpty(nvHienTai))
            {
                return RedirectToAction("DangNhap", "TaiKhoan");

            }
            int month = thang ?? DateTime.Now.Month;
            int year = nam ?? DateTime.Now.Year;
            NhanVien? nv = await db.NhanViens.FindAsync(nvHienTai);

            List<LichSuChamCong> ds = await db.LichSuChamCongs
                .AsNoTracking()
                .Where(ls => ls.MaNv == nvHienTai && ls.NgayLamViec.Month == month && ls.NgayLamViec.Year == year)
                .OrderByDescending(ls => ls.NgayLamViec).ToListAsync();
            LichSuChamCongThangViewModel ls = new LichSuChamCongThangViewModel
            {
                MaNv = nvHienTai,
                HoTen = nv?.HoTen ?? nvHienTai,
                Thang = month,
                Nam = year,
                TongSoNgayCong = ds.Select(x => x.NgayLamViec).Distinct().Count(),
                SoLanDiMuon = ds.Count(x => x.TrangThai == (int)AttendanceStatus.Late || x.TrangThai == (int)AttendanceStatus.LateAndEarly),
                SoLanVeSom = ds.Count(x => x.TrangThai == (int)AttendanceStatus.EarlyLeave || x.TrangThai == (int)AttendanceStatus.LateAndEarly),
                TongSoGioLam = ds.Sum(x => x.SoGioLam ?? 0),
                DanhSachChamCong = ds
            };


            return View(ls);
        }
        public async Task<IActionResult> XuatExcel(string? manv,int? thang, int? nam)
        {
            // 1. Lấy mã nhân viên từ phiên đăng nhập
            string? maNvHienTai = manv ?? User.Identity?.Name;
            if (string.IsNullOrEmpty(maNvHienTai))
            {
                return RedirectToAction("DangNhap", "TaiKhoan");
            }

            int thangChon = thang ?? DateTime.Now.Month;
            int namChon = nam ?? DateTime.Now.Year;

            // 2. Truy vấn thông tin nhân viên & bảng chấm công
            var nhanVien = await db.NhanViens
                .AsNoTracking()
                .FirstOrDefaultAsync(nv => nv.MaNv == maNvHienTai);

            var danhSach = await db.LichSuChamCongs
                .AsNoTracking()

                .Where(ls => ls.MaNv == maNvHienTai &&
                             ls.NgayLamViec.Month == thangChon &&
                             ls.NgayLamViec.Year == namChon)
                .OrderByDescending(ls => ls.NgayLamViec)
                .ThenBy(ls => ls.ThoiGianVaoThucTe)
                .ToListAsync();

            // 3. Khởi tạo file Excel bằng ClosedXML
            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add($"Thang_{thangChon}_{namChon}");

                // --- TẠO TIÊU ĐỀ BÁO CÁO ---
                worksheet.Cell(1, 1).Value = $"BÁO CÁO CHẤM CÔNG CÁ NHÂN - THÁNG {thangChon}/{namChon}";
                worksheet.Cell(1, 1).Style.Font.Bold = true;
                worksheet.Cell(1, 1).Style.Font.FontSize = 14;
                worksheet.Range(1, 1, 1, 8).Merge().Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                worksheet.Cell(2, 1).Value = $"Họ và tên: {nhanVien?.HoTen ?? maNvHienTai} | Mã NV: {maNvHienTai}";
                worksheet.Cell(2, 1).Style.Font.Italic = true;
                worksheet.Range(2, 1, 2, 8).Merge().Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                // --- TẠO TIÊU ĐỀ BẢNG ---
                string[] headers = { "STT", "Ngày làm việc", "Ca làm", "Giờ vào", "Giờ ra", "Số giờ làm", "Trạng thái", "Ghi chú" };
                for (int i = 0; i < headers.Length; i++)
                {
                    var cell = worksheet.Cell(4, i + 1);
                    cell.Value = headers[i];
                    cell.Style.Font.Bold = true;
                   
                    cell.Style.Font.FontColor = XLColor.Black;
                    cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                }

                // --- ĐỔ DỮ LIỆU VÀO BẢNG ---
                int row = 5;
                int stt = 1;
                foreach (var item in danhSach)
                {
                    worksheet.Cell(row, 1).Value = stt++;
                    worksheet.Cell(row, 2).Value = item.NgayLamViec.ToString("dd/MM/yyyy");
                    worksheet.Cell(row, 3).Value = item.MaCa;
                    worksheet.Cell(row, 4).Value = item.ThoiGianVaoThucTe.ToString("HH:mm:ss");
                    worksheet.Cell(row, 5).Value = item.ThoiGianRaThucTe.HasValue ? item.ThoiGianRaThucTe.Value.ToString("HH:mm:ss") : "--:--:--";
                    worksheet.Cell(row, 6).Value = item.SoGioLam.HasValue ? item.SoGioLam.Value : 0;

                    // Định dạng tên trạng thái
                    string trangThaiText = item.TrangThai switch
                    {
                        (int)AttendanceStatus.OnTime => "Đúng giờ",
                        (int)AttendanceStatus.Late => "Đi muộn",
                        (int)AttendanceStatus.EarlyLeave => "Về sớm",
                        (int)AttendanceStatus.LateAndEarly => "Đi muộn & Về sớm",
                        _ => "Khác"
                    };
                    worksheet.Cell(row, 7).Value = trangThaiText;
                    worksheet.Cell(row, 8).Value = item.GhiChu ?? string.Empty;

                    // Căn chỉnh vị trí chữ
                    worksheet.Cell(row, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    worksheet.Cell(row, 2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    worksheet.Cell(row, 3).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    worksheet.Cell(row, 4).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    worksheet.Cell(row, 5).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    worksheet.Cell(row, 6).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                    worksheet.Cell(row, 7).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                    row++;
                }

                // Tự động căn chỉnh chiều rộng cột cho đẹp
                worksheet.Columns().AdjustToContents();

                // --- XUẤT FILE FILE VỀ TRÌNH DUYỆT ---
                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    var content = stream.ToArray();
                    string fileName = $"ChamCong_{maNvHienTai}_Thang{thangChon}_{namChon}.xlsx";

                    return File(
                        content,
                        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                        fileName
                    );
                }
            }
        }
    }
}
     

