# Quy tắc làm việc cho Agent (GEMINI.md)

## 1. Tài liệu bắt buộc đọc trước khi chỉnh sửa DB hoặc Model
- **LUÔN đọc** [docs/schema.md](docs/schema.md) và [docs/HANDOVER.md](docs/HANDOVER.md) trước khi:
  - Tạo hoặc chỉnh sửa bất kỳ Entity / Model C# nào (`Models/`).
  - Chỉnh sửa `HeThongChamCongContext` (`DbContext`) hoặc Fluent API / Data Annotations.
  - Viết truy vấn SQL, migration, script DB, hoặc thay đổi logic liên quan đến bảng/cột/khóa ngoại.
- Xem `docs/schema.md` là nguồn sự thật (source of truth) về cấu trúc bảng, cột, kiểu dữ liệu, nullable, khóa chính, khóa ngoại và unique index hiện có trong SQL Server (`HeThongChamCong`).

## 2. An toàn cơ sở dữ liệu & Cấu hình
- **Không tự ý thêm, sửa, xóa** dữ liệu hoặc cấu trúc bảng trong SQL Server nếu chưa được người dùng yêu cầu rõ ràng.
- Khi cần kiểm tra DB, chỉ sử dụng kết nối **chỉ đọc** (`ApplicationIntent=ReadOnly`) và câu lệnh `SELECT` metadata.
- Không đưa mật khẩu, chuỗi kết nối thật có thông tin nhạy cảm hoặc cấu hình cứng theo máy cá nhân vào Git; tuân thủ cấu hình qua `appsettings.json` / User Secrets / biến môi trường.

## 3. Phạm vi & Quy trình thay đổi mã nguồn
- Dự án gồm ứng dụng Web (`ASP.NET Core MVC`, `.NET 9.0`) và thành phần `Camera` (`WinForms`).
- Trước khi sửa code, kiểm tra các điểm khác biệt hoặc tồn đọng đã ghi nhận trong `docs/HANDOVER.md`.
- Không tạo hoặc commit các thư mục build/output tạm (`.vs/`, `bin/`, `obj/`, `.audit-*`, `.review-*`, `.build-check/`).
- Sau khi hoàn tất thay đổi mã nguồn, chạy `dotnet build` (và test nếu có) để xác minh trước khi báo cáo kết quả; chỉ báo cáo những gì đã trực tiếp kiểm chứng.
## 4. Ràng buộc kỹ thuật & Thư viện đã khóa
- Giữ nguyên phiên bản các gói NuGet đang dùng: `EF Core 9.0.0`, `ClosedXML 0.105.1`, `Emgu.CV 4.10.0.5680`, `Emgu.CV.Bitmap 4.10.0.5680`, `Emgu.CV.runtime.windows 4.10.0.5680`, `System.Drawing.Common 9.0.0`.
- **CẤM** tự ý nâng/hạ cấp gói NuGet (đặc biệt là `Emgu.CV`) hoặc viết lại `FaceService` sang công nghệ/thư viện khác khi chưa có yêu cầu trực tiếp.
- Giữ nguyên `<Nullable>enable</Nullable>`, `<ImplicitUsings>enable</ImplicitUsings>` và namespace gốc `He_Thong_Cham_Cong`.
- Trước khi chỉnh sửa từ **3 file trở lên**, luôn trình bày kế hoạch ngắn gọn (file nào sửa, thay đổi gì) để người dùng duyệt trước.

## 5. Luật nghiệp vụ & Bảo mật bắt buộc
- **Phân quyền (RBAC):** Tách biệt `ChucVu` (chức danh) và `VaiTro` (`Admin`, `TruongPhong`, `NhanVien`). Không dùng role cũ `QL`, `NV` cho tính năng mới.
- **Phòng ban:**
  - Mỗi nhân viên thuộc đúng 1 phòng ban tại 1 thời điểm.
  - Mỗi phòng ban có đúng 1 `TruongPhong`, và người đó bắt buộc thuộc chính phòng ban đó (`NhanVien.MaPB == PhongBan.MaPB`).
  - `TruongPhong` chỉ xem/quản lý dữ liệu nhân viên, phân công, chấm công và khiếu nại thuộc phòng ban mình (lọc ở Backend/Query, không chỉ ẩn ở View).
  - Chỉ `Admin` được chuyển phòng ban hoặc bổ nhiệm/thu hồi `TruongPhong`.
- **Ca làm việc:** `CA01` (06:00–14:00), `CA02` (14:00–22:00), `CA03` (22:00–06:00 ngày hôm sau). Tối đa 1 ca/nhân viên/ngày.
- **Bảo mật:**
  - Mọi Controller/Action (trừ Đăng nhập) phải gắn `[Authorize]` rõ ràng.
  - Không tin `MaNv` từ URL/Form đối với tài khoản nhân viên thường; luôn lấy danh tính từ `User.Claims`.
  - Mật khẩu phải lưu dạng hash (`PasswordHasher`), không lưu plaintext.
  - File minh chứng khiếu nại phải kiểm tra định dạng, dung lượng và không để truy cập công khai không kiểm soát.