# Hệ thống Quản lý Chấm công Tự động

Hệ thống quản lý chấm công nhân sự gồm ứng dụng **Web quản trị** và ứng dụng **Trạm Camera nhận diện khuôn mặt** kết nối đồng bộ trên cùng cơ sở dữ liệu tập trung **Microsoft SQL Server**.

## Công nghệ sử dụng

- **Nền tảng:** `.NET 9.0`
- **Ứng dụng Web:** ASP.NET Core MVC, Razor Views, Bootstrap 5, Cookie Authentication (`OnValidatePrincipal`)
- **Ứng dụng Camera:** Windows Forms (`.NET 9`) + `Emgu.CV 4.10.0.5680` (Haar Cascade `haarcascade_frontalface_default.xml`, vector ảnh xám 32×32, ngưỡng 75%, chống lặp 8 giây)
- **CSDL & ORM:** Microsoft SQL Server (`HeThongChamCong`) + Entity Framework Core `9.0.0`
- **Xuất báo cáo:** `ClosedXML 0.105.1` (`.xlsx`)

## Cấu trúc chính

- `He Thong Cham Cong/He Thong Cham Cong/`: Ứng dụng Web ASP.NET Core MVC (Controllers, Models, ViewModels, Views, `Service/FaceService.cs`).
- `He Thong Cham Cong/Camera/`: Ứng dụng WinForms Trạm Camera chấm công tự động.
- `He Thong Cham Cong/Database/HeThongChamCong.sql`: Kịch bản SQL khởi tạo cơ sở dữ liệu hoàn chỉnh (cấu trúc bảng, ràng buộc và dữ liệu mẫu).

## Hướng dẫn chạy nhanh

1. **Khởi tạo cơ sở dữ liệu:**
   - Mở SQL Server Management Studio (SSMS) và chạy tệp kịch bản `He Thong Cham Cong/Database/HeThongChamCong.sql` (tự động tạo cơ sở dữ liệu `HeThongChamCong` cùng toàn bộ bảng, ràng buộc và dữ liệu mẫu).
2. **Cấu hình chuỗi kết nối:**
   - Kiểm tra `DefaultConnection` trong `He Thong Cham Cong/He Thong Cham Cong/appsettings.json` (mặc định `Server=.;Database=HeThongChamCong;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true`).
3. **Biên dịch và chạy ứng dụng:**
   - Mở `He Thong Cham Cong/He Thong Cham Cong.slnx` bằng Visual Studio 2022+ (hoặc chạy `dotnet build "He Thong Cham Cong/He Thong Cham Cong.slnx"`).
   - Chạy dự án Web `He Thong Cham Cong` (mở trang đăng nhập `/TaiKhoan/DangNhap`).
   - Chạy dự án `Camera` trên máy có Webcam để quét khuôn mặt chấm công tự động.

## Tài khoản demo kiểm thử

| Vai trò | Mã nhân viên (`MaNV`) | Mật khẩu (`MatKhau`) | Phạm vi chính |
| :--- | :---: | :---: | :--- |
| **Quản lý (`QL`)** | `NV004` | `123456` | Quản lý phòng ban, bổ nhiệm TP, chuyển phòng, nhân viên, ca làm, phân công, khóa tài khoản, thống kê toàn công ty |
| **Trưởng phòng (`TP`)** | `NV003` | `123456` | Duyệt khiếu nại & xem minh chứng cùng phòng, duyệt nghỉ phép cùng phòng, thống kê phòng ban |
| **Nhân viên (`NV`)** | `NV005` | `123456` | Xem lịch sử chấm công cá nhân, xuất Excel cá nhân, gửi khiếu nại kèm minh chứng, tạo đơn nghỉ phép |
