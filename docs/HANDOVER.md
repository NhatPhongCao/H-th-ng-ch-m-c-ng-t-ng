# HỆ THỐNG QUẢN LÝ CHẤM CÔNG
## Tài liệu bàn giao kỹ thuật (Technical Handover)

> **Mục đích:** Tài liệu bàn giao cho lập trình viên tiếp nhận dự án.  
> **Cơ sở tổng hợp:** mã nguồn trong `He Thong Cham Cong.zip`, gói cập nhật Model Phòng Ban `HeThongChamCong_Web_Dot1_ModelPhongBan.zip`, sơ đồ CSDL `CSDL hệ thống.png`, cùng các yêu cầu nghiệp vụ đã được thống nhất trong quá trình trao đổi.  
> **Ngày lập:** 14/12/2026.  
> **Nguyên tắc:** Chỉ ghi nhận trạng thái đã xác nhận. Những nội dung chưa có mã nguồn/DB để kiểm chứng được đánh dấu rõ, không xem là đã hoàn thành.

---

## 1. Tổng quan dự án

Hệ thống quản lý chấm công cho nhân viên, gồm phần ứng dụng web quản trị và thành phần camera nhận diện khuôn mặt được định hướng chạy độc lập để ghi nhận chấm công.

Các nhóm nghiệp vụ chính:

- Quản lý nhân viên và phòng ban.
- Quản lý tài khoản và quyền truy cập.
- Quản lý ca làm việc, phân công ca.
- Ghi nhận và tra cứu lịch sử chấm công.
- Quản lý khiếu nại/chỉnh sửa dữ liệu chấm công.
- Quản lý dữ liệu khuôn mặt phục vụ nhận diện.

**Phạm vi bàn giao hiện có:** gói mã nguồn MVC mới nhất được cung cấp có phần web, Models, Controllers, Views và `FaceService`; không chứa thư mục ứng dụng WinForms Camera, file CSDL SQL, script tạo CSDL, migration hay bộ kiểm thử tự động.

## 2. Tech stack và phiên bản

| Thành phần | Phiên bản / cấu hình xác nhận |
|---|---|
| Ngôn ngữ | C# |
| Nền tảng web | ASP.NET Core MVC |
| Target Framework | `.NET 9.0` (`net9.0`) |
| ORM | Entity Framework Core |
| EF Core SQL Server | `9.0.0` |
| EF Core Tools | `9.0.0` |
| CSDL | Microsoft SQL Server |
| Xác thực web | Cookie Authentication |
| Giao diện | Razor Views (`.cshtml`), Bootstrap và jQuery có trong `wwwroot` |
| Xuất Excel | ClosedXML `0.105.1` |
| Xử lý ảnh/nhận diện | Emgu.CV `4.10.0.5680` |
| Emgu.CV.Bitmap | `4.10.0.5680` |
| Emgu.CV.runtime.windows | `4.10.0.5680` |
| System.Drawing.Common | `9.0.0` |
| Nullable | Bật (`<Nullable>enable</Nullable>`) |
| Implicit usings | Bật (`<ImplicitUsings>enable</ImplicitUsings>`) |

### Cấu hình kết nối hiện tại

Trong `appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=.;Database=HeThongChamCong;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
  }
}
```

`Program.cs` đăng ký `HeThongChamCongContext` qua Dependency Injection bằng connection string `DefaultConnection`.

`HeThongChamCongContext.OnConfiguring()` còn có connection string dự phòng đến `DESKTOP-A89VCHM`. Dự phòng này chỉ được áp dụng khi context không được cấu hình từ bên ngoài (`!optionsBuilder.IsConfigured`). Cần lưu ý khi chạy ứng dụng Camera độc lập: phải xác nhận máy SQL Server thực tế và thống nhất cấu hình kết nối giữa web và Camera.

> Không đưa mật khẩu hoặc thông tin xác thực thật vào Git. Connection string triển khai nên được quản lý bằng User Secrets, biến môi trường hoặc cơ chế cấu hình bảo mật phù hợp.

## 3. Kiến trúc hệ thống

### 3.1. Ứng dụng Web

Kiến trúc hiện tại là ASP.NET Core MVC:

```text
He Thong Cham Cong/
└── He Thong Cham Cong/
    ├── Controllers/       # Xử lý request, nghiệp vụ theo Action
    ├── Models/            # Entity và EF Core DbContext
    ├── ViewModels/        # Model phục vụ form/trình bày
    ├── Service/           # Dịch vụ dùng chung, hiện có FaceService
    ├── Views/             # Razor Views theo Controller
    ├── wwwroot/           # CSS, JS, thư viện, model Haar, file tĩnh
    ├── Program.cs         # DI, Authentication, middleware, route
    ├── appsettings.json   # Cấu hình ứng dụng và connection string
    └── He Thong Cham Cong.csproj
```

Luồng request web:

1. Request đi vào ASP.NET Core middleware pipeline.
2. `UseRouting()` xác định route.
3. `UseAuthentication()` đọc Cookie Authentication.
4. `UseAuthorization()` kiểm tra quyền nếu Action/Controller có khai báo chính sách hoặc `[Authorize]`.
5. MVC gọi Action trong Controller.
6. Controller thao tác dữ liệu thông qua `HeThongChamCongContext`/EF Core.
7. Action trả về View hoặc kết quả phù hợp.

Route mặc định trong `Program.cs`:

```text
/{controller=TaiKhoan}/{action=DangNhap}/{id?}
```

Cookie đăng nhập:
- Login path: `/TaiKhoan/DangNhap`
- Access denied path: `/TaiKhoan/DangNhap`

`FaceService` được đăng ký scoped trong DI.

### 3.2. Thành phần Camera

Các trao đổi trước xác định hệ thống có ứng dụng Camera WinForms độc lập dùng Emgu CV và chia sẻ dữ liệu với SQL Server. Tuy nhiên, thư mục Camera không nằm trong ZIP MVC mới nhất được dùng để lập tài liệu này; vì vậy không thể xác nhận cấu trúc thư mục, phiên bản project, form hoặc trạng thái build của ứng dụng Camera từ gói bàn giao hiện tại.

Các thông tin kỹ thuật đã được xem trong lần rà soát mã Camera trước đó:
- Camera mở thiết bị mặc định bằng `VideoCapture(0)`.
- Có xử lý ảnh định kỳ và cơ chế debounce theo bộ nhớ tiến trình.
- Có luồng tìm phân công trong ngày và ghi nhận chấm công vào/ra.
- Cơ chế debounce trong RAM không thay thế được ràng buộc chống ghi trùng ở CSDL.

## 4. Mô hình dữ liệu hiện có

### 4.1. Danh sách bảng

Sơ đồ CSDL được cung cấp thể hiện các bảng sau:

| Bảng | Vai trò / dữ liệu chính |
|---|---|
| `Ca_Lam_Viec` | Danh mục ca: `MaCa`, `GioBatDau`, `GioKetThuc` |
| `Phan_Cong` | Phân công nhân viên vào ca theo ngày: `MaNV`, `MaCa`, `NgayLamViec` |
| `Lich_Su_Cham_Cong` | Kết quả chấm công theo nhân viên/ngày; giờ vào, giờ ra, số giờ, ca, ghi chú, trạng thái |
| `TrangThaiChamCong` | Danh mục trạng thái chấm công |
| `Khieu_Nai` | Khiếu nại theo lịch sử chấm công, lý do, minh chứng, trạng thái duyệt, người duyệt |
| `Nhan_Vien` | Hồ sơ nhân viên và mã phòng ban |
| `Phong_Ban` | Phòng ban, mô tả, trưởng phòng và số lượng |
| `Tai_Khoan` | Tài khoản đăng nhập, mật khẩu, mã chức vụ và trạng thái |
| `Chuc_Vu` | Danh mục chức vụ gắn với tài khoản |
| `Khuon_Mat` | Vector khuôn mặt gắn với nhân viên |

### 4.2. Các cột thể hiện trên sơ đồ

