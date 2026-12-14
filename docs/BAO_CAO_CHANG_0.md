# BÁO CÁO CHẶNG 0 — KIỂM TRA NỀN MÓNG VÀ ĐỐI CHIẾU HIỆN TRẠNG DỰ ÁN

- **Ngày lập:** 14/12/2026
- **Phạm vi:** Chỉ đọc, phân tích, đối chiếu schema DB thật (`docs/schema.md`) với EF Core Model và chạy `dotnet build` thử nghiệm. Chưa chỉnh sửa mã nguồn C#, cấu hình hay dữ liệu DB.

---

## Phần A: Kết quả `dotnet build`

| Dự án | Kết quả | Errors | Warnings | Chi tiết |
|---|---|---:|---:|---|
| Web (`He Thong Cham Cong/He Thong Cham Cong/He Thong Cham Cong.csproj`) | **Thành công** | 0 | 1 | `CS8602` tại `Controllers/PhongBanController.cs` dòng 51: `User.Identity.Name` (có thể null) |
| Camera (`He Thong Cham Cong/Camera/Camera.csproj`) | **Thành công** | 0 | 1 *(kế thừa từ Web)* | Không có lỗi hay cảnh báo riêng trong project `Camera` |

> **Ghi chú phụ:** `He Thong Cham Cong.csproj` hiện có thêm gói NuGet `EPPlus 8.7.3` ngoài danh sách NuGet đã khóa trong `GEMINI.md` / `docs/HANDOVER.md`.

---

## Phần B: Bảng đối chiếu điểm lệch giữa `docs/schema.md` và EF Core Model

Nguồn đối chiếu: `docs/schema.md` vs `Models/HeThongChamCongContext.cs` và các Entity trong `Models/`.

