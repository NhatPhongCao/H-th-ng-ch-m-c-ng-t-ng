using ClosedXML.Excel;
using He_Thong_Cham_Cong.Models;
using He_Thong_Cham_Cong.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
namespace He_Thong_Cham_Cong.Controllers
{
    
    public class LichSuChamCongCaNhanController : Controller
    {
        private readonly HeThongChamCongContext _db;

        public LichSuChamCongCaNhanController(HeThongChamCongContext context)
        {
            _db = context;
        }
        [Authorize(Roles = "QL,NV,TP")]
        public IActionResult Index(string? manv, int? thang,int? nam)
        {
            string? maNvCanXem = LayMaNhanVienCanXem(manv);
            if (maNvCanXem == null) return Forbid();

            int month = thang ?? DateTime.Now.Month;
            int year = nam ?? DateTime.Now.Year;
            NhanVien? nv = _db.NhanViens.Find(maNvCanXem);

            // QL xem được toàn bộ nhân viên; TP chỉ chọn được nhân viên trong phòng mình.
            if (User.IsInRole("QL") || User.IsInRole("TP"))
            {
                NapDanhSachNhanVien(maNvCanXem);
                ViewBag.ChoPhepChonNhanVien = true;
            }

            List<LichSuChamCong> ds = _db.LichSuChamCongs
                .AsNoTracking()
                .Where(ls => ls.MaNv == maNvCanXem && ls.NgayLamViec.Month == month && ls.NgayLamViec.Year == year)
                .OrderByDescending(ls => ls.NgayLamViec).ToList();
            LichSuChamCongThangViewModel ls = new LichSuChamCongThangViewModel
            {
                MaNv = maNvCanXem,
                HoTen = nv?.HoTen ?? maNvCanXem,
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
        [Authorize(Roles = "QL,NV,TP")]
        public IActionResult XuatExcel(string? manv,int? thang, int? nam)
        {
            string? maNvCanXem = LayMaNhanVienCanXem(manv);
            if (maNvCanXem == null) return Forbid();

            int thangChon = thang ?? DateTime.Now.Month;
            int namChon = nam ?? DateTime.Now.Year;

            // 2. Truy vấn thông tin nhân viên & bảng chấm công
            var nhanVien = _db.NhanViens
                .AsNoTracking()
                .FirstOrDefault(nv => nv.MaNv == maNvCanXem);

            var danhSach = _db.LichSuChamCongs
                .AsNoTracking()

                .Where(ls => ls.MaNv == maNvCanXem &&
                             ls.NgayLamViec.Month == thangChon &&
                             ls.NgayLamViec.Year == namChon)
                .OrderByDescending(ls => ls.NgayLamViec)
                .ThenBy(ls => ls.ThoiGianVaoThucTe)
                .ToList();

            // 3. Khởi tạo file Excel bằng ClosedXML
            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add($"Thang_{thangChon}_{namChon}");

                // --- TẠO TIÊU ĐỀ BÁO CÁO ---
                worksheet.Cell(1, 1).Value = $"BÁO CÁO CHẤM CÔNG CÁ NHÂN - THÁNG {thangChon}/{namChon}";
                worksheet.Cell(1, 1).Style.Font.Bold = true;
                worksheet.Cell(1, 1).Style.Font.FontSize = 14;
                worksheet.Range(1, 1, 1, 8).Merge().Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                worksheet.Cell(2, 1).Value = $"Họ và tên: {nhanVien?.HoTen ?? maNvCanXem} | Mã NV: {maNvCanXem}";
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
                    worksheet.Cell(row, 4).Value = item.ThoiGianVaoThucTe?.ToString("HH:mm:ss") ?? "--:--:--";
                    worksheet.Cell(row, 5).Value = item.ThoiGianRaThucTe.HasValue ? item.ThoiGianRaThucTe.Value.ToString("HH:mm:ss") : "--:--:--";
                    worksheet.Cell(row, 6).Value = item.SoGioLam.HasValue ? item.SoGioLam.Value : 0;

                    // Định dạng tên trạng thái
                    string trangThaiText = item.TrangThai switch
                    {
                        (int)AttendanceStatus.OnTime => "Đúng giờ",
                        (int)AttendanceStatus.Late => "Đi muộn",
                        (int)AttendanceStatus.EarlyLeave => "Về sớm",
                        (int)AttendanceStatus.Leave => "Nghỉ phép",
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
                    string fileName = $"ChamCong_{maNvCanXem}_Thang{thangChon}_{namChon}.xlsx";

                    return File(
                        content,
                        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                        fileName
                    );
                }
            }
        }

        // Trả về mã nhân viên mà tài khoản hiện tại được phép xem.
        private string? LayMaNhanVienCanXem(string? maNvDuocChon)
        {
            string? maNvDangNhap = User.Identity?.Name;
            if (string.IsNullOrWhiteSpace(maNvDangNhap)) return null;

            if (User.IsInRole("QL"))
            {
                string maNv = string.IsNullOrWhiteSpace(maNvDuocChon) ? maNvDangNhap : maNvDuocChon;
                bool nhanVienTonTai = _db.NhanViens.Any(nv => nv.MaNv == maNv);
                return nhanVienTonTai ? maNv : null;
            }

            if (User.IsInRole("TP"))
            {
                string? maPhongBan = _db.NhanViens
                    .Where(nv => nv.MaNv == maNvDangNhap)
                    .Select(nv => nv.MaPb)
                    .FirstOrDefault();

                if (string.IsNullOrWhiteSpace(maPhongBan)) return null;

                string maNv = string.IsNullOrWhiteSpace(maNvDuocChon) ? maNvDangNhap : maNvDuocChon;
                bool cungPhongBan = _db.NhanViens.Any(nv =>
                    nv.MaNv == maNv && nv.MaPb == maPhongBan);

                return cungPhongBan ? maNv : null;
            }

            // NV chỉ được xem lịch sử của chính mình, dù có sửa tham số trên URL.
            return maNvDangNhap;
        }

        // Nạp danh sách nhân viên dùng trong hộp chọn trên trang lịch sử.
        private void NapDanhSachNhanVien(string maNvDangChon)
        {
            var danhSachNhanVien = _db.NhanViens.AsNoTracking();

            if (User.IsInRole("TP"))
            {
                string? maPhongBan = _db.NhanViens
                    .Where(nv => nv.MaNv == User.Identity!.Name)
                    .Select(nv => nv.MaPb)
                    .FirstOrDefault();

                danhSachNhanVien = danhSachNhanVien.Where(nv => nv.MaPb == maPhongBan);
            }

            ViewBag.DanhSachNhanVien = danhSachNhanVien
                .OrderBy(nv => nv.HoTen)
                .Select(nv => new SelectListItem
                {
                    Value = nv.MaNv,
                    Text = nv.HoTen + " (" + nv.MaNv + ")",
                    Selected = nv.MaNv == maNvDangChon
                })
                .ToList();
        }
    }
}
     