Tên và kiểu dưới đây được chép theo sơ đồ CSDL được cung cấp; các kiểu có thể khác nếu DB thực tế đã thay đổi.

- **`Ca_Lam_Viec`**: `MaCa` (varchar(5), khóa chính), `GioBatDau` (time), `GioKetThuc` (time).
- **`Phan_Cong`**: `MaNV` (varchar(5)), `MaCa` (varchar(5)), `NgayLamViec` (date); ba cột tạo khóa chính ghép theo model EF hiện tại.
- **`Lich_Su_Cham_Cong`**: `MaNV`, `NgayLamViec` (khóa chính ghép theo model EF hiện tại), `ThoiGianVaoThucTe`, `ThoiGianRaThucTe`, `SoGioLam`, `MaCa`, `GhiChu`, `TrangThai`.
- **`TrangThaiChamCong`**: `MaTrangThai` (int, khóa chính), `TrangThai`.
- **`Khieu_Nai`**: `MaKn` (int, khóa chính), `MaNV`, `NgayLamViec`, `MaCa`, `LyDo`, `MinhChung`, `TrangThaiDuyet`, `NguoiDuyet`.
- **`Nhan_Vien`**: `MaNV` (varchar(5), khóa chính), `HoTen`, `NgaySinh`, `Email`, `DiaChi`, `SDT`, `GioiTinh`, `MaPB`.
- **`Phong_Ban`**: `MaPB` (khóa chính), `TenPB`, `MoTa`, `TruongPhong`, `SoLuong`.
- **`Tai_Khoan`**: `MaNV` (khóa chính/khóa ngoại đến nhân viên), `MatKhau`, `MaCV`, `TrangThai`.
- **`Chuc_Vu`**: `MaCV` (khóa chính), `ChucVu`, `SoLuong`.
- **`Khuon_Mat`**: `MaVector` (int, khóa chính), `MaNV`, `Vector`, `NgayTao`.

### 4.3. Quan hệ dữ liệu đã thể hiện trong Model/EF

- `NhanVien` có thể thuộc một `PhongBan` thông qua `MaPb` (hiện thuộc tính `MaPb` nullable trong Model).
- `PhongBan` có nhiều `NhanVien`.
- `PhongBan.TruongPhong` tham chiếu một nhân viên; Model có navigation `TruongPhongNavigation`.
- `TaiKhoan` liên kết 1–1 với `NhanVien` qua `MaNv`.
- `TaiKhoan.MaCv` liên kết đến `ChucVu`.
- `PhanCong` liên kết đến `NhanVien` và `CaLamViec`.
- `LichSuChamCong` liên kết đến `PhanCong` bằng khóa ghép `(MaNv, MaCa, NgayLamViec)` và liên kết đến `TrangThaiChamCong`.
- `KhieuNai` liên kết đến nhân viên gửi, nhân viên duyệt và lịch sử chấm công.
- `KhuonMat` liên kết đến `NhanVien`.

### 4.4. Trạng thái cập nhật Model Phòng Ban

Trong gói `HeThongChamCong_Web_Dot1_ModelPhongBan.zip`:
- Đã có `DbSet<PhongBan> PhongBans`.
- Đã ánh xạ entity `PhongBan` vào bảng `Phong_Ban`.
- Đã ánh xạ `NhanVien.MaPb` sang cột `MaPB`.
- Đã cấu hình quan hệ Phòng Ban – Nhân Viên.
- Đã cấu hình quan hệ `PhongBan.TruongPhong` – `NhanVien`.
- Đã đặt unique filtered index cho `PhongBan.TruongPhong` để một nhân viên không được đứng đầu nhiều phòng ban.
- Đã cấu hình delete behavior hạn chế xóa dây chuyền cho các quan hệ này.

**Giới hạn quan trọng:** FK `TruongPhong` chỉ đảm bảo người được tham chiếu là một nhân viên tồn tại; nó không tự đảm bảo nhân viên đó thuộc đúng phòng ban. Quy tắc này phải được kiểm tra trong nghiệp vụ khi tạo/cập nhật phòng ban hoặc chuyển nhân viên.

