# CHƯƠNG 2: THIẾT KẾ CƠ SỞ DỮ LIỆU VÀ GIAO DIỆN HỆ THỐNG

> **Phạm vi tài liệu:** Tài liệu này đặc tả chính xác cấu trúc 11 bảng nghiệp vụ trong cơ sở dữ liệu `HeThongChamCong` (theo [docs/schema.md](file:///d:/workspace/Do%20An/H-th-ng-ch-m-c-ng-t-ng/docs/schema.md) và [HeThongChamCongContext.cs](file:///d:/workspace/Do%20An/H-th-ng-ch-m-c-ng-t-ng/He%20Thong%20Cham%20Cong/He%20Thong%20Cham%20Cong/Models/HeThongChamCongContext.cs)) cùng danh mục các màn hình giao diện thực tế trong `Views/` và `Camera/Form1.cs` phục vụ việc chụp ảnh minh họa cho báo cáo đồ án.

---

## PHẦN 1. CƠ SỞ DỮ LIỆU

### 1.1. Đặc tả chi tiết 11 bảng nghiệp vụ

#### 1. Bảng `Ca_Lam_Viec` (Danh mục ca làm việc)

| Tên thuộc tính | Kiểu dữ liệu | Khóa (PK/FK) | Cho phép NULL | Ý nghĩa & Ràng buộc |
|---|---|---|---|---|
| `MaCa` | `varchar(5)` | **PK** | Không | Mã định danh duy nhất của ca làm việc (ví dụ: `CA01`, `CA02`, `CA03`). |
| `GioBatDau` | `time(5)` | | Không | Thời điểm bắt đầu ca làm việc trong ngày. |
| `GioKetThuc` | `time(5)` | | Không | Thời điểm kết thúc ca làm việc (nếu nhỏ hơn hoặc bằng `GioBatDau` được hiểu là ca qua đêm sang ngày hôm sau). |

#### 2. Bảng `Chuc_Vu` (Danh mục chức vụ / vai trò tài khoản)

| Tên thuộc tính | Kiểu dữ liệu | Khóa (PK/FK) | Cho phép NULL | Ý nghĩa & Ràng buộc |
|---|---|---|---|---|
| `MaCV` | `varchar(5)` | **PK** | Không | Mã chức vụ/vai trò (`QL`: Quản lý, `TP`: Trưởng phòng, `NV`: Nhân viên). |
| `ChucVu` | `nvarchar(50)` | | Không | Tên hiển thị của chức vụ. |
| `Soluong` | `int` | | Có | Số lượng tài khoản hiện đang giữ chức vụ tương ứng. |

#### 3. Bảng `Phong_Ban` (Danh mục phòng ban)

| Tên thuộc tính | Kiểu dữ liệu | Khóa (PK/FK) | Cho phép NULL | Ý nghĩa & Ràng buộc |
|---|---|---|---|---|
| `MaPB` | `varchar(5)` | **PK** | Không | Mã định danh duy nhất của phòng ban. |
| `TenPB` | `nvarchar(100)` | | Không | Tên phòng ban. |
| `MoTa` | `nvarchar(255)` | | Có | Mô tả chức năng, nhiệm vụ của phòng ban. |
| `TruongPhong` | `varchar(5)` | **FK** | Có | Mã nhân viên giữ chức Trưởng phòng; tham chiếu `Nhan_Vien(MaNV)`. Ràng buộc Unique Filtered Index `UX_Phong_Ban_TruongPhong` (`WHERE TruongPhong IS NOT NULL`) đảm bảo một nhân viên không đứng đầu nhiều phòng ban. |
| `Soluong` | `int` | | Có | Sĩ số nhân viên hiện tại thuộc phòng ban. |

#### 4. Bảng `Nhan_Vien` (Hồ sơ nhân viên)

| Tên thuộc tính | Kiểu dữ liệu | Khóa (PK/FK) | Cho phép NULL | Ý nghĩa & Ràng buộc |
|---|---|---|---|---|
| `MaNV` | `varchar(5)` | **PK** | Không | Mã định danh duy nhất của nhân viên. |
| `HoTen` | `nvarchar(50)` | | Không | Họ và tên đầy đủ của nhân viên. |
| `NgaySinh` | `datetime` | | Không | Ngày tháng năm sinh; được dùng kết hợp với `MaNV` để sinh mật khẩu mặc định `{MaNV}{ddMMyyyy}`. |
| `Email` | `nvarchar(50)` | | Không | Địa chỉ thư điện tử liên hệ. |
| `DiaChi` | `nvarchar(70)` | | Có | Địa chỉ cư trú của nhân viên. |
| `SDT` | `varchar(10)` | | Không | Số điện thoại liên hệ (tối đa 10 ký tự). |
| `GioiTinh` | `nvarchar(5)` | | Có | Giới tính (`Nam`, `Nữ`). |
| `MaPB` | `varchar(5)` | **FK** | Có | Mã phòng ban mà nhân viên trực thuộc; tham chiếu `Phong_Ban(MaPB)`. |

#### 5. Bảng `Tai_Khoan` (Tài khoản đăng nhập hệ thống)

| Tên thuộc tính | Kiểu dữ liệu | Khóa (PK/FK) | Cho phép NULL | Ý nghĩa & Ràng buộc |
|---|---|---|---|---|
| `MaNV` | `varchar(5)` | **PK, FK** | Không | Tên đăng nhập đồng thời là mã nhân viên; tham chiếu 1–1 tới `Nhan_Vien(MaNV)` (`FK_Tai_Khoan_Nhan_Vien1`). |
| `MatKhau` | `varchar(20)` | | Không | Mật khẩu đăng nhập của tài khoản. |
| `MaCV` | `varchar(5)` | **FK** | Có | Mã vai trò/chức vụ của tài khoản (`QL`, `TP`, `NV`); tham chiếu `Chuc_Vu(MaCV)` (`FK_Tai_Khoan_Nhan_Vien`). |
| `TrangThai` | `int` | | Có | Trạng thái hoạt động của tài khoản (`1`: Đang hoạt động; `0`: Ngừng hoạt động / Bị khóa). |

#### 6. Bảng `Khuon_Mat` (Dữ liệu vector khuôn mặt)

| Tên thuộc tính | Kiểu dữ liệu | Khóa (PK/FK) | Cho phép NULL | Ý nghĩa & Ràng buộc |
|---|---|---|---|---|
| `MaVector` | `int` | **PK** | Không | Mã định danh tự tăng (`IDENTITY`) của mẫu vector khuôn mặt. |
| `MaNV` | `varchar(5)` | **FK** | Không | Mã nhân viên sở hữu mẫu khuôn mặt; tham chiếu `Nhan_Vien(MaNV)` (`FK_Vector_Khuon_Mat_Nhan_Vien`). |
| `Vector` | `nvarchar(MAX)` | | Không | Chuỗi JSON lưu mảng 1024 số thực (`float[1024]`) biểu diễn đặc trưng ảnh khuôn mặt chuẩn hóa 32×32. |
| `NgayTao` | `datetime` | | Không | Thời điểm trích xuất và lưu trữ mẫu khuôn mặt. |

#### 7. Bảng `Phan_Cong` (Lịch phân công ca làm việc)

| Tên thuộc tính | Kiểu dữ liệu | Khóa (PK/FK) | Cho phép NULL | Ý nghĩa & Ràng buộc |
|---|---|---|---|---|
| `Manv` | `varchar(5)` | **PK, FK** | Không | Mã nhân viên được phân công; tham chiếu `Nhan_Vien(MaNV)` (`FK_Phan_Cong_Ca_Nhan_Vien`). |
| `MaCa` | `varchar(5)` | **PK, FK** | Không | Mã ca làm việc; tham chiếu `Ca_Lam_Viec(MaCa)` (`FK_PhanCong_CaLamViec`). |
| `NgayLamViec` | `date` | **PK** | Không | Ngày làm việc được phân công. Khóa chính ghép `(Manv, MaCa, NgayLamViec)` kèm Unique Index `UX_Phan_Cong_Manv_NgayLamViec` trên `(Manv, NgayLamViec)` đảm bảo mỗi nhân viên chỉ làm tối đa 1 ca/ngày. |

#### 8. Bảng `TrangThaiChamCong` (Danh mục trạng thái chấm công)

| Tên thuộc tính | Kiểu dữ liệu | Khóa (PK/FK) | Cho phép NULL | Ý nghĩa & Ràng buộc |
|---|---|---|---|---|
| `MaTrangThai` | `int` | **PK** | Không | Mã số trạng thái (`1`: Đúng giờ, `2`: Đi muộn, `3`: Về sớm, `4`: Nghỉ phép, `5`: Đi muộn và về sớm). |
| `TrangThai` | `nvarchar(50)` | | Không | Tên mô tả trạng thái chấm công tương ứng. |

#### 9. Bảng `Lich_Su_Cham_Cong` (Nhật ký chấm công hàng ngày)

| Tên thuộc tính | Kiểu dữ liệu | Khóa (PK/FK) | Cho phép NULL | Ý nghĩa & Ràng buộc |
|---|---|---|---|---|
| `MaNV` | `varchar(5)` | **PK, FK** | Không | Mã nhân viên chấm công; cùng `MaCa` và `NgayLamViec` tham chiếu `Phan_Cong(Manv, MaCa, NgayLamViec)` (`FK_Lich_Su_Cham_Cong_Phan_Cong_Ca`). |
| `NgayLamViec` | `date` | **PK, FK** | Không | Ngày làm việc của bản ghi chấm công (cùng `MaNV` tạo khóa chính ghép). |
| `ThoiGianVaoThucTe` | `datetime` | | Có | Thời điểm chấm vào thực tế (để `NULL` nếu là bản ghi nghỉ phép). |
| `ThoiGianRaThucTe` | `datetime` | | Có | Thời điểm chấm ra thực tế (để `NULL` khi chưa chấm ra hoặc nghỉ phép). |
| `SoGioLam` | `decimal(5,1)` | | Có | Tổng số giờ làm việc thực tế, được làm tròn lên theo bội số `0.5` giờ. |
| `MaCa` | `varchar(5)` | **FK** | Không | Mã ca làm việc tương ứng với lịch phân công. |
| `GhiChu` | `nvarchar(255)` | | Có | Ghi chú nguồn chấm công (`"Chấm công tự động"`, `"chấm công thủ công"`, `"Nghỉ phép theo đơn ..."` hoặc vết duyệt khiếu nại). |
| `TrangThai` | `int` | **FK** | Có | Mã trạng thái chuyên cần; tham chiếu `TrangThaiChamCong(MaTrangThai)` (`FK_Lich_Su_Cham_Cong_TrangThaiChamCong`). |

#### 10. Bảng `Khieu_Nai` (Đơn khiếu nại chấm công)

| Tên thuộc tính | Kiểu dữ liệu | Khóa (PK/FK) | Cho phép NULL | Ý nghĩa & Ràng buộc |
|---|---|---|---|---|
| `Makn` | `int` | **PK** | Không | Mã khiếu nại tự tăng (`IDENTITY`). |
| `Manv` | `varchar(5)` | **FK** | Không | Mã nhân viên gửi khiếu nại; tham chiếu `Nhan_Vien(MaNV)` và cùng `NgayLamViec` tham chiếu `Lich_Su_Cham_Cong(MaNV, NgayLamViec)`. |
| `NgayLamViec` | `date` | **FK** | Không | Ngày làm việc phát sinh khiếu nại. |
| `Maca` | `varchar(5)` | | Không | Mã ca làm việc của ngày bị khiếu nại. |
| `LyDo` | `nvarchar(MAX)` | | Không | Nội dung lý do giải trình khiếu nại của nhân viên. |
| `MinhChung` | `nvarchar(255)` | | Có | Tên tệp minh chứng lưu trữ nội bộ (tiền tố `private:` trỏ tới thư mục `App_Data/uploads/khieu-nai`). |
| `TrangThaiDuyet` | `bit` | | Có | Kết quả xử lý (`NULL`: Chờ duyệt; `1`/`true`: Chấp nhận; `0`/`false`: Từ chối). |
| `NguoiDuyet` | `varchar(5)` | **FK** | Có | Mã nhân viên cấp quản lý thực hiện duyệt; tham chiếu `Nhan_Vien(MaNV)` (`FK_Khieu_Nai_Nhan_Vien1`). |

#### 11. Bảng `DonNghiPhep` (Đơn xin nghỉ phép)

| Tên thuộc tính | Kiểu dữ liệu | Khóa (PK/FK) | Cho phép NULL | Ý nghĩa & Ràng buộc |
|---|---|---|---|---|
| `MaDonNghi` | `varchar(5)` | **PK** | Không | Mã đơn nghỉ phép gồm 5 chữ số tăng dần (ví dụ: `00001`). |
| `MaNV` | `varchar(5)` | **FK** | Không | Mã nhân viên gửi đơn; tham chiếu `Nhan_Vien(MaNV)` (`FK_DonNghiPhep_Nhan_Vien1`). |
| `NgayBatDau` | `date` | | Không | Ngày bắt đầu nghỉ phép. |
| `NgayKetThuc` | `date` | | Không | Ngày kết thúc nghỉ phép (`NgayKetThuc >= NgayBatDau`). |
| `LyDo` | `nvarchar(255)` | | Không | Lý do xin nghỉ phép. |
| `TrangThai` | `bigint` | | Có | Trạng thái duyệt (`0` hoặc `NULL`: Chờ duyệt; `1`: Đã duyệt; `2`: Từ chối). |
| `NguoiDuyet` | `varchar(5)` | **FK** | Có | Mã người duyệt đơn; tham chiếu `Nhan_Vien(MaNV)` (`FK_DonNghiPhep_Nhan_Vien`). |
| `NgayGui` | `date` | | Không | Ngày nhân viên gửi đơn lên hệ thống. |

---

### 1.2. Quan hệ giữa các bảng và ý nghĩa các Unique Index

#### Danh sách quan hệ (1–1 và 1–n)

- **Quan hệ 1 – 1:**
  - `Nhan_Vien (1) — (1) Tai_Khoan`: Mỗi nhân viên sở hữu duy nhất một tài khoản đăng nhập có khóa chính `MaNV` trùng với mã nhân viên.
  - `Phong_Ban (1) — (0..1) Nhan_Vien` *(vai trò Trưởng phòng)*: Một phòng ban có tối đa một `TruongPhong` tham chiếu tới `Nhan_Vien(MaNV)`, và một nhân viên chỉ có thể làm Trưởng phòng của tối đa một phòng ban.
- **Quan hệ 1 – n:**
  - `Phong_Ban (1) — (n) Nhan_Vien`: Một phòng ban quản lý nhiều nhân viên qua `Nhan_Vien.MaPB`.
  - `Chuc_Vu (1) — (n) Tai_Khoan`: Một chức vụ/vai trò (`QL`, `TP`, `NV`) áp dụng cho nhiều tài khoản qua `Tai_Khoan.MaCV`.
  - `Nhan_Vien (1) — (n) Khuon_Mat`: Một nhân viên có thể lưu nhiều mẫu vector khuôn mặt để tăng độ chính xác nhận diện.
  - `Nhan_Vien (1) — (n) Phan_Cong`: Một nhân viên được phân công làm việc nhiều ngày khác nhau.
  - `Ca_Lam_Viec (1) — (n) Phan_Cong`: Một ca làm việc (`CA01`, `CA02`, `CA03`) được áp dụng cho nhiều lượt phân công.
  - `Phan_Cong (1) — (n) Lich_Su_Cham_Cong`: Bản ghi chấm công bắt buộc phải gắn với một lịch phân công hợp lệ qua khóa ngoại ghép `(MaNV, MaCa, NgayLamViec)`.
  - `TrangThaiChamCong (1) — (n) Lich_Su_Cham_Cong`: Một trạng thái chuyên cần được gán cho nhiều bản ghi lịch sử chấm công.
  - `Lich_Su_Cham_Cong (1) — (n) Khieu_Nai`: Một bản ghi chấm công `(MaNV, NgayLamViec)` có thể phát sinh khiếu nại.
  - `Nhan_Vien (1) — (n) Khieu_Nai` *(2 nhánh)*: Nhân viên gửi khiếu nại (`Manv`) và nhân viên duyệt khiếu nại (`NguoiDuyet`).
  - `Nhan_Vien (1) — (n) DonNghiPhep` *(2 nhánh)*: Nhân viên gửi đơn (`MaNV`) và nhân viên duyệt đơn (`NguoiDuyet`).

#### Ý nghĩa các ràng buộc Unique Index

1. **`UX_Phan_Cong_Manv_NgayLamViec` trên `Phan_Cong(Manv, NgayLamViec)`:**
   - Khóa chính hiện tại của bảng `Phan_Cong` là `(Manv, MaCa, NgayLamViec)`, về mặt cấu trúc cho phép cùng một nhân viên có nhiều ca khác nhau trong cùng một ngày. Unique Index này khóa cứng nghiệp vụ **mỗi nhân viên chỉ được phân công tối đa 1 ca làm việc trong 1 ngày**, ngăn chặn trùng lịch ngay ở tầng cơ sở dữ liệu.
2. **`UX_Phong_Ban_TruongPhong` trên `Phong_Ban(TruongPhong) WHERE [TruongPhong] IS NOT NULL`:**
   - Đảm bảo ở mức cơ sở dữ liệu rằng **một nhân viên không thể đồng thời làm Trưởng phòng của nhiều hơn một phòng ban**, trong khi vẫn cho phép nhiều phòng ban mới khởi tạo tạm thời có giá trị `TruongPhong = NULL` trước khi bổ nhiệm.

---

## PHẦN 2. DANH SÁCH & MÔ TẢ GIAO DIỆN CHỤP ẢNH BÁO CÁO

### 2.1. Nhóm giao diện Dùng chung (`QL`, `TP`, `NV`)

1. **Màn hình Đăng nhập**
   - **Đường dẫn URL:** `/TaiKhoan/DangNhap`
   - **Tài khoản truy cập:** Mọi người dùng chưa đăng nhập (`[AllowAnonymous]`).
   - **Mô tả:** Giao diện xác thực người dùng khi truy cập vào hệ thống Web. Người dùng nhập Mã nhân viên và Mật khẩu vào biểu mẫu, nhấn nút *Đăng nhập* để hệ thống kiểm tra thông tin tài khoản, trạng thái hoạt động và cấp Cookie phiên làm việc theo đúng vai trò.

2. **Màn hình Đổi mật khẩu cá nhân**
   - **Đường dẫn URL:** `/TaiKhoan/FormReset`
   - **Tài khoản truy cập:** `QL`, `TP`, `NV`.
   - **Mô tả:** Cho phép người dùng đang đăng nhập tự thay đổi mật khẩu cá nhân. Giao diện hiển thị mã nhân viên hiện tại cùng các ô nhập *Mật khẩu hiện tại*, *Mật khẩu mới*, *Xác nhận mật khẩu mới* và nút *Xác nhận đổi mật khẩu* để cập nhật và đăng xuất về trang đăng nhập.

3. **Màn hình Lịch sử chấm công cá nhân & Xuất Excel**
   - **Đường dẫn URL:** `/LichSuChamCongCaNhan/Index`
   - **Tài khoản truy cập:** `QL`, `TP`, `NV` (`QL` chọn được mọi nhân viên; `TP` chọn được nhân viên cùng phòng; `NV` chỉ xem của bản thân).
   - **Mô tả:** Trang tổng hợp công theo tháng/năm của nhân viên, hiển thị 4 thẻ thống kê (*Tổng số ngày công*, *Số lần đi muộn*, *Số lần về sớm*, *Tổng số giờ làm*) cùng bảng chi tiết từng ngày làm việc. Giao diện tích hợp bộ lọc tháng/năm, nút *Xuất Excel* và nút *Khiếu nại* (đối với `NV`/`TP`) trên từng dòng dữ liệu.

4. **Màn hình Chi tiết hồ sơ nhân viên**
   - **Đường dẫn URL:** `/NhanVien/ChiTiet?manv={MaNV}`
   - **Tài khoản truy cập:** `QL` (xem mọi nhân viên), `TP` & `NV` (chỉ xem được `manv` của chính mình).
   - **Mô tả:** Hiển thị đầy đủ thông tin hồ sơ của một nhân viên gồm mã nhân viên, họ tên, ngày sinh, giới tính, email, số điện thoại, địa chỉ và tên phòng ban trực thuộc. Từ màn hình này người dùng có thể nhấn nút chuyển sang trang cập nhật thông tin cá nhân.

5. **Màn hình Cập nhật thông tin nhân viên**
   - **Đường dẫn URL:** `/NhanVien/FormCapNhat` (hoặc `/NhanVien/FormCapNhat?id={MaNV}` với `QL`)
   - **Tài khoản truy cập:** `QL` (sửa mọi nhân viên và đổi phòng ban), `TP` & `NV` (chỉ sửa thông tin liên hệ cá nhân, bị khóa trường phòng ban).
   - **Mô tả:** Biểu mẫu cho phép chỉnh sửa các thông tin cá nhân như họ tên, ngày sinh, giới tính, email, số điện thoại và địa chỉ. Khi đăng nhập bằng tài khoản `QL`, giao diện hiển thị thêm danh sách chọn *Phòng ban* để điều chuyển đơn vị công tác, kèm nút *Lưu cập nhật*.

---

### 2.2. Nhóm giao diện dành cho Quản lý (`QL`)

6. **Màn hình Danh sách Phòng ban**
   - **Đường dẫn URL:** `/PhongBan/Index`
   - **Tài khoản truy cập:** `QL` (toàn hệ thống), `TP` (chỉ hiển thị phòng ban mình đứng đầu).
   - **Mô tả:** Hiển thị bảng danh sách các phòng ban gồm mã phòng, tên phòng, mô tả, trưởng phòng đương nhiệm và sĩ số nhân viên. Với vai trò `QL`, giao diện cung cấp nút *Thêm phòng ban* cùng các nút thao tác *Chi tiết*, *Sửa* và *Xóa* trên từng dòng.

7. **Màn hình Thêm Phòng ban mới**
   - **Đường dẫn URL:** `/PhongBan/Them`
   - **Tài khoản truy cập:** Chỉ `QL`.
   - **Mô tả:** Biểu mẫu khởi tạo phòng ban mới với các trường nhập *Mã phòng ban*, *Tên phòng ban* và *Mô tả*. Sau khi nhấn *Lưu*, phòng ban mới được tạo với sĩ số bằng 0 và chưa có trưởng phòng để chờ gán nhân sự.

8. **Màn hình Sửa Phòng ban & Bổ nhiệm Trưởng phòng**
   - **Đường dẫn URL:** `/PhongBan/Sua/{MaPB}`
   - **Tài khoản truy cập:** Chỉ `QL`.
   - **Mô tả:** Cho phép `QL` cập nhật tên, mô tả phòng ban và chọn nhân viên đủ điều kiện trong phòng để bổ nhiệm làm Trưởng phòng. Khi nhấn *Lưu thay đổi*, hệ thống tự động đồng bộ vai trò `TP`/`NV` cho tài khoản liên quan và cập nhật lại sĩ số phòng.

9. **Màn hình Chi tiết Phòng ban & Chuyển nhân viên**
   - **Đường dẫn URL:** `/PhongBan/ChiTiet/{MaPB}`
   - **Tài khoản truy cập:** `QL` (mọi phòng ban), `TP` (chỉ phòng ban mình quản lý, không có chức năng chuyển phòng).
   - **Mô tả:** Hiển thị thông tin tổng quan của phòng ban, người giữ chức Trưởng phòng và danh sách toàn bộ nhân viên trực thuộc. Tại đây, `QL` có thêm hộp chọn phòng ban đích và nút *Chuyển phòng* trên từng nhân viên (trừ người đang làm Trưởng phòng).

10. **Màn hình Danh sách Nhân viên**
    - **Đường dẫn URL:** `/NhanVien/Index`
    - **Tài khoản truy cập:** Chỉ `QL`.
    - **Mô tả:** Quản lý danh sách nhân sự toàn doanh nghiệp với thanh tìm kiếm theo mã nhân viên, họ tên hoặc số điện thoại. Trên mỗi dòng nhân viên có các nút chức năng đi tới *Chi tiết*, *Cập nhật*, *Quản lý khuôn mặt* và nút *Thêm nhân viên mới* ở đầu trang.

11. **Màn hình Thêm Nhân viên mới**
    - **Đường dẫn URL:** `/NhanVien/FormThem`
    - **Tài khoản truy cập:** Chỉ `QL`.
    - **Mô tả:** Biểu mẫu tiếp nhận nhân sự mới gồm các trường thông tin cá nhân và danh sách chọn *Phòng ban* bắt buộc. Khi nhấn *Thêm nhân viên*, hệ thống lưu hồ sơ nhân viên, tự động tạo tài khoản mặc định vai trò `NV` và cập nhật sĩ số phòng ban.

12. **Màn hình Quản lý Tài khoản**
    - **Đường dẫn URL:** `/TaiKhoan/Index`
    - **Tài khoản truy cập:** Chỉ `QL`.
    - **Mô tả:** Hiển thị danh sách tài khoản hệ thống kèm bộ lọc theo từ khóa và trạng thái (*Đang hoạt động* / *Ngừng hoạt động*). Giao diện cung cấp nút *Khóa/Mở khóa* trạng thái tài khoản và nút *Reset mật khẩu* về định dạng mặc định theo ngày sinh.

13. **Màn hình Danh sách Khuôn mặt của nhân viên**
    - **Đường dẫn URL:** `/KhuonMat/Index/{MaNV}`
    - **Tài khoản truy cập:** Chỉ `QL`.
    - **Mô tả:** Liệt kê các mẫu vector khuôn mặt đã đăng ký của một nhân viên cụ thể kèm ngày tạo. Màn hình có nút *Thêm khuôn mặt mới* và nút *Xóa* để loại bỏ các mẫu vector cũ không còn phù hợp.

14. **Màn hình Đăng ký Khuôn mặt mới**
    - **Đường dẫn URL:** `/KhuonMat/FormThem/{MaNV}`
    - **Tài khoản truy cập:** Chỉ `QL`.
    - **Mô tả:** Biểu mẫu tải ảnh chân dung nhân viên (dung lượng tối đa 10 MB) lên hệ thống. Khi nhấn *Lưu*, dịch vụ `FaceService` tự động phát hiện khuôn mặt, chuẩn hóa 32×32 và trích xuất vector 1024 chiều lưu vào cơ sở dữ liệu.

15. **Màn hình Danh mục Ca làm việc**
    - **Đường dẫn URL:** `/CaLam/Index`
    - **Tài khoản truy cập:** Chỉ `QL`.
    - **Mô tả:** Hiển thị danh sách các ca làm việc chuẩn trong hệ thống (`CA01`, `CA02`, `CA03`) cùng khung giờ bắt đầu và kết thúc. Từ mỗi ca làm việc, quản lý có thể nhấn xem danh sách nhân sự được phân công trong ca.

16. **Màn hình Danh sách Phân công ca**
    - **Đường dẫn URL:** `/PhanCong/Index?id={MaCa}`
    - **Tài khoản truy cập:** Chỉ `QL`.
    - **Mô tả:** Hiển thị danh sách nhân viên đã được phân công vào một ca làm việc cụ thể theo ngày được chọn, kèm tổng quân số của ca. Giao diện có bộ lọc chọn ngày và nút điều hướng tới trang *Thiết lập phân công ca*.

17. **Màn hình Thiết lập Phân công ca làm**
    - **Đường dẫn URL:** `/PhanCong/FormThietLap`
    - **Tài khoản truy cập:** Chỉ `QL`.
    - **Mô tả:** Cho phép chọn ca làm, ngày bắt đầu, ngày kết thúc để tải danh sách nhân viên đang hoạt động chưa bị trùng lịch trong khoảng ngày đó. Quản lý tích chọn nhiều nhân viên và nhấn *Lưu thiết lập* để phân công hàng loạt.

18. **Màn hình Nhật ký Chấm công tổng hợp**
    - **Đường dẫn URL:** `/ChamCong/Index`
    - **Tài khoản truy cập:** `QL` (toàn công ty), `TP` (chỉ nhân viên thuộc phòng ban mình).
    - **Mô tả:** Bảng theo dõi thời gian vào/ra thực tế, số giờ làm, trạng thái chuyên cần và ghi chú của nhân viên, hỗ trợ lọc theo ngày làm việc. Giao diện có nút *Chỉnh sửa* trên từng bản ghi và nút *Chấm công thủ công* (chỉ hiển thị cho `QL`).

19. **Màn hình Chấm công Vào / Ra thủ công theo ca**
    - **Đường dẫn URL:** `/ChamCong/Them`
    - **Tài khoản truy cập:** Chỉ `QL`.
    - **Mô tả:** Cho phép `QL` chọn ngày làm việc và ca làm để tải danh sách nhân viên đã được phân công trong ca. Quản lý tích chọn nhân viên và nhấn nút *Chấm công vào thủ công* hoặc *Chấm công ra thủ công* để ghi nhận công hàng loạt.

20. **Màn hình Chỉnh sửa Nhật ký Chấm công**
    - **Đường dẫn URL:** `/ChamCong/Sua?maNv={MaNV}&ngayLamViec={yyyy-MM-dd}`
    - **Tài khoản truy cập:** `QL` (mọi nhân viên), `TP` (chỉ nhân viên cùng phòng ban).
    - **Mô tả:** Hiển thị thông tin giờ vào, giờ ra của bản ghi chấm công và cho phép cấp quản lý cập nhật lại *Trạng thái* chuyên cần cùng *Ghi chú* giải trình, sau đó nhấn *Lưu thay đổi*.

---

### 2.3. Nhóm giao diện Nghỉ phép, Khiếu nại & Thống kê (`TP` / `NV` / `QL`)

21. **Màn hình Danh sách Đơn nghỉ phép cá nhân**
    - **Đường dẫn URL:** `/NghiPhep/Index`
    - **Tài khoản truy cập:** `NV`, `TP`.
    - **Mô tả:** Hiển thị lịch sử các đơn xin nghỉ phép mà nhân viên hoặc trưởng phòng đã gửi, gồm mã đơn, khoảng ngày nghỉ, lý do, trạng thái duyệt (*Chờ duyệt*, *Đã duyệt*, *Từ chối*) và người duyệt, kèm nút *Tạo đơn mới*.

22. **Màn hình Tạo Đơn xin nghỉ phép**
    - **Đường dẫn URL:** `/NghiPhep/TaoDon`
    - **Tài khoản truy cập:** `NV`, `TP`.
    - **Mô tả:** Biểu mẫu đăng ký nghỉ phép gồm các trường *Ngày bắt đầu*, *Ngày kết thúc* và *Lý do nghỉ* (tối đa 255 ký tự). Khi nhấn *Gửi đơn*, hệ thống kiểm tra trùng lặp khoảng ngày và lưu đơn ở trạng thái chờ duyệt.

23. **Màn hình Duyệt Đơn nghỉ phép**
    - **Đường dẫn URL:** `/NghiPhep/DanhSachCanDuyet`
    - **Tài khoản truy cập:** `TP` (chỉ thấy đơn của nhân viên cùng phòng ban, trừ đơn của chính mình), `QL` (thấy toàn bộ đơn).
    - **Mô tả:** Bảng danh sách các đơn xin nghỉ phép gửi lên hệ thống. Trên mỗi đơn đang chờ xử lý, người duyệt sử dụng nút *Duyệt* (tự động tạo bản ghi nghỉ phép trong bảng chấm công) hoặc nút *Từ chối*.

24. **Màn hình Quản lý & Duyệt Khiếu nại chấm công**
    - **Đường dẫn URL:** `/KhieuNai/Index`
    - **Tài khoản truy cập:** `TP` (chỉ thấy khiếu nại của nhân viên cùng phòng ban, trừ đơn của chính mình), `QL` (thấy toàn bộ khiếu nại).
    - **Mô tả:** Hiển thị danh sách khiếu nại chấm công gồm người gửi, ngày làm việc, ca làm, lý do và trạng thái duyệt. Giao diện cung cấp nút *Xem minh chứng* (mở ảnh/PDF bảo mật) cùng hai nút *Chấp nhận* (tự động sửa công thành Đúng giờ) và *Từ chối*.

25. **Màn hình Thống kê Chấm công tháng & Xuất Excel tổng hợp**
    - **Đường dẫn URL:** `/ThongKe/Index`
    - **Tài khoản truy cập:** `QL` (lọc toàn công ty hoặc theo từng phòng ban), `TP` (cố định theo phòng ban mình đứng đầu).
    - **Mô tả:** Bảng tổng hợp số liệu chuyên cần theo tháng/năm gồm 7 chỉ tiêu (*Lượt phân công*, *Đi làm*, *Nghỉ phép*, *Thiếu chấm công*, *Đi muộn*, *Về sớm*, *Tổng giờ làm*) cho từng nhân viên. Giao diện có bộ lọc tháng/năm/phòng ban và nút *Xuất Excel* tải về báo cáo tổng hợp.

---

### 2.4. Giao diện Ứng dụng Desktop Camera (`Camera`)

26. **Màn hình Trạm Chấm công Nhận diện Khuôn mặt (`CameraForm`)**
    - **Đường dẫn / Khởi chạy:** Ứng dụng Windows Forms `Camera.exe` (tệp mã nguồn `Camera/Form1.cs`).
    - **Tài khoản truy cập:** Chạy tự động tại trạm chấm công, kết nối trực tiếp cơ sở dữ liệu `HeThongChamCong`.
    - **Mô tả:** Giao diện hiển thị luồng video trực tiếp từ webcam (`CameraPic`), đồng hồ thời gian thực (`lblThoiGian`), thông tin nhân viên vừa nhận diện (`lblNhanVien`), trạng thái ca *ĐÃ CHẤM VÀO* / *ĐÃ CHẤM RA* (`lblCaLam`), phần trăm độ tương đồng khuôn mặt (`lblDoTuongDong`) và thanh thông báo kết quả (`lblThongBao`) đổi màu theo trạng thái thành công, cảnh báo hoặc lỗi.