| Bảng / Phạm vi | Trong SQL Server (`docs/schema.md`) | Trong EF Core Model / `DbContext` | Mức độ & Nhận xét |
|---|---|---|---|
| **`Phong_Ban.TenPB`** | `nvarchar(100)`, NOT NULL | `[StringLength(50)]` (`Models/PhongBan.cs:12`) và `HasMaxLength(50)` (`HeThongChamCongContext.cs:229`) | **Lệch độ dài (100 vs 50):** Model chặn nhập >50 ký tự trong khi DB cho 100 ký tự. |
| **`Phong_Ban.TruongPhong` (FK & Unique Index)** | **Không có FK** sang `Nhan_Vien.MaNV`; **không có Unique Filtered Index** | Có quan hệ `HasOne(d => d.TruongPhongNavigation).WithOne().HasForeignKey<PhongBan>(d => d.TruongPhong)` (`HeThongChamCongContext.cs:237-240`), **chưa cấu hình `HasIndex(...).IsUnique().HasFilter(...)`** | **Lệch nghiêm trọng:** DB chưa ép được ràng buộc tham chiếu nhân viên tồn tại và chưa chặn 1 nhân viên làm trưởng nhiều phòng ban (khác với mô tả cũ trong `docs/HANDOVER.md`). |
| **`Phong_Ban.Soluong`** | Tên cột `Soluong` (`l` thường) | `HasColumnName("SoLuong")` | **Lệch nhẹ hoa/thường** (SQL Server mặc định CI nên chạy được, nhưng nên đồng nhất). Ngoài ra cột lưu số đếm dễ lệch với `COUNT(*)`. |
| **`Nhan_Vien.MaPB` (FK & Nullable)** | `varchar(5)`, **NULL**, **không có FK** sang `Phong_Ban.MaPB` | `string? MaPb`, có cấu hình FK `HasOne(d => d.MaPbNavigation).WithMany(p => p.NhanViens)` (`HeThongChamCongContext.cs:212-215`) | **Lệch FK:** DB chưa có constraint FK thật; cột đang cho phép `NULL` (cần kiểm soát theo luật nghiệp vụ "mỗi nhân viên thuộc đúng 1 phòng ban"). |
| **`Tai_Khoan` (`VaiTro`, `MatKhau`, `MaCV`)** | Chỉ có `MaNV`, `MatKhau` (`varchar(20)`), `MaCV` (`varchar(5)` NULL, FK tên `FK_Tai_Khoan_Nhan_Vien` -> `Chuc_Vu`), `TrangThai`. **Chưa có cột `VaiTro`.** | `Models/TaiKhoan.cs` khớp DB (chưa có `VaiTro`, `MatKhau` max 20). `TaiKhoanController.cs:63` và `Program.cs:32` đang dùng trực tiếp `MaCv` (`QL`, `TP`, `NV`) làm `ClaimTypes.Role`. | **Thiếu nền tảng RBAC & bảo mật:** Chưa tách `VaiTro` khỏi `ChucVu`; `MatKhau` `varchar(20)` không đủ chứa hash của `PasswordHasher` (cần `nvarchar(255)`/`varchar(255)`). Có typo `"Vui lonh nhap mat khau"` ở `TaiKhoan.cs:12`. |
| **`Khuon_Mat.MaNV` (FK)** | **Không có FK** sang `Nhan_Vien.MaNV` | Khai báo `FK_Vector_Khuon_Mat_Nhan_Vien` (`HeThongChamCongContext.cs:154-157`) | **Lệch FK:** EF định nghĩa FK nhưng DB thật chưa tạo constraint. |
| **`Phan_Cong`** | PK ghép `(Manv, MaCa, NgayLamViec)` + Unique Index **`UX_Phan_Cong_Manv_NgayLamViec` `(Manv, NgayLamViec)`** | **Khớp hoàn toàn** trong `HeThongChamCongContext.cs:243-269` | **Đạt yêu cầu 1 ca/ngày ở mức DB** (đã cập nhật so với mô tả cũ trong `docs/HANDOVER.md`). Lưu ý cột `Manv` viết thường (`nv`) khác `MaNV` ở bảng khác. |
| **`Lich_Su_Cham_Cong`** | PK ghép `(MaNV, NgayLamViec)`, FK ghép `(MaNV, MaCa, NgayLamViec)` -> `Phan_Cong`, `SoGioLam` `decimal(5,1)` | **Khớp hoàn toàn** về cột, kiểu, PK, FK (`HeThongChamCongContext.cs:160-186`) | **Khớp.** (Lưu ý nhỏ: EF map quan hệ sang `PhanCong` dạng `WithMany`, dù với PK + UX hiện tại quan hệ thực tế là 1–0..1). |
| **`Ca_Lam_Viec`, `Chuc_Vu`, `TrangThaiChamCong`, `Khieu_Nai`, `DonNghiPhep`** | Khớp kiểu, độ dài, nullable, PK và FK | Khớp hoàn toàn với EF Model | **Khớp.** Lưu ý: `DonNghiPhep` là bảng mới có trong cả DB và code (chưa có trong `docs/HANDOVER.md`), dùng `TrangThai` kiểu `bigint` (`long?`). `sysdiagrams` là bảng hệ thống SSMS (không cần map). |

---

## Phần C: Hiện trạng Connection String, Project Camera và File cần dọn

### 1. Connection String
- `appsettings.json` (dòng 3):
  `Server=.;Database=HeThongChamCong;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true`
- `HeThongChamCongContext.OnConfiguring()` (dòng 44): **Không còn** fallback server cũ `DESKTOP-A89VCHM`; đã cập nhật thành `Server=.;Database=HeThongChamCong;...` khớp với `appsettings.json`.
- Đã quét toàn bộ mã nguồn: không còn vết `DESKTOP-A89VCHM`.

### 2. Cấu trúc Solution & Project Camera WinForms
- Solution `He Thong Cham Cong/He Thong Cham Cong.slnx` chứa đủ **2 project**:
  - Web: `He Thong Cham Cong/He Thong Cham Cong/He Thong Cham Cong.csproj` (`net9.0`).
  - Camera WinForms: `He Thong Cham Cong/Camera/Camera.csproj` (`net9.0-windows`, tham chiếu trực tiếp project Web).
- **Cách Camera kết nối DB:** `Camera` không có file cấu hình `appsettings.json` riêng; `Camera/Form1.cs` (dòng 58 và 197) khởi tạo `new HeThongChamCongContext()` không tham số → phụ thuộc hoàn toàn vào chuỗi cứng trong `OnConfiguring()`. File `Camera/Camera.cs` hiện rỗng (0 byte).

### 3. File nhạy cảm / File upload / Rác cần dọn khỏi Git
- **Đang bị track trong Git (cần gỡ khỏi Git ngay):**
  - `He Thong Cham Cong/He Thong Cham Cong/wwwroot/uploads/khieu-nai/KN_NV001_2026-12-03_be4b.jpg` (23.8 KB).