### 4.5. Sơ đồ quan hệ dạng văn bản

```text
Phong_Ban 1 ───── n Nhan_Vien
Phong_Ban ──────── Nhan_Vien (TruongPhong)
Nhan_Vien 1 ───── 1 Tai_Khoan
Chuc_Vu   1 ───── n Tai_Khoan
Nhan_Vien 1 ───── n Phan_Cong
Ca_Lam_Viec 1 ─── n Phan_Cong
Phan_Cong 1 ───── n Lich_Su_Cham_Cong
TrangThaiChamCong 1 ─ n Lich_Su_Cham_Cong
Nhan_Vien 1 ───── n Khuon_Mat
Nhan_Vien 1 ───── n Khieu_Nai (người gửi)
Nhan_Vien 1 ───── n Khieu_Nai (người duyệt, nullable)
Lich_Su_Cham_Cong 1 ─ n Khieu_Nai
```

## 5. Chức năng và trạng thái triển khai

> “Có Controller/View” không đồng nghĩa chức năng đã được kiểm thử hoàn chỉnh. Bảng dưới phân biệt phần đã có mã nguồn với phần còn thiếu nghiệp vụ hoặc kiểm thử.

| Phân hệ | Hiện trạng trong mã nguồn bàn giao | Trạng thái |
|---|---|---|
| Đăng nhập/đăng xuất | Có `TaiKhoanController`, View đăng nhập, Cookie Authentication | Đã có luồng cơ bản; bảo mật cần hoàn thiện |
| Quản lý tài khoản | Có danh sách, tìm kiếm/lọc trạng thái, khóa/mở trạng thái, reset mật khẩu | Đã có mã nguồn; cần rà soát phân quyền và bảo mật mật khẩu |
| Quản lý nhân viên | Có danh sách, tìm kiếm, chi tiết, thêm, cập nhật | Đã có mã nguồn; chưa có quản lý theo phòng ban hoàn chỉnh |
| Quản lý ca | Có `CaLamController`, danh sách và chi tiết ca | Đã có mã nguồn |
| Phân công ca | Có danh sách, form thiết lập và lưu phân công | Đã có mã nguồn; ràng buộc một ca/ngày chưa được đảm bảo ở khóa hiện tại |
| Chấm công thủ công | Có trang danh sách, thêm/sửa và Action chấm công vào/ra thủ công | Đã có mã nguồn; cần kiểm thử nghiệp vụ và quyền |
| Lịch sử chấm công cá nhân | Có tra cứu theo nhân viên/tháng/năm và xuất Excel | Đã có mã nguồn; cần giới hạn dữ liệu theo người đăng nhập |
| Khiếu nại | Có gửi khiếu nại, danh sách và duyệt khiếu nại | Đã có mã nguồn; cần siết quyền, xác thực chủ thể và kiểm tra file minh chứng |
| Quản lý khuôn mặt | Có danh sách, form thêm, thêm và xóa vector | Đã có mã nguồn; chất lượng nhận diện và an toàn dữ liệu cần đánh giá |
| Nhận diện khuôn mặt | Có `FaceService` dùng Haar Cascade và vector ảnh xám 32×32 | Đã có dịch vụ trích xuất/so sánh; không phải mô hình nhận diện sinh trắc học hiện đại |
| Quản lý phòng ban | Model và EF mapping được cập nhật trong gói Dot1 | Đang làm; chưa có Controller/View quản lý phòng ban trong gói |
| Phân quyền Admin/Trưởng phòng/Nhân viên | Yêu cầu nghiệp vụ đã chốt, nhưng code vẫn dùng vai trò cũ `QL`, `NV` | Đang làm; chưa triển khai đầy đủ |
| Giới hạn dữ liệu theo phòng ban | Quy tắc nghiệp vụ đã chốt, code chưa có scope theo phòng ban | Chưa hoàn thành |
| Ứng dụng Camera WinForms | Có trao đổi và rà soát mã trước đó, nhưng không có trong ZIP web mới nhất | Không thể xác nhận từ gói bàn giao hiện tại |
| CSDL triển khai/migration | Không có SQL script, DB backup hoặc EF migration trong ZIP | Chưa có để xác minh |

## 6. Quyết định nghiệp vụ/kỹ thuật đã chốt

### 6.1. Phòng ban và nhân sự

1. Mỗi nhân viên thuộc **đúng một phòng ban tại một thời điểm**.
2. Mỗi phòng ban có **đúng một trưởng phòng**.
3. Trưởng phòng phải là nhân viên thuộc chính phòng ban đó.
4. Trưởng phòng chỉ xem và quản lý nhân viên, phân công và dữ liệu chấm công trong phòng ban mình.
5. Admin có quyền quản trị trên toàn hệ thống.
6. Chỉ Admin được chuyển nhân viên giữa các phòng ban hoặc cấp/thu hồi quyền trưởng phòng.
7. Khi thay đổi trưởng phòng phải bảo đảm phòng ban không rơi vào trạng thái thiếu hoặc có nhiều trưởng phòng.

### 6.2. Tách chức vụ và quyền ứng dụng

- `ChucVu` là **chức danh công việc** trong tổ chức, ví dụ: Giám đốc, Trưởng phòng, Phó phòng, Nhân viên.
- `VaiTro` là **quyền truy cập ứng dụng**, gồm ba vai trò đã chốt:
  - `Admin`
  - `TruongPhong`
  - `NhanVien`

Không dùng chức danh công việc làm thay cho quyền truy cập hệ thống. Mã hiện tại vẫn đang dùng `TaiKhoan.MaCv` và các role cũ `QL`, `NV`; việc chuyển đổi sang mô hình ba vai trò chưa hoàn tất.

### 6.3. Ca làm việc

Ba ca đã thống nhất:

| Mã ca | Giờ bắt đầu | Giờ kết thúc |
|---|---:|---:|
| `CA01` | 06:00 | 14:00 |
| `CA02` | 14:00 | 22:00 |
| `CA03` | 22:00 | 06:00 ngày hôm sau |

- Một nhân viên chỉ được phân công **một ca trong một ngày**.
- `CA03` là ca qua ngày; khi tính thời điểm kết thúc phải xử lý ngày hôm sau.

### 6.4. Kiến trúc dữ liệu

- Web dùng ASP.NET Core MVC và EF Core SQL Server.
- `HeThongChamCongContext` là DbContext dùng chung mô hình dữ liệu.
- Web lấy connection string từ cấu hình thông qua DI.
- Camera là thành phần riêng đã được định hướng dùng chung SQL Server; cần thống nhất cấu hình kết nối khi đưa vào cùng solution.

## 7. Bug tồn đọng và rủi ro kỹ thuật

### 7.1. Bảo mật và phân quyền

1. **Mật khẩu đang lưu dạng plaintext:** `TaiKhoan.MatKhau` được map độ dài tối đa 20, không phải password hash. Controller đăng nhập so sánh trực tiếp chuỗi. Cần chuyển sang password hashing chuẩn ASP.NET Core Identity/PasswordHasher và có kế hoạch đổi dữ liệu hiện hữu.
2. **Vai trò chưa theo mô hình đã chốt:** Controller còn dùng `QL`/`NV`; chưa có đầy đủ `Admin`/`TruongPhong`/`NhanVien`.
3. **Phân quyền không đồng nhất:** một số Controller/Action như quản lý ca, khuôn mặt và trang danh sách khiếu nại chưa có `[Authorize]` rõ ràng. Cần rà soát mọi endpoint, không chỉ ẩn menu ở View.
4. **Tra cứu lịch sử theo `manv` từ URL:** `LichSuChamCongCaNhanController.Index` và `XuatExcel` nhận `manv`; cần lấy danh tính nhân viên từ Claims cho tài khoản nhân viên và chỉ cho phép Admin/Trưởng phòng truy vấn trong phạm vi được cấp.
5. **Gửi khiếu nại:** Action có nguy cơ tin `MaNv` từ dữ liệu form thay vì danh tính đã đăng nhập. Chủ thể gửi phải lấy từ Claims/session xác thực.
6. **Reset mật khẩu:** luồng reset dựa vào mã nhân viên và ngày sinh không đủ an toàn để xác minh danh tính.
7. **Upload minh chứng:** cần kiểm tra phần mở rộng, MIME, dung lượng, nội dung file; tránh tên file trùng/đường dẫn không an toàn. File minh chứng có thể chứa dữ liệu cá nhân, không nên để lộ công khai trong thư mục static nếu không có kiểm soát truy cập.