- **Đang nằm trong workspace (untracked, cần ignore để tránh commit nhầm):**
  - `He Thong Cham Cong/He Thong Cham Cong/App_Data/uploads/khieu-nai/KN_NV003_2026-12-12_afa71c1331784eefb968804df81c4ef0.jpg` (322 KB).
  - `He Thong Cham Cong/He Thong Cham Cong/App_Data/uploads/khieu-nai/KN_NV005_2026-12-11_d6b6844157a6495ba52b790faec1cc6a.jpg` (23.8 KB).
  - `He Thong Cham Cong/He Thong Cham Cong/He Thong Cham Cong.zip` (2.07 MB — bản nén backup nằm lẫn trong thư mục project Web).
- **Thư mục `.vs/`, `bin/`, `obj/` đang bị track từ trước** trong Git dù đã khai báo trong `.gitignore`.
- **Điểm tốt đã có:** `Program.cs` (dòng 50–60) đã có middleware chặn truy cập trực tiếp `/uploads/khieu-nai` (trả `404 NotFound`).

---

## Phần D: Đề xuất danh sách đầu việc chốt dứt điểm Chặng 0 trước khi sang Chặng 1 (CRUD Phòng Ban)

1. **Dọn vệ sinh Git & bảo vệ file upload:**
   - Bổ sung `**/wwwroot/uploads/`, `**/App_Data/uploads/`, `*.zip` (và `.vscode/` nếu không dùng chung) vào `.gitignore`.
   - Gỡ theo dõi (`git rm --cached`) khỏi Git đối với `wwwroot/uploads/khieu-nai/KN_NV001_2026-12-03_be4b.jpg`, cùng các thư mục `He Thong Cham Cong/.vs/`, `bin/`, `obj/` đang bị track; xóa file backup `He Thong Cham Cong.zip` khỏi thư mục project Web.

2. **Đồng bộ hóa Schema DB thật & EF Core Model (liên quan trực tiếp Chặng 1):**
   - Thống nhất độ dài `Phong_Ban.TenPB` thành `100` ở cả `Models/PhongBan.cs` và `HeThongChamCongContext.cs` (khớp `nvarchar(100)` trong DB).
   - Chuẩn bị script SQL kiểm tra dữ liệu hiện có và bổ sung các ràng buộc còn thiếu ở SQL Server (chỉ chạy khi được duyệt):
     - FK `Nhan_Vien.MaPB` → `Phong_Ban.MaPB` (`ON DELETE NO ACTION`).
     - FK `Phong_Ban.TruongPhong` → `Nhan_Vien.MaNV` (`ON DELETE NO ACTION`).
     - Unique Filtered Index `UX_Phong_Ban_TruongPhong` trên `Phong_Ban(TruongPhong) WHERE TruongPhong IS NOT NULL` (và khai báo tương ứng trong `HeThongChamCongContext`).
     - FK `Khuon_Mat.MaNV` → `Nhan_Vien.MaNV` (nếu dữ liệu sạch).
   - Xử lý cảnh báo `CS8602` ở `Controllers/PhongBanController.cs` dòng 51 (lưu ý: `PhongBanController.cs` và `Views/PhongBan/` hiện đã có sẵn trong workspace nhưng đang dùng role cũ `QL`/`TP`, cần rà soát kỹ ở Chặng 1).

3. **Chốt kế hoạch thay đổi DB cho RBAC & Mật khẩu (chuẩn bị cho chặng RBAC/Bảo mật):**
   - Xác nhận việc mở rộng `Tai_Khoan.MatKhau` lên `nvarchar(255)` và thêm cột `Tai_Khoan.VaiTro` (`varchar(20)` nhận giá trị `Admin` / `TruongPhong` / `NhanVien`) để tách khỏi `MaCV` (`Chuc_Vu`).

4. **Thống nhất cấu hình kết nối cho `Camera`:**
   - Đọc chuỗi kết nối từ file cấu hình (hoặc `appsettings.json` chia sẻ / biến môi trường) thay vì chỉ phụ thuộc `OnConfiguring()` cứng; đồng thời kiểm tra lại gói `EPPlus 8.7.3` xem có thực sự được dùng hay không.