### 7.2. Ràng buộc và nhất quán dữ liệu

1. **Một ca/ngày chưa được DB bảo đảm:** khóa chính `Phan_Cong` hiện là `(MaNV, MaCa, NgayLamViec)`, vì vậy về mặt cấu trúc vẫn có thể tồn tại nhiều ca khác nhau cho cùng nhân viên/ngày. Cần unique index/constraint trên `(MaNV, NgayLamViec)` sau khi rà soát và xử lý dữ liệu trùng.
2. **Trưởng phòng thuộc đúng phòng ban:** FK `Phong_Ban.TruongPhong` không bảo đảm `NhanVien.MaPB` của người đó bằng `Phong_Ban.MaPB`. Phải kiểm tra trong service/nghiệp vụ và cân nhắc constraint phù hợp nếu thiết kế DB cho phép.
3. **Số lượng nhân viên (`SoLuong`)** ở Phòng Ban/Chức Vụ có nguy cơ lệch nếu lưu số đếm thủ công. Chưa có quyết định xác nhận đây là dữ liệu tính toán hay cột lưu; cần kiểm tra DB và nghiệp vụ trước khi thay đổi.
4. **Chấm công đồng thời:** debounce trong bộ nhớ Camera không ngăn hai tiến trình/thiết bị cùng ghi. Cần transaction và ràng buộc dữ liệu phù hợp ở DB.
5. **Ca qua đêm:** phải thống nhất cách xác định ngày làm việc và khoảng thời gian ca, đặc biệt ca `CA03` kết thúc vào ngày kế tiếp.

### 7.3. Nhận diện khuôn mặt

`FaceService` hiện:
- Dùng Haar Cascade để phát hiện vùng mặt.
- Chọn khuôn mặt có diện tích lớn nhất.
- Chuyển ảnh xám và resize về 32×32.
- Chuẩn hóa 1024 giá trị pixel thành vector float, lưu JSON.
- So sánh bằng sai khác tuyệt đối trung bình để trả phần trăm tương đồng.

Đây là so khớp ảnh thô, không phải face embedding được huấn luyện để nhận dạng danh tính. Kết quả dễ bị ảnh hưởng bởi ánh sáng, góc mặt, khoảng cách và chất lượng camera. Ngưỡng nhận diện phải được đánh giá trên dữ liệu thực tế; không được coi phần trăm hiện tại là xác suất đúng.

### 7.4. Môi trường và chất lượng bàn giao

- Không có SQL script/backup DB đi kèm để xác minh schema thực tế.
- Không có EF Core migrations trong ZIP.
- Không có test tự động.
- Không có project Camera trong ZIP MVC mới nhất.
- Chưa xác nhận `dotnet build`, chạy ứng dụng hoặc kết nối SQL Server thành công trên môi trường triển khai.
- `OnConfiguring` có fallback server name riêng; cần xác nhận để tránh web và Camera trỏ đến hai SQL Server khác nhau.
- Trong mã nguồn có thư mục upload minh chứng. Trước khi đưa repository công khai, phải rà soát và loại bỏ file chứa thông tin cá nhân/thông tin nhân viên thật.

## 8. Quy ước đặt tên và cấu trúc code

### 8.1. Quy ước đang thể hiện trong source

- Namespace gốc: `He_Thong_Cham_Cong`.
- Class và Controller: PascalCase, ví dụ `NhanVienController`, `ChamCongController`, `HeThongChamCongContext`.
- Public property/Action: PascalCase, ví dụ `MaNv`, `HoTen`, `Index`, `Them`.
- Biến local/tham số: camelCase, ví dụ `maNv`, `ngayLamViec`, `model`.
- Controller kết thúc bằng hậu tố `Controller`.
- View đặt theo thư mục Controller và tên Action, ví dụ `Views/NhanVien/Index.cshtml`.
- Entity nằm trong `Models/`; dữ liệu phục vụ form/trình bày nằm trong `ViewModels/`; logic dùng chung nằm trong `Service/`.
- Tên bảng SQL dùng tên tiếng Việt không dấu, có dấu gạch dưới ở các bảng như `Nhan_Vien`, `Phan_Cong`, `Lich_Su_Cham_Cong`.
- Tên property C# thường dùng PascalCase, EF mapping bằng Fluent API khi tên cột/bảng khác convention.

### 8.2. Một số tên Model/ViewModel quan trọng

- `HeThongChamCongContext`
- `NhanVien`, `PhongBan`, `TaiKhoan`, `ChucVu`
- `CaLamViec`, `PhanCong`, `LichSuChamCong`
- `KhieuNai`, `KhuonMat`, `TrangThaiChamCong`
- `CNhanVien`, `CKhuonMat`, `AttendanceStatus`
- `GuiKhieuNaiViewModel`
- `LichSuChamCongThangViewModel`
- `NhatKyChamCongViewModels`
- `TaiKhoanViewModel`
- `ThietLapCaLamViewModel`

> Đây là quy ước quan sát từ mã nguồn hiện có, không phải bộ quy chuẩn đã được áp dụng đồng nhất cho toàn bộ dự án. Khi phát triển tiếp nên thống nhất một cách viết tên và tránh tự ý đổi tên property/column đang được EF map vào CSDL.

## 9. Luồng nghiệp vụ chính

### 9.1. Đăng nhập

```text
Người dùng
  → TaiKhoanController.DangNhap
  → kiểm tra thông tin tài khoản
  → tạo Cookie Claims
  → chuyển đến trang phù hợp
```

Hiện trạng: luồng Cookie Authentication đã cấu hình trong `Program.cs`; logic mật khẩu và role cần nâng cấp như mục Bug tồn đọng.

### 9.2. Quản lý nhân viên/phòng ban (nghiệp vụ đã chốt)

```text
Admin tạo phòng ban
  → Admin thêm nhân viên và gán phòng ban
  → Admin chọn một nhân viên thuộc phòng ban làm trưởng phòng
  → Trưởng phòng đăng nhập
  → hệ thống giới hạn danh sách nhân viên/phân công/chấm công trong phòng ban đó
```

Chuyển nhân viên hoặc thay đổi trưởng phòng chỉ do Admin thực hiện. Phải kiểm tra trưởng phòng thuộc đúng phòng ban và duy trì đúng một trưởng phòng/phòng ban.

### 9.3. Phân công ca

```text
Admin (và quyền được cấp trong tương lai)
  → chọn nhân viên
  → chọn ngày làm việc
  → chọn một trong CA01/CA02/CA03
  → lưu Phan_Cong
```

Quy tắc đã chốt: mỗi nhân viên tối đa một ca/ngày. Cần kiểm tra trùng ở tầng nghiệp vụ và DB.

### 9.4. Chấm công

Luồng nghiệp vụ đã được rà soát ở mức thiết kế/mã Camera trước đây:

```text
Camera nhận hình ảnh
  → phát hiện khuôn mặt
  → trích xuất vector
  → so khớp với vector đã lưu
  → xác định nhân viên
  → kiểm tra phân công ca và trạng thái chấm công
  → ghi nhận giờ vào hoặc giờ ra
  → cập nhật lịch sử chấm công
```

Các điều kiện chống ghi trùng và xử lý nhiều camera cần được bảo đảm bằng dữ liệu/transaction ở DB, không chỉ dựa vào debounce RAM.

### 9.5. Khiếu nại chấm công

```text
Nhân viên gửi lý do + minh chứng
  → tạo Khieu_Nai gắn với lịch sử chấm công
  → người có quyền xem và xử lý
  → duyệt hoặc từ chối
  → lưu trạng thái và người duyệt
```

Danh tính nhân viên gửi khiếu nại phải lấy từ phiên đăng nhập; người duyệt phải có quyền hợp lệ và chỉ được xử lý khiếu nại ở phạm vi cho phép.

## 10. Thứ tự công việc đề xuất cho người tiếp nhận

Các mục dưới đây là backlog dựa trên lỗi/thiếu sót đã xác nhận, không phải tuyên bố đã thực hiện:

1. **Xác minh môi trường và DB:** lấy schema/backup hoặc script SQL từ chủ dự án; đối chiếu bảng, kiểu dữ liệu, FK và dữ liệu hiện tại.
2. **Chốt Model/EF:** kiểm tra gói cập nhật Model Phòng Ban; xác nhận mapping với DB thật; tạo migration hoặc script SQL có kiểm soát.
3. **Hoàn thiện nghiệp vụ phòng ban:** CRUD phòng ban; gán nhân viên; chỉ định trưởng phòng; kiểm tra trưởng phòng thuộc đúng phòng; quy trình chuyển phòng.
4. **Triển khai RBAC:** chuyển role từ `QL`/`NV` sang `Admin`/`TruongPhong`/`NhanVien`; áp dụng `[Authorize]` cho toàn bộ endpoint.
5. **Scope dữ liệu theo phòng ban:** áp dụng ở Controller/service/query, không chỉ lọc giao diện.
6. **Bảo mật tài khoản:** hash mật khẩu, cải thiện reset password, kiểm tra trạng thái tài khoản.
7. **Ràng buộc phân công:** phát hiện dữ liệu trùng rồi tạo unique constraint `(MaNV, NgayLamViec)`.
8. **Cứng hóa chấm công:** transaction, chống ghi trùng nhiều tiến trình, kiểm thử ca qua đêm.
9. **Cứng hóa khiếu nại và upload:** xác thực danh tính, quyền duyệt, kiểm tra file và bảo vệ file minh chứng.
10. **Kiểm thử tích hợp:** build web, chạy với DB test, kiểm thử các vai trò và nghiệp vụ; đưa Camera vào solution/repo bàn giao.
11. **Rà soát dữ liệu cá nhân:** loại bỏ minh chứng và dữ liệu thật khỏi repository công khai.

## 11. Tệp nguồn tham chiếu và giới hạn xác minh

Các tài liệu dùng để lập handover:

- `He Thong Cham Cong.zip`: gói mã nguồn web MVC mới nhất được cung cấp.
- `HeThongChamCong_Web_Dot1_ModelPhongBan.zip`: gói cập nhật Model/EF Phòng Ban.
- `CSDL hệ thống.png`: sơ đồ bảng và quan hệ CSDL.
- `Lap_trinh_Windows(2022).docx`: tài liệu học tập về ASP.NET MVC, EF Core, Database-First, LINQ và Bootstrap; không được dùng làm bằng chứng rằng dự án đã triển khai đủ các nội dung đó.

**Những điều chưa thể xác nhận:**
- Schema SQL Server đang chạy có hoàn toàn khớp sơ đồ PNG và EF Model hay không.
- Dữ liệu thật có vi phạm unique constraint dự kiến hay không.
- Ứng dụng web và Camera có build/chạy thành công trên máy triển khai hay không.
- Camera hiện tại trong máy lập trình viên có trùng với phiên bản từng được rà soát trước đó hay không.
- Các chức năng có được kiểm thử end-to-end hay chưa.

---

**Kết luận bàn giao:** Dự án có nền tảng ASP.NET Core MVC + EF Core SQL Server và các phân hệ nghiệp vụ cốt lõi đã có mã nguồn. Đợt cập nhật gần nhất bổ sung ánh xạ Model Phòng Ban. Các ưu tiên kỹ thuật trước khi coi hệ thống sẵn sàng vận hành là phân quyền theo ba vai trò, giới hạn dữ liệu theo phòng ban, bảo mật mật khẩu, ràng buộc một ca/ngày, chống ghi chấm công trùng và xác minh schema DB thật.
