# CHƯƠNG 1: MÔ TẢ NGHIỆP VỤ, PHÂN TÍCH YÊU CẦU VÀ ĐẶC TẢ USE CASE

> **Phạm vi tài liệu:** Tài liệu này mô tả chính xác kiến trúc nghiệp vụ, cơ chế phân quyền, luồng xử lý, sơ đồ Use Case và cấu trúc dữ liệu dựa trên mã nguồn thực tế hiện có của dự án **Hệ thống Chấm công Tự động** (gồm ứng dụng Web `ASP.NET Core MVC .NET 9.0`, ứng dụng Desktop `Camera WinForms` và cơ sở dữ liệu SQL Server `HeThongChamCong`).

---

## PHẦN 1. MÔ TẢ NGHIỆP VỤ HỆ THỐNG

### 1.1. Tổng quan bài toán và mục tiêu hệ thống

Trong công tác quản trị nhân sự tại doanh nghiệp, quy trình tổ chức ca kíp, ghi nhận thời gian làm việc thực tế, giải quyết đơn xin nghỉ phép, xử lý khiếu nại sai sót công và tổng hợp bảng công cuối tháng thường tiêu tốn nhiều nguồn lực và dễ phát sinh sai lệch nếu thực hiện rời rạc hoặc thủ công. Đặc biệt, đối với các đơn vị vận hành theo nhiều ca làm việc trong ngày (bao gồm cả ca làm việc qua đêm), bài toán kiểm soát sự trùng lặp lịch phân công, xác định chính xác thời điểm vào/ra ca, tính toán thời gian đi muộn – về sớm và phân quyền quản lý theo từng phòng ban đặt ra yêu cầu bức thiết về một hệ thống phần mềm tập trung, tự động hóa.

**Hệ thống Chấm công Tự động** được xây dựng nhằm giải quyết đồng bộ bài toán trên thông qua kiến trúc tích hợp gồm hai thành phần phần mềm dùng chung một cơ sở dữ liệu quan hệ Microsoft SQL Server (`HeThongChamCong`):

1. **Phân hệ Web Quản trị và Cổng thông tin Nhân viên (`ASP.NET Core MVC`, `.NET 9.0`):** Cung cấp giao diện trực tuyến cho phép quản lý cơ cấu phòng ban, hồ sơ nhân sự, tài khoản truy cập, dữ liệu mẫu khuôn mặt, danh mục ca làm việc, lập lịch phân công ca, chấm công thủ công/hiệu chỉnh công, tra cứu lịch sử chấm công cá nhân, nộp và phê duyệt đơn nghỉ phép, gửi và giải quyết khiếu nại chấm công (kèm tệp minh chứng bảo mật), cũng như thống kê và kết xuất báo cáo Excel (`ClosedXML`).
2. **Phân hệ Trạm Chấm công Nhận diện Khuôn mặt (`Camera`, `Windows Forms`, `.NET 9.0`):** Ứng dụng chạy độc lập tại điểm ra/vào, kết nối thiết bị thu hình thời gian thực thông qua thư viện thị giác máy tính `Emgu.CV`, sử dụng bộ phân loại Haar Cascade kết hợp dịch vụ trích xuất và đối sánh vector đặc trưng ảnh khuôn mặt (`FaceService`) để tự động nhận diện nhân viên, đối chiếu lịch phân công và ghi nhận giờ chấm vào (Check-in) hoặc chấm ra (Check-out) trực tiếp vào cơ sở dữ liệu.

**Mục tiêu cốt lõi của hệ thống:**
- **Chuẩn hóa tổ chức và phân quyền theo vai trò:** Quản lý chặt chẽ mối quan hệ Nhân viên – Phòng ban – Tài khoản với 3 vai trò nghiệp vụ trên nền tảng Web (`QL` – Quản lý hệ thống, `TP` – Trưởng phòng, `NV` – Nhân viên), đảm bảo giới hạn phạm vi dữ liệu của Trưởng phòng trong đúng phòng ban phụ trách ngay tại tầng truy vấn dữ liệu.
- **Tự động hóa và minh bạch hóa dữ liệu chấm công:** Tự động ghi nhận thời gian vào/ra qua Camera nhận diện khuôn mặt, tự động tính số giờ làm việc (làm tròn theo quy ước) và phân loại trạng thái đi làm (*Đúng giờ*, *Đi muộn*, *Về sớm*, *Đi muộn và về sớm*, *Nghỉ phép*).
- **Khép kín quy trình phản hồi và phê duyệt:** Kết nối trực tiếp kết quả phê duyệt đơn nghỉ phép và phê duyệt khiếu nại với bảng lịch sử chấm công (`Lich_Su_Cham_Cong`), giảm thiểu thao tác nhập liệu lặp lại và lưu vết đầy đủ thông tin người duyệt, ghi chú xử lý.
- **Hỗ trợ tổng hợp số liệu tức thời:** Cung cấp công cụ thống kê đa chiều theo tháng/năm/phòng ban và xuất báo cáo định dạng `.xlsx` phục vụ công tác tính lương, đánh giá chuyên cần.

---

### 1.2. Vai trò và quyền hạn thực tế của từng tác nhân

Trên hệ thống Web, cơ chế xác thực sử dụng **Cookie Authentication** (`Program.cs`). Khi người dùng đăng nhập thành công, mã nhân viên (`TaiKhoan.MaNv`) được lưu vào `ClaimTypes.Name` và mã chức vụ/vai trò (`TaiKhoan.MaCv`) được lưu vào `ClaimTypes.Role`. Đặc biệt, sự kiện `OnValidatePrincipal` kiểm tra đối chiếu lại với bảng `Tai_Khoan` trong cơ sở dữ liệu ở mỗi yêu cầu HTTP: nếu tài khoản bị ngừng hoạt động (`TrangThai != 1`) hoặc vai trò trong CSDL đã thay đổi so với Cookie (ví dụ vừa được bổ nhiệm hoặc miễn nhiệm Trưởng phòng), phiên đăng nhập hiện tại sẽ bị hủy ngay lập tức.

Hệ thống hiện có **4 tác nhân (Actors)** tương tác trực tiếp, gồm 3 tác nhân người dùng trên ứng dụng Web (`QL`, `TP`, `NV`) và 1 tác nhân phần mềm/thiết bị tại điểm chấm công (`Camera`):

#### 1.2.1. Mô tả tổng quan các tác nhân

1. **Quản lý (`QL`):** Tác nhân có quyền quản trị cao nhất trên toàn hệ thống. `QL` chịu trách nhiệm thiết lập cơ cấu phòng ban, bổ nhiệm/thay đổi Trưởng phòng, điều chuyển nhân viên giữa các phòng ban, quản lý hồ sơ nhân sự toàn công ty, quản lý trạng thái và khôi phục mật khẩu tài khoản, đăng ký/xóa vector khuôn mặt nhân viên, tra cứu ca làm, thiết lập phân công ca làm việc, thực hiện chấm công vào/ra thủ công, chỉnh sửa trạng thái nhật ký chấm công, phê duyệt đơn nghỉ phép và khiếu nại trên phạm vi toàn hệ thống (bao gồm cả đơn của các Trưởng phòng), đồng thời xem và xuất báo cáo thống kê của mọi phòng ban. *Lưu ý nghiệp vụ trong mã nguồn:* `QL` là tài khoản quản trị nên không thuộc diện gửi đơn nghỉ phép cá nhân hoặc gửi khiếu nại chấm công (`[Authorize(Roles = "NV,TP")]`), và không được bổ nhiệm làm Trưởng phòng của một phòng ban cụ thể.
2. **Trưởng phòng (`TP`):** Tác nhân quản lý cấp trung, đứng đầu đúng một phòng ban (`Phong_Ban.TruongPhong == MaNV` và `Nhan_Vien.MaPB == Phong_Ban.MaPB`). `TP` vừa có quyền hạn quản lý trong phạm vi phòng ban của mình, vừa có các quyền cá nhân của một người lao động:
   - *Phạm vi quản lý phòng ban:* Xem thông tin và danh sách nhân sự thuộc phòng ban mình quản lý; xem và chỉnh sửa trạng thái/ghi chú nhật ký chấm công của nhân viên trong phòng; tra cứu và xuất Excel lịch sử chấm công tháng của từng nhân viên cùng phòng; xem danh sách, xem tệp minh chứng và phê duyệt/từ chối khiếu nại cũng như đơn nghỉ phép của nhân viên thuộc phòng ban mình (không được tự duyệt đơn nghỉ phép hay khiếu nại của chính mình); xem và xuất Excel báo cáo thống kê chấm công tháng của phòng ban mình phụ trách.
   - *Phạm vi cá nhân:* Xem/cập nhật thông tin hồ sơ cá nhân (không được tự đổi phòng ban), đổi mật khẩu, tự gửi đơn xin nghỉ phép và gửi khiếu nại chấm công cho bản thân (để `QL` phê duyệt).
3. **Nhân viên (`NV`):** Tác nhân người lao động thông thường trong doanh nghiệp. `NV` chỉ được thao tác trên dữ liệu cá nhân của chính mình (danh tính luôn được trích xuất hoặc kiểm chứng chặt chẽ từ `User.Identity.Name`): đăng nhập/đăng xuất, đổi mật khẩu, xem và cập nhật thông tin liên hệ cá nhân (không được đổi phòng ban), xem và xuất Excel lịch sử chấm công cá nhân theo tháng/năm, gửi khiếu nại cho bản ghi chấm công của bản thân, tạo đơn xin nghỉ phép và theo dõi trạng thái các đơn nghỉ phép đã gửi.
4. **Ứng dụng Trạm Chấm công (`Camera`):** Tác nhân ứng dụng WinForms (`CameraForm`) vận hành tự động cùng thiết bị webcam/camera (`VideoCapture(0)`). `Camera` không sử dụng phiên Cookie Web mà kết nối trực tiếp tới CSDL SQL Server qua `HeThongChamCongContext` để nạp danh sách vector khuôn mặt (`Khuon_Mat`), quét khung hình định kỳ, nhận diện danh tính nhân viên và tự động ghi nhận bản ghi chấm vào / chấm ra vào bảng `Lich_Su_Cham_Cong` dựa trên bảng `Phan_Cong` và `Ca_Lam_Viec`.

#### 1.2.2. Ma trận phân quyền thực tế theo Controller và Action

Bảng dưới đây trích xuất nguyên trạng cấu hình `[Authorize]` và điều kiện kiểm tra phạm vi dữ liệu bên trong các Controller của mã nguồn hiện tại:

| Controller | Action (Phương thức HTTP) | Thuộc tính phân quyền | Quyền và phạm vi dữ liệu thực tế trong Code |
|---|---|---|---|
| `TaiKhoanController` | `DangNhap` (`GET`, `POST`) | `[AllowAnonymous]` | Mọi người dùng chưa đăng nhập; kiểm tra `TrangThai == 1` và `MaCv` khác rỗng. |
| `TaiKhoanController` | `DangXuat` (`POST`) | *(Mặc định phiên hiện tại)* | Xóa Cookie xác thực của người dùng đang đăng nhập (`QL`, `TP`, `NV`). |
| `TaiKhoanController` | `FormReset` (`GET`), `DoiMatKhau` (`POST`) | `[Authorize(Roles = "QL,TP,NV")]` | Cả 3 vai trò chỉ được đổi mật khẩu của chính mình (`model.MaNv == User.Identity.Name`). |
| `TaiKhoanController` | `Index` (`GET`), `KhoaTaiKhoan` (`POST`), `DoiTrangThai` (`POST`), `ResetPassword` (`POST`) | `[Authorize(Roles = "QL")]` | Chỉ `QL`: tìm kiếm/lọc tài khoản, khóa/mở khóa (chặn tự khóa & chặn khóa khi còn lịch phân công từ hôm nay trở đi), đặt lại mật khẩu mặc định. |
| `PhongBanController` | `Index` (`GET`), `ChiTiet` (`GET`) | `[Authorize(Roles = "QL,TP")]` | `QL` xem tất cả phòng ban; `TP` chỉ xem được phòng ban mà `PhongBan.TruongPhong == User.Identity.Name` (chặn truyền `id` phòng khác trên URL). |
| `PhongBanController` | `Them` (`GET`, `POST`), `Sua` (`GET`, `POST`), `ChuyenNhanVien` (`POST`), `Xoa` (`POST`) | `[Authorize(Roles = "QL")]` | Chỉ `QL`: thêm/sửa/xóa phòng ban, bổ nhiệm/thay đổi Trưởng phòng, chuyển nhân viên sang phòng ban khác. |
| `NhanVienController` | `Index` (`GET`), `FormThem` (`GET`), `Them` (`POST`), `ThietLapCaLam` (`GET`) | `[Authorize(Roles = "QL")]` | Chỉ `QL`: tra cứu danh sách toàn bộ nhân viên, thêm nhân viên mới (kèm tự tạo tài khoản `NV`), mở trang thiết lập ca. |
| `NhanVienController` | `ChiTiet` (`GET`), `FormCapNhat` (`GET`), `CapNhat` (`POST`) | `[Authorize(Roles = "QL,NV,TP")]` | `QL` xem/sửa mọi nhân viên (kể cả đổi phòng ban nếu không phải Trưởng phòng); `NV` và `TP` chỉ xem/sửa hồ sơ của chính mình và không được đổi `MaPb`. |
| `KhuonMatController` | `Index` (`GET`), `FormThem` (`GET`), `Them` (`POST`), `Xoa` (`POST`) | `[Authorize(Roles = "QL")]` | Chỉ `QL`: xem danh sách vector khuôn mặt của nhân viên, tải ảnh trích xuất vector mới, xóa vector khuôn mặt. |
| `CaLamController` | `Index` (`GET`), `ChiTiet` (`GET`) | `[Authorize(Roles = "QL")]` | Chỉ `QL`: xem danh mục ca làm việc và danh sách phân công theo ca/ngày. |
| `PhanCongController` | `Index` (`GET`), `FormThietLap` (`GET`), `LuuThietLap` (`POST`) | `[Authorize(Roles = "QL")]` | Chỉ `QL`: xem phân công theo ca/ngày và lập lịch phân công ca theo khoảng ngày cho nhiều nhân viên. |
| `ChamCongController` | `Index` (`GET`), `Sua` (`GET`, `POST`) | `[Authorize(Roles = "QL,TP")]` | `QL` xem và sửa trạng thái/ghi chú nhật ký chấm công toàn công ty; `TP` chỉ xem và sửa bản ghi của nhân viên cùng `MaPb`. |
| `ChamCongController` | `Them` (`GET`), `ChamCongVaoThuCong` (`POST`), `ChamCongRaThuCong` (`POST`) | `[Authorize(Roles = "QL")]` | Chỉ `QL`: thực hiện chấm công vào thủ công và chấm công ra thủ công theo ngày và ca làm cho danh sách nhân viên được chọn. |
| `LichSuChamCongCaNhanController` | `Index` (`GET`), `XuatExcel` (`GET`) | `[Authorize(Roles = "QL,NV,TP")]` | `QL` chọn xem/xuất Excel mọi nhân viên; `TP` chọn xem/xuất bản thân hoặc nhân viên cùng `MaPb`; `NV` bị cố định theo `User.Identity.Name`. |
| `KhieuNaiController` | `GuiKhieuNai` (`POST`) | `[Authorize(Roles = "NV,TP")]` | `NV` và `TP` gửi khiếu nại cho bản ghi chấm công của chính mình (`MaNv` lấy từ phiên đăng nhập). |
| `KhieuNaiController` | `Index` (`GET`), `XemMinhChung` (`GET`), `DuyetKhieuNai` (`POST`) | `[Authorize(Roles = "QL,TP")]` | `QL` xem danh sách, xem tệp minh chứng và duyệt tất cả khiếu nại; `TP` chỉ xem/duyệt khiếu nại của nhân viên cùng `MaPb` (loại trừ khiếu nại của chính `TP`). |
| `NghiPhepController` | `Index` (`GET`), `TaoDon` (`GET`, `POST`) | `[Authorize(Roles = "NV,TP")]` | `NV` và `TP` tạo đơn nghỉ phép mới và xem lịch sử đơn nghỉ phép của bản thân. |
| `NghiPhepController` | `DanhSachCanDuyet` (`GET`), `XuLy` (`POST`) | `[Authorize(Roles = "QL,TP")]` | `QL` xem và duyệt/từ chối mọi đơn nghỉ phép; `TP` chỉ xem và duyệt/từ chối đơn của nhân viên cùng `MaPb` (loại trừ đơn của chính `TP`). |
| `ThongKeController` | `Index` (`GET`), `XuatExcel` (`GET`) | `[Authorize(Roles = "QL,TP")]` | `QL` thống kê & xuất Excel toàn hệ thống hoặc lọc theo từng `MaPb`; `TP` bị khóa cứng vào phòng ban mà `PhongBan.TruongPhong == MaNV`. |

---

### 1.3. Mô tả 5 quy trình nghiệp vụ cốt lõi

#### (a) Quy trình Quản lý Phòng ban & Nhân sự (kèm luật Trưởng phòng và chuyển phòng)

Quy trình này đảm bảo tính toàn vẹn về mặt cơ cấu tổ chức thông qua các giao dịch cơ sở dữ liệu (`Database Transaction`) và các ràng buộc khóa/chỉ mục duy nhất:

1. **Khởi tạo phòng ban mới:** Chỉ `QL` được phép tạo mới phòng ban với Mã phòng ban (`MaPb`) và Tên phòng ban (`TenPb`) không trùng lặp. Tại thời điểm vừa khởi tạo, phòng ban chưa có nhân sự nên hệ thống tự động gán `TruongPhong = null` và sĩ số `Soluong = 0`. Phòng ban chỉ có thể bị xóa khi sĩ số bằng `0` và chưa gắn Trưởng phòng.
2. **Tiếp nhận nhân sự và cấp phát tài khoản tự động:** Khi `QL` thêm một nhân viên mới, nhân viên bắt buộc phải được gán vào một phòng ban hợp lệ (`MaPb`). Trong cùng một `Transaction`, hệ thống thực hiện:
   - Lưu hồ sơ vào bảng `Nhan_Vien`.
   - Tự động sinh tài khoản đăng nhập tương ứng trong bảng `Tai_Khoan` với mật khẩu mặc định ghép theo quy tắc `{MaNV}{NgaySinh:ddMMyyyy}`, vai trò mặc định `MaCv = "NV"` và trạng thái kích hoạt `TrangThai = 1`.
   - Đếm lại trực tiếp từ CSDL để đồng bộ cột `Phong_Ban.Soluong` và `Chuc_Vu.Soluong` (cho mã `"NV"`).
3. **Luật bổ nhiệm và thay thế Trưởng phòng:** Thực hiện tại chức năng cập nhật phòng ban (`PhongBanController.Sua`) bởi `QL`:
   - *Điều kiện ứng viên:* Nhân viên được chọn làm Trưởng phòng bắt buộc phải: (1) đang thuộc chính phòng ban đó (`NhanVien.MaPb == PhongBan.MaPb`), (2) có tài khoản đang hoạt động (`TaiKhoan.TrangThai == 1`), (3) không phải tài khoản giữ vai trò Quản lý (`TaiKhoan.MaCv != "QL"`), và (4) không đang làm Trưởng phòng của bất kỳ phòng ban nào khác (được bảo vệ kép ở cả tầng nghiệp vụ và Unique Filtered Index `UX_Phong_Ban_TruongPhong` trong CSDL).
   - *Không để trống Trưởng phòng:* Khi phòng ban đã có Trưởng phòng hoặc đã có ít nhất một ứng viên đủ điều kiện trong phòng, hệ thống bắt buộc phải duy trì đúng một Trưởng phòng (không cho phép bỏ trống `TruongPhong = null`).
   - *Đồng bộ vai trò tự động:* Trong một `Transaction`, nếu có sự thay đổi người giữ chức Trưởng phòng, tài khoản của Trưởng phòng cũ (nếu đang có `MaCv == "TP"`) được tự động hạ về vai trò `"NV"`, đồng thời tài khoản của Trưởng phòng mới được nâng lên vai trò `"TP"`, cập nhật lại số lượng ở bảng `Chuc_Vu` và `Phong_Ban`.
4. **Luật điều chuyển phòng ban:** Chỉ `QL` mới có quyền chuyển phòng ban cho nhân viên (thực hiện từ màn hình *Chi tiết phòng ban* qua `PhongBanController.ChuyenNhanVien` hoặc từ biểu mẫu *Cập nhật nhân viên* qua `NhanVienController.CapNhat`; `NV` và `TP` khi tự sửa hồ sơ cá nhân đều bị khóa giữ nguyên `MaPb` cũ). Hệ thống kiểm tra nghiêm ngặt: **nếu nhân viên đang là Trưởng phòng của phòng ban hiện tại, hệ thống từ chối điều chuyển** và yêu cầu `QL` phải bổ nhiệm Trưởng phòng thay thế trước. Sau khi chuyển thành công trong `Transaction`, sĩ số `Soluong` của cả phòng ban cũ và phòng ban đích đều được tính toán lại chính xác từ bảng `Nhan_Vien`.
5. **Quản lý vòng đời tài khoản:** `QL` có thể khóa/mở khóa hoặc đặt lại mật khẩu mặc định (`{MaNV}{NgaySinh:ddMMyyyy}`). Hệ thống chặn `QL` tự khóa chính tài khoản đang đăng nhập và chặn ngừng hoạt động tài khoản của nhân viên vẫn còn lịch phân công làm việc tính từ ngày hiện tại trở về sau (`NgayLamViec >= Today`).

#### (b) Quy trình Quản lý Ca làm việc & Phân công ca

1. **Danh mục ca làm việc:** Hệ thống lưu trữ các ca làm việc trong bảng `Ca_Lam_Viec` gồm mã ca (`MaCa`), giờ bắt đầu (`GioBatDau`) và giờ kết thúc (`GioKetThuc`) như `CA01` (06:00–14:00), `CA02` (14:00–22:00), `CA03` (22:00–06:00). Đối với ca làm việc qua đêm (khi `GioKetThuc <= GioBatDau`), hệ thống tự động cộng thêm 1 ngày vào mốc kết thúc ca (`LayKhoangCa`) để xác định chính xác khung thời gian thực tế của ca.
2. **Thiết lập phân công ca làm theo khoảng ngày:** Chỉ `QL` thực hiện thông qua `PhanCongController`:
   - Chọn mã ca làm việc (`MaCa`), ngày bắt đầu (`NgayBatDau`) và ngày kết thúc (`NgayKetThuc`). Hệ thống kiểm tra ràng buộc `NgayBatDau >= DateTime.Today` (không phân công lùi về quá khứ) và `NgayKetThuc >= NgayBatDau`.
   - Hệ thống tự động lọc và chỉ hiển thị danh sách các nhân viên có tài khoản đang hoạt động (`TaiKhoan.TrangThai == 1`) và **chưa có bất kỳ ca làm nào được phân công** trong toàn bộ khoảng ngày từ `NgayBatDau` đến `NgayKetThuc`.
   - Khi lưu thiết lập, hệ thống kiểm tra lại điều kiện không trùng lịch một lần nữa và sinh hàng loạt bản ghi `Phan_Cong` cho từng nhân viên theo từng ngày trong dải ngày đã chọn. Ràng buộc **tối đa 1 ca/nhân viên/ngày** được bảo toàn đồng thời bởi logic kiểm tra ở Controller và chỉ mục duy nhất `UX_Phan_Cong_Manv_NgayLamViec` trên cặp cột `(Manv, NgayLamViec)` trong SQL Server.

#### (c) Quy trình Chấm công bằng Camera nhận diện khuôn mặt & Chấm công thủ công

Quy trình ghi nhận công kết hợp giữa cơ chế tự động tại trạm `Camera` và cơ chế quản trị/bù công trên giao diện Web:

1. **Đăng ký dữ liệu sinh trắc khuôn mặt (Web):** `QL` tải ảnh chân dung nhân viên (dung lượng tối đa 10 MB) tại `KhuonMatController`. Dịch vụ `FaceService` chuyển ảnh sang thang độ xám (Grayscale), dùng mô hình Haar Cascade (`haarcascade_frontalface_default.xml`) phát hiện các vùng mặt, chọn vùng mặt có diện tích lớn nhất, chuẩn hóa kích thước về ma trận `32 × 32` điểm ảnh (nội suy bậc ba `Inter.Cubic`), chuẩn hóa cường độ sáng từng pixel về đoạn `[0, 1]` tạo thành mảng `1024` số thực (`float[1024]`) và tuần tự hóa thành chuỗi JSON lưu vào bảng `Khuon_Mat`. Một nhân viên có thể lưu nhiều mẫu vector khuôn mặt.
2. **Chấm công tự động thời gian thực (Ứng dụng `Camera`):**
   - Khi khởi động, `CameraForm` nạp toàn bộ danh sách mẫu `Khuon_Mat` từ CSDL vào bộ nhớ và mở luồng thu hình `VideoCapture(0)`.
   - Cứ mỗi chu kỳ tối thiểu `700 ms` (đồng bộ đơn luồng bằng `SemaphoreSlim(1, 1)`), ứng dụng trích xuất vector khuôn mặt từ khung hình hiện tại và tính độ tương đồng với toàn bộ mẫu đã lưu theo công thức sai số tuyệt đối trung bình chuẩn hóa:
     $$\text{Độ tương đồng (\%)} = \text{Clamp}\left(\left(1 - \frac{1}{1024}\sum_{i=0}^{1023} |v^{\text{lưu}}_i - v^{\text{mới}}_i|\right) \times 100,\; 0,\; 100\right)$$
   - Mẫu có độ tương đồng cao nhất phải đạt ngưỡng tối thiểu **`NguongNhanDien = 75.0%`**. Sau khi xác định được `MaNv`, hệ thống áp dụng cơ chế chống ghi lặp (debounce) **8 giây** trên mỗi nhân viên trước khi xét quy tắc nghiệp vụ theo thứ tự ưu tiên:
     - **Ưu tiên 1 – Xử lý Chấm ra (Check-out):** Hệ thống tìm bản ghi `Lich_Su_Cham_Cong` đang mở của nhân viên (`ThoiGianVaoThucTe != null`, `ThoiGianRaThucTe == null`, `TrangThai != Leave`). Nếu thời điểm quét nằm trong cửa sổ hợp lệ từ **sau giờ bắt đầu ca 30 phút đến sau giờ kết thúc ca 4 giờ** (`[Start + 30 phút, End + 4 giờ]`), hệ thống cập nhật `ThoiGianRaThucTe`, tính số giờ làm việc làm tròn lên theo nấc `0.5` giờ:
       $$\text{SoGioLam} = \max\left(0,\; \left\lceil \frac{(\text{ThoiGianRa} - \text{ThoiGianVao})_{\text{phút}}}{30} \right\rceil \times 0.5\right)$$
       Đồng thời xác định lại trạng thái chấm công và ghi chú `"Chấm công tự động"`.
     - **Ưu tiên 2 – Xử lý Chấm vào (Check-in):** Nếu không thuộc trường hợp chấm ra, hệ thống tìm lịch `Phan_Cong` của nhân viên trong ngày hiện tại mà thời điểm quét nằm trong khung **`[Start - 10 phút, End]`**, chọn ca gần giờ bắt đầu nhất, tạo mới bản ghi `Lich_Su_Cham_Cong` với `ThoiGianVaoThucTe = DateTime.Now`, tính trạng thái ban đầu và ghi chú `"Chấm công tự động"`.
   - **Quy tắc xác định trạng thái chuyên cần (áp dụng thống nhất cho cả Camera và Web):** Với dung sai cho phép đi muộn là **10 phút** (`ThoiGianChoPhepDiMuon = 10 phút`) và dung sai về sớm là **5 phút** (`ThoiGianChoPhepVeSom = 5 phút`):
     - Đi muộn khi `ThoiGianVao > Start + 10 phút`; Về sớm khi `ThoiGianRa < End - 5 phút`.
     - Nếu cả hai cùng xảy ra: `LateAndEarly (5)` (*Đi muộn và về sớm*); nếu chỉ đi muộn: `Late (2)` (*Đi muộn*); nếu chỉ về sớm: `EarlyLeave (3)` (*Về sớm*); ngược lại: `OnTime (1)` (*Đúng giờ*).
3. **Chấm công thủ công và hiệu chỉnh nhật ký (Web – `ChamCongController`):**
   - *Chấm vào / Chấm ra thủ công theo ca:* Dành riêng cho `QL`. `QL` chọn ngày làm việc và ca làm để tải danh sách nhân viên đã được phân công trong ca đó, sau đó chọn một hoặc nhiều nhân viên chưa chấm vào để ghi nhận chấm vào hàng loạt (`GhiChu = "chấm công thủ công"`), hoặc chọn các nhân viên đã chấm vào nhưng chưa chấm ra (và không phải bản ghi nghỉ phép) để ghi nhận chấm ra hàng loạt tại thời điểm hiện tại (`DateTime.Now`), tính số giờ làm và trạng thái tương tự quy tắc tự động.
   - *Hiệu chỉnh trạng thái và ghi chú:* Cả `QL` (toàn hệ thống) và `TP` (chỉ nhân viên thuộc phòng ban mình) được sửa `TrangThai` và `GhiChu` của một bản ghi chấm công hiện có. Tuy nhiên, hệ thống khóa chặt quy tắc: không cho phép chuyển thủ công một bản ghi chấm công thường sang trạng thái `Nghỉ phép (4)`, và không cho phép đổi trạng thái của một bản ghi `Nghỉ phép (4)` đã được duyệt sang trạng thái khác.

#### (d) Quy trình Quản lý Nghỉ phép & Khiếu nại chấm công

1. **Quy trình Nghỉ phép (`NghiPhepController`):**
   - *Tạo đơn:* `NV` hoặc `TP` nhập `NgayBatDau`, `NgayKetThuc` (`NgayKetThuc >= NgayBatDau`) và `LyDo` (tối đa 255 ký tự). Hệ thống kiểm tra không tồn tại đơn nghỉ phép nào khác của nhân viên đó đang ở trạng thái *Chờ duyệt (`0`/`null`)* hoặc *Đã duyệt (`1`)* có khoảng ngày giao nhau với khoảng ngày xin nghỉ. Nếu hợp lệ, hệ thống tự sinh mã đơn 5 chữ số tăng dần (`"00001"` đến `"99999"`), lưu vào bảng `DonNghiPhep` với `TrangThai = 0` (*Chờ duyệt*) và `NgayGui = Today`.
   - *Phê duyệt / Từ chối:* `TP` được duyệt đơn của nhân viên cùng phòng ban (nhưng **bị chặn tự duyệt đơn của chính mình** — đơn của `TP` do `QL` duyệt); `QL` có quyền duyệt toàn bộ đơn trên hệ thống.
     - Nếu **Từ chối (`dongY = false`)**: cập nhật `TrangThai = 2` (*Từ chối*) và lưu mã `NguoiDuyet`.
     - Nếu **Đồng ý (`dongY = true`)**: hệ thống kiểm tra nhân viên phải có ít nhất một ngày được phân công ca (`Phan_Cong`) nằm trong khoảng nghỉ, mỗi ngày không quá 1 ca và **chưa phát sinh bất kỳ bản ghi chấm công nào** trong khoảng ngày đó. Khi thỏa mãn, hệ thống tự động sinh các bản ghi `Lich_Su_Cham_Cong` cho từng ngày có lịch phân công với giờ vào/giờ ra/số giờ làm để `null`, `TrangThai = 4` (`AttendanceStatus.Leave` – *Nghỉ phép*), `GhiChu = "Nghỉ phép theo đơn {MaDonNghi}"`, đồng thời cập nhật đơn sang `TrangThai = 1` (*Đã duyệt*) và lưu `NguoiDuyet`.
2. **Quy trình Khiếu nại chấm công (`KhieuNaiController`):**
   - *Gửi khiếu nại:* Từ màn hình lịch sử chấm công cá nhân, `NV` hoặc `TP` gửi khiếu nại cho một bản ghi chấm công có thật của chính mình (`MaNv` lấy từ `User.Identity.Name`, đối chiếu khớp `(MaNv, NgayLamViec, MaCa)` trong `Lich_Su_Cham_Cong`) với điều kiện bản ghi đó chưa có khiếu nại nào đang chờ duyệt (`TrangThaiDuyet == null`). Người gửi nhập `LyDo` (tối đa 500 ký tự trên form) và có thể đính kèm tệp minh chứng (`FileMinhChung` chỉ chấp nhận phần mở rộng `.jpg`, `.jpeg`, `.png`, `.webp`, `.pdf` và dung lượng `<= 10 MB`).
   - *Bảo mật tệp minh chứng:* Tệp tải lên được đổi tên kèm `Guid` ngẫu nhiên và lưu vào thư mục nội bộ `App_Data/uploads/khieu-nai` bên ngoài `wwwroot` với tiền tố đường dẫn `private:` (đồng thời middleware trong `Program.cs` chặn trả mã `404` đối với mọi truy cập trực tiếp vào `/uploads/khieu-nai`). Chỉ `QL` và `TP` quản lý đúng phòng ban của người khiếu nại mới xem được tệp qua Action `XemMinhChung`.
   - *Phê duyệt / Từ chối khiếu nại:* `QL` xử lý mọi khiếu nại đang chờ; `TP` chỉ xử lý khiếu nại của nhân viên thuộc phòng ban mình và không được tự duyệt khiếu nại của bản thân.
     - Nếu **Từ chối (`dongY = false`)**: gán `TrangThaiDuyet = false`, lưu `NguoiDuyet`.
     - Nếu **Chấp nhận (`dongY = true`)**: gán `TrangThaiDuyet = true`, lưu `NguoiDuyet`, đồng thời **tự động cập nhật bản ghi `Lich_Su_Cham_Cong` tương ứng sang trạng thái `Đúng giờ` (`OnTime = 1`)** và nối thêm vết kiểm toán `"Đã duyệt KN #{Makn}"` vào cột `GhiChu` (tự động cắt an toàn trong giới hạn 255 ký tự).

#### (e) Quy trình Thống kê & Xuất báo cáo

Hệ thống cung cấp hai cấp độ tổng hợp và kết xuất báo cáo bảng tính Excel (`.xlsx`) thông qua thư viện `ClosedXML`:

1. **Báo cáo lịch sử chấm công cá nhân theo tháng (`LichSuChamCongCaNhanController`):**
   - Cho phép lọc theo `Tháng`, `Năm` (mặc định tháng/năm hiện tại) và `Mã nhân viên` (trong đó `NV` chỉ xem được bản thân; `TP` được chọn bản thân hoặc các nhân viên cùng phòng ban; `QL` được chọn bất kỳ nhân viên nào trong toàn công ty).
   - Hệ thống tính toán 4 chỉ số tổng quan trực tiếp từ danh sách bản ghi `Lich_Su_Cham_Cong` trong tháng: *Tổng số ngày công* (số ngày làm việc phân biệt), *Số lần đi muộn* (`Late` hoặc `LateAndEarly`), *Số lần về sớm* (`EarlyLeave` hoặc `LateAndEarly`), và *Tổng số giờ làm* (`Sum(SoGioLam)`).
   - Chức năng `XuatExcel` kết xuất tệp `ChamCong_{MaNV}_Thang{Thang}_{Nam}.xlsx` gồm tiêu đề báo cáo, thông tin định danh nhân viên và bảng chi tiết 8 cột (*STT, Ngày làm việc, Ca làm, Giờ vào, Giờ ra, Số giờ làm, Trạng thái, Ghi chú*).
2. **Báo cáo thống kê tổng hợp chấm công theo đơn vị (`ThongKeController`):**
   - Dành cho `QL` và `TP`, lọc theo `Tháng` (`1..12`), `Năm` (`2000..2100`) và `Phòng ban` (`MaPb`). Nếu người dùng là `TP`, hệ thống bỏ qua tham số `maPb` từ trình duyệt và cưỡng bức lọc theo phòng ban mà `TP` đang đứng đầu (`PhongBan.TruongPhong == MaNV`). Nếu là `QL`, cho phép xem toàn hệ thống hoặc lọc theo một phòng ban bất kỳ (hiển thị thêm cột *Phòng ban*).
   - Dữ liệu được tổng hợp bằng cách lấy tập bản ghi **`Phan_Cong` trong tháng làm gốc đối chiếu** với `Lich_Su_Cham_Cong` theo từng nhân viên để tính 7 chỉ tiêu:
     1. *Lượt phân công:* Tổng số ca được phân công trong tháng.
     2. *Lượt đi làm:* Số ca có nhật ký chấm công thuộc một trong 4 trạng thái thực tế đi làm (`OnTime`, `Late`, `EarlyLeave`, `LateAndEarly`).
     3. *Lượt nghỉ phép:* Số ca có nhật ký ở trạng thái `Leave (4)`.
     4. *Lượt thiếu chấm công:* Số ca đã được phân công nhưng không có bất kỳ bản ghi `Lich_Su_Cham_Cong` nào (`!pc.LichSuChamCongs.Any()`).
     5. *Lượt đi muộn:* Số ca có trạng thái `Late` hoặc `LateAndEarly`.
     6. *Lượt về sớm:* Số ca có trạng thái `EarlyLeave` hoặc `LateAndEarly`.
     7. *Tổng giờ làm:* Tổng `SoGioLam` của các ca không phải nghỉ phép.
   - Chức năng `XuatExcel` sinh tệp `ThongKeChamCong_{PhamVi}_Thang{Thang}_{Nam}.xlsx` bao gồm khối thông tin chung (thời điểm xuất, người xuất, tổng hợp toàn phạm vi), bảng dữ liệu chi tiết từng nhân viên có bật bộ lọc tự động (`AutoFilter`) và cố định dòng tiêu đề (`FreezeRows(8)`).

---

## PHẦN 2. SƠ ĐỒ USE CASE & CẤU TRÚC DỮ LIỆU

### 2.1. Hệ thống sơ đồ Use Case (Mã nguồn PlantUML)

#### 2.1.1. Sơ đồ Use Case Tổng quát

```plantuml
@startuml
left to right direction
skinparam packageStyle rectangle
skinparam actorStyle awesome

actor "Nhân viên (NV)" as NV
actor "Trưởng phòng (TP)" as TP
actor "Quản lý (QL)" as QL
actor "Ứng dụng Camera" as CAM

TP --|> NV : kế thừa quyền cá nhân

rectangle "Hệ thống Chấm công Tự động" {
    usecase "UC01: Đăng nhập & Đăng xuất" as UC01
    usecase "UC02: Đổi mật khẩu cá nhân" as UC02
    usecase "UC03: Xem & Cập nhật hồ sơ cá nhân" as UC03
    usecase "UC04: Quản lý tài khoản người dùng" as UC04
    usecase "UC05: Quản lý phòng ban, bổ nhiệm TP & chuyển phòng" as UC05
    usecase "UC06: Xem thông tin phòng ban phụ trách" as UC06
    usecase "UC07: Quản lý nhân sự toàn hệ thống" as UC07
    usecase "UC08: Quản lý dữ liệu vector khuôn mặt" as UC08
    usecase "UC09: Quản lý ca làm & Phân công ca" as UC09
    usecase "UC10: Chấm công tự động bằng khuôn mặt" as UC10
    usecase "UC11: Chấm công vào/ra thủ công theo ca" as UC11
    usecase "UC12: Xem & Chỉnh sửa nhật ký chấm công" as UC12
    usecase "UC13: Xem lịch sử chấm công & Xuất Excel cá nhân" as UC13
    usecase "UC14: Gửi khiếu nại chấm công" as UC14
    usecase "UC15: Xem minh chứng & Duyệt khiếu nại" as UC15
    usecase "UC16: Tạo đơn & Xem lịch sử nghỉ phép cá nhân" as UC16
    usecase "UC17: Duyệt đơn nghỉ phép" as UC17
    usecase "UC18: Thống kê chấm công tháng & Xuất Excel tổng hợp" as UC18
}

' Nhóm quyền của NV (TP kế thừa toàn bộ nhóm này)
NV --> UC01
NV --> UC02
NV --> UC03
NV --> UC13
NV --> UC14
NV --> UC16

' Nhóm quyền quản lý cấp phòng của TP
TP --> UC06
TP --> UC12
TP --> UC15
TP --> UC17
TP --> UC18

' Nhóm quyền của QL
QL --> UC01
QL --> UC02
QL --> UC03
QL --> UC04
QL --> UC05
QL --> UC06
QL --> UC07
QL --> UC08
QL --> UC09
QL --> UC11
QL --> UC12
QL --> UC13
QL --> UC15
QL --> UC17
QL --> UC18

' Tác nhân Camera
CAM --> UC10
@enduml
```

#### 2.1.2. Sơ đồ Use Case Chi tiết 1: Phân hệ Nhân sự – Phòng ban (& Tài khoản)

```plantuml
@startuml
left to right direction
skinparam packageStyle rectangle

actor "Nhân viên (NV)" as NV
actor "Trưởng phòng (TP)" as TP
actor "Quản lý (QL)" as QL

TP --|> NV

rectangle "Phân hệ Quản lý Nhân sự, Phòng ban & Tài khoản" {
    usecase "Đăng nhập hệ thống" as UC_Login
    usecase "Đăng xuất" as UC_Logout
    usecase "Đổi mật khẩu cá nhân" as UC_ChangePwd

    usecase "Xem & Cập nhật hồ sơ cá nhân\n(Không đổi phòng ban)" as UC_SelfProfile
    usecase "Tra cứu danh sách nhân viên" as UC_EmpList
    usecase "Thêm nhân viên mới" as UC_EmpAdd
    usecase "Tự động tạo tài khoản mặc định (NV)" as UC_AutoAcc
    usecase "Cập nhật hồ sơ & Đổi phòng ban nhân viên" as UC_EmpEdit

    usecase "Xem phòng ban mình quản lý" as UC_DeptViewTP
    usecase "Xem danh sách & Chi tiết mọi phòng ban" as UC_DeptViewQL
    usecase "Thêm phòng ban mới" as UC_DeptAdd
    usecase "Cập nhật phòng ban & Bổ nhiệm Trưởng phòng" as UC_DeptEdit
    usecase "Tự động đồng bộ vai trò TP / NV" as UC_SyncRole
    usecase "Chuyển nhân viên sang phòng ban khác" as UC_DeptTransfer
    usecase "Xóa phòng ban trống" as UC_DeptDelete

    usecase "Quản lý danh sách tài khoản" as UC_AccList
    usecase "Khóa / Mở khóa tài khoản" as UC_AccToggle
    usecase "Khôi phục mật khẩu mặc định" as UC_AccReset
}

NV --> UC_Login
NV --> UC_Logout
NV --> UC_ChangePwd
NV --> UC_SelfProfile

TP --> UC_DeptViewTP

QL --> UC_Login
QL --> UC_Logout
QL --> UC_ChangePwd
QL --> UC_SelfProfile
QL --> UC_EmpList
QL --> UC_EmpAdd
QL --> UC_EmpEdit
QL --> UC_DeptViewQL
QL --> UC_DeptAdd
QL --> UC_DeptEdit
QL --> UC_DeptTransfer
QL --> UC_DeptDelete
QL --> UC_AccList
QL --> UC_AccToggle
QL --> UC_AccReset

UC_EmpAdd ..> UC_AutoAcc : <<include>>
UC_DeptEdit ..> UC_SyncRole : <<include>>
@enduml
```

#### 2.1.3. Sơ đồ Use Case Chi tiết 2: Phân hệ Ca làm – Phân công

```plantuml
@startuml
left to right direction
skinparam packageStyle rectangle

actor "Quản lý (QL)" as QL

rectangle "Phân hệ Quản lý Ca làm việc & Phân công ca" {
    usecase "Xem danh mục ca làm việc\n(CA01, CA02, CA03)" as UC_ShiftList
    usecase "Xem chi tiết nhân sự theo ca và ngày" as UC_ShiftDetail
    usecase "Tra cứu danh sách phân công theo ca/ngày" as UC_AssignList
    usecase "Thiết lập phân công ca theo khoảng ngày" as UC_AssignCreate
    usecase "Lọc nhân viên đang hoạt động &\nchưa có ca trong khoảng ngày" as UC_FilterEligible
    usecase "Kiểm tra ràng buộc tối đa 1 ca/người/ngày" as UC_CheckOneShift
}

QL --> UC_ShiftList
QL --> UC_ShiftDetail
QL --> UC_AssignList
QL --> UC_AssignCreate

UC_AssignCreate ..> UC_FilterEligible : <<include>>
UC_AssignCreate ..> UC_CheckOneShift : <<include>>
UC_ShiftList <.. UC_ShiftDetail : <<extend>>
@enduml
```

#### 2.1.4. Sơ đồ Use Case Chi tiết 3: Phân hệ Chấm công – Khuôn mặt

```plantuml
@startuml
left to right direction
skinparam packageStyle rectangle

actor "Quản lý (QL)" as QL
actor "Trưởng phòng (TP)" as TP
actor "Ứng dụng Camera" as CAM

rectangle "Phân hệ Nhận diện Khuôn mặt & Chấm công" {
    usecase "Xem danh sách mẫu khuôn mặt nhân viên" as UC_FaceList
    usecase "Tải ảnh đăng ký khuôn mặt mới" as UC_FaceAdd
    usecase "Xóa vector khuôn mặt" as UC_FaceDel
    usecase "Phát hiện mặt (Haar Cascade) &\nTrích xuất vector 32x32" as UC_ExtractVec

    usecase "Quét khung hình & Nhận diện khuôn mặt\n(Ngưỡng tương đồng >= 75%)" as UC_CamRecog
    usecase "Tự động ghi nhận Chấm vào (Check-in)" as UC_AutoIn
    usecase "Tự động ghi nhận Chấm ra (Check-out)\n& Tính giờ công" as UC_AutoOut

    usecase "Chấm công vào thủ công theo ca" as UC_ManualIn
    usecase "Chấm công ra thủ công theo ca" as UC_ManualOut
    usecase "Tra cứu nhật ký chấm công theo ngày" as UC_LogView
    usecase "Chỉnh sửa trạng thái & Ghi chú chấm công" as UC_LogEdit
    usecase "Tính trạng thái chuyên cần\n(Dung sai muộn 10p, sớm 5p)" as UC_CalcStatus
}

QL --> UC_FaceList
QL --> UC_FaceAdd
QL --> UC_FaceDel
QL --> UC_ManualIn
QL --> UC_ManualOut
QL --> UC_LogView
QL --> UC_LogEdit

TP --> UC_LogView
TP --> UC_LogEdit

CAM --> UC_CamRecog

UC_FaceAdd ..> UC_ExtractVec : <<include>>
UC_CamRecog ..> UC_ExtractVec : <<include>>
UC_CamRecog <.. UC_AutoIn : <<extend>>
UC_CamRecog <.. UC_AutoOut : <<extend>>
UC_AutoIn ..> UC_CalcStatus : <<include>>
UC_AutoOut ..> UC_CalcStatus : <<include>>
UC_ManualIn ..> UC_CalcStatus : <<include>>
UC_ManualOut ..> UC_CalcStatus : <<include>>
@enduml
```

#### 2.1.5. Sơ đồ Use Case Chi tiết 4: Phân hệ Nghỉ phép – Khiếu nại – Thống kê

```plantuml
@startuml
left to right direction
skinparam packageStyle rectangle

actor "Nhân viên (NV)" as NV
actor "Trưởng phòng (TP)" as TP
actor "Quản lý (QL)" as QL

TP --|> NV

rectangle "Phân hệ Nghỉ phép, Khiếu nại & Thống kê Báo cáo" {
    usecase "Xem lịch sử chấm công tháng" as UC_PersonalHist
    usecase "Xuất Excel chấm công cá nhân" as UC_PersonalExcel

    usecase "Gửi khiếu nại chấm công\n(kèm tệp minh chứng)" as UC_CompSubmit
    usecase "Xem danh sách khiếu nại" as UC_CompList
    usecase "Xem tệp minh chứng bảo mật" as UC_CompFile
    usecase "Duyệt / Từ chối khiếu nại" as UC_CompApprove
    usecase "Tự động cập nhật công thành Đúng giờ" as UC_CompSyncLog

    usecase "Tạo đơn xin nghỉ phép" as UC_LeaveCreate
    usecase "Xem danh sách đơn nghỉ phép đã gửi" as UC_LeaveMyList
    usecase "Xem danh sách đơn nghỉ phép cần duyệt" as UC_LeavePendingList
    usecase "Duyệt / Từ chối đơn nghỉ phép" as UC_LeaveApprove
    usecase "Tự động sinh nhật ký Nghỉ phép\ntheo lịch phân công" as UC_LeaveGenLog

    usecase "Xem thống kê chấm công tháng\n(Toàn công ty / Phòng ban)" as UC_StatView
    usecase "Xuất Excel báo cáo thống kê tổng hợp" as UC_StatExcel
}

NV --> UC_PersonalHist
NV --> UC_PersonalExcel
NV --> UC_CompSubmit
NV --> UC_LeaveCreate
NV --> UC_LeaveMyList

TP --> UC_CompList
TP --> UC_CompFile
TP --> UC_CompApprove
TP --> UC_LeavePendingList
TP --> UC_LeaveApprove
TP --> UC_StatView
TP --> UC_StatExcel

QL --> UC_PersonalHist
QL --> UC_PersonalExcel
QL --> UC_CompList
QL --> UC_CompFile
QL --> UC_CompApprove
QL --> UC_LeavePendingList
QL --> UC_LeaveApprove
QL --> UC_StatView
QL --> UC_StatExcel

UC_PersonalHist <.. UC_PersonalExcel : <<extend>>
UC_PersonalHist <.. UC_CompSubmit : <<extend>>
UC_CompList <.. UC_CompFile : <<extend>>
UC_CompApprove ..> UC_CompSyncLog : <<include>>
UC_LeaveApprove ..> UC_LeaveGenLog : <<include>>
UC_StatView <.. UC_StatExcel : <<extend>>
@enduml
```

---

### 2.2. Bảng mô tả Use Case tổng quát

| Mã UC | Tên Use Case | Tác nhân | Mô tả ngắn |
|---|---|---|---|
| **UC01** | Đăng nhập & Đăng xuất | `QL`, `TP`, `NV` | Xác thực thông tin `MaNv`, `MatKhau`, kiểm tra trạng thái tài khoản hoạt động (`TrangThai == 1`), khởi tạo phiên Cookie chứa Claims vai trò và đăng xuất khỏi hệ thống. |
| **UC02** | Đổi mật khẩu cá nhân | `QL`, `TP`, `NV` | Người dùng đang đăng nhập xác nhận mật khẩu hiện tại để thay đổi sang mật khẩu mới và tự động đăng xuất để đăng nhập lại. |
| **UC03** | Xem & Cập nhật hồ sơ cá nhân | `QL`, `TP`, `NV` | Xem chi tiết và chỉnh sửa thông tin cá nhân (họ tên, ngày sinh, giới tính, email, SĐT, địa chỉ); không cho phép `NV` và `TP` tự đổi phòng ban. |
| **UC04** | Quản lý tài khoản người dùng | `QL` | Tìm kiếm, lọc tài khoản theo trạng thái; khóa/mở khóa tài khoản (chặn khóa nếu còn phân công tương lai hoặc tự khóa mình); đặt lại mật khẩu mặc định theo ngày sinh. |
| **UC05** | Quản lý phòng ban, bổ nhiệm TP & chuyển phòng | `QL` | Thêm, sửa, xóa phòng ban trống; bổ nhiệm/thay thế Trưởng phòng (tự động đồng bộ vai trò `TP`/`NV`); điều chuyển nhân viên giữa các phòng ban và cập nhật sĩ số. |
| **UC06** | Xem thông tin phòng ban phụ trách | `QL`, `TP` | Xem thông tin phòng ban và danh sách nhân sự trực thuộc (`QL` xem mọi phòng ban; `TP` chỉ xem được phòng ban mình làm Trưởng phòng). |
| **UC07** | Quản lý nhân sự toàn hệ thống | `QL` | Tra cứu nhân viên theo mã/họ tên/SĐT, thêm nhân viên mới (kèm tự động tạo tài khoản `NV` mặc định), cập nhật hồ sơ và phòng ban của mọi nhân viên. |
| **UC08** | Quản lý dữ liệu vector khuôn mặt | `QL` | Xem danh sách mẫu khuôn mặt của từng nhân viên, tải ảnh chân dung lên để trích xuất vector `1024` chiều lưu vào CSDL hoặc xóa mẫu vector cũ. |
| **UC09** | Quản lý ca làm & Phân công ca | `QL` | Xem danh mục ca làm việc (`CA01`, `CA02`, `CA03`), xem quân số theo ca/ngày và lập lịch phân công ca theo khoảng ngày cho các nhân viên đủ điều kiện. |
| **UC10** | Chấm công tự động bằng khuôn mặt | `Camera` | Thu hình thời gian thực, phát hiện mặt và so khớp vector với ngưỡng `75%`, tự động ghi nhận giờ chấm vào hoặc chấm ra, tính số giờ làm và trạng thái chuyên cần. |
| **UC11** | Chấm công vào/ra thủ công theo ca | `QL` | Chọn ngày và ca làm để thực hiện chấm công vào hoặc chấm công ra hàng loạt cho các nhân viên được phân công trong ca. |
| **UC12** | Xem & Chỉnh sửa nhật ký chấm công | `QL`, `TP` | Tra cứu bảng nhật ký chấm công theo ngày và cập nhật trạng thái/ghi chú chấm công (`QL` toàn công ty; `TP` trong phạm vi phòng ban mình). |
| **UC13** | Xem lịch sử chấm công & Xuất Excel cá nhân | `QL`, `TP`, `NV` | Xem bảng tổng hợp ngày công, giờ làm, số lần đi muộn/về sớm theo tháng của nhân viên (theo phạm vi quyền) và xuất tệp báo cáo Excel cá nhân. |
| **UC14** | Gửi khiếu nại chấm công | `TP`, `NV` | Gửi yêu cầu khiếu nại kèm lý do và tệp ảnh/PDF minh chứng cho một bản ghi chấm công cá nhân đang có sai lệch. |
| **UC15** | Xem minh chứng & Duyệt khiếu nại | `QL`, `TP` | Xem danh sách khiếu nại, truy cập tệp minh chứng bảo mật và phê duyệt (tự động sửa công thành *Đúng giờ*) hoặc từ chối khiếu nại theo phạm vi quyền. |
| **UC16** | Tạo đơn & Xem lịch sử nghỉ phép cá nhân | `TP`, `NV` | Lập đơn xin nghỉ phép theo khoảng ngày (kiểm tra không chồng lấn đơn cũ) và theo dõi trạng thái xử lý các đơn đã gửi. |
| **UC17** | Duyệt đơn nghỉ phép | `QL`, `TP` | Xem danh sách đơn cần duyệt theo thẩm quyền, phê duyệt (tự động tạo các bản ghi nhật ký trạng thái *Nghỉ phép* theo lịch phân công) hoặc từ chối đơn. |
| **UC18** | Thống kê chấm công tháng & Xuất Excel tổng hợp | `QL`, `TP` | Tổng hợp số lượt phân công, đi làm, nghỉ phép, thiếu chấm công, đi muộn, về sớm, tổng giờ làm theo tháng/phòng ban và xuất báo cáo Excel tổng hợp. |

---

### 2.3. Đặc tả chi tiết 7 Use Case trọng tâm

#### 2.3.1. Đặc tả Use Case 1: Đăng nhập (`UC01`)

| Hạng mục | Nội dung đặc tả (`TaiKhoanController.DangNhap`) |
|---|---|
| **Mã & Tên UC** | **UC01 – Đăng nhập hệ thống** |
| **Tác nhân** | `QL`, `TP`, `NV` |
| **Mô tả** | Cho phép người dùng xác thực danh tính bằng mã nhân viên và mật khẩu để khởi tạo phiên làm việc Cookie theo đúng vai trò trong hệ thống Web. |
| **Tiền điều kiện** | Cơ sở dữ liệu `HeThongChamCong` sẵn sàng; người dùng truy cập trang `/TaiKhoan/DangNhap`. |
| **Luồng sự kiện chính** | 1. Người dùng mở giao diện Đăng nhập (`GET /TaiKhoan/DangNhap`).<br>2. Hệ thống hiển thị biểu mẫu yêu cầu nhập Mã nhân viên (`MaNv`) và Mật khẩu (`MatKhau`).<br>3. Người dùng nhập thông tin và gửi biểu mẫu (`POST /TaiKhoan/DangNhap` kèm Anti-Forgery Token).<br>4. Hệ thống kiểm tra tính hợp lệ dữ liệu đầu vào (`ModelState.IsValid`).<br>5. Hệ thống truy vấn bảng `Tai_Khoan` khớp đồng thời `MaNv` và `MatKhau`.<br>6. Hệ thống kiểm tra tài khoản đang ở trạng thái hoạt động (`TrangThai == 1`) và đã được gán vai trò (`!string.IsNullOrWhiteSpace(MaCv)`).<br>7. Hệ thống khởi tạo `ClaimsIdentity` chứa `ClaimTypes.Name = MaNv` và `ClaimTypes.Role = MaCv`, ghi Cookie xác thực qua `HttpContext.SignInAsync`.<br>8. Hệ thống chuyển hướng người dùng tới trang Lịch sử chấm công cá nhân (`/LichSuChamCongCaNhan/Index`). |
| **Luồng ngoại lệ** | - **4a. Thiếu thông tin bắt buộc:** Nếu để trống `MaNv` hoặc `MatKhau`, hệ thống giữ nguyên trang đăng nhập và hiển thị lỗi kiểm tra dữ liệu.<br>- **5a. Sai thông tin xác thực:** Không tìm thấy bản ghi khớp `MaNv` và `MatKhau` $\rightarrow$ báo lỗi *"Tên đăng nhập hoặc mật khẩu không đúng"*.<br>- **6a. Tài khoản bị khóa:** `TrangThai != 1` $\rightarrow$ báo lỗi *"Tài khoản này đã ngừng hoạt động"*.<br>- **6b. Chưa gán vai trò:** `MaCv` bị `null` hoặc rỗng $\rightarrow$ báo lỗi *"Tài khoản chưa được gán chức vụ."*. |
| **Hậu điều kiện** | Cookie xác thực được lưu trên trình duyệt; mọi request tiếp theo được `OnValidatePrincipal` đối chiếu trạng thái `TrangThai == 1` và vai trò `MaCv` trực tiếp với CSDL. |

---

#### 2.3.2. Đặc tả Use Case 2: Quản lý Phòng ban & Bổ nhiệm Trưởng phòng / Chuyển nhân viên (`UC05`)

| Hạng mục | Nội dung đặc tả (`PhongBanController.Them`, `Sua`, `ChuyenNhanVien`, `Xoa`) |
|---|---|
| **Mã & Tên UC** | **UC05 – Quản lý Phòng ban, Bổ nhiệm Trưởng phòng và Chuyển nhân viên** |
| **Tác nhân** | `QL` (Quản lý hệ thống) |
| **Mô tả** | Cho phép `QL` khởi tạo phòng ban mới, cập nhật thông tin và bổ nhiệm/thay đổi Trưởng phòng (đồng bộ vai trò tài khoản), điều chuyển nhân viên giữa các phòng ban và xóa phòng ban rỗng. |
| **Tiền điều kiện** | Người dùng đã đăng nhập với vai trò `QL`. |
| **Luồng sự kiện chính** | **Nhánh A – Thêm phòng ban mới (`Them`):**<br>1. `QL` nhập `MaPb`, `TenPb`, `MoTa` và gửi biểu mẫu.<br>2. Hệ thống chuẩn hóa chuỗi, kiểm tra `MaPb` và `TenPb` chưa tồn tại trong bảng `Phong_Ban`.<br>3. Hệ thống gán `TruongPhong = null`, `Soluong = 0`, lưu bản ghi mới vào `Phong_Ban` và quay về danh sách.<br><br>**Nhánh B – Sửa phòng ban & Bổ nhiệm/Thay đổi Trưởng phòng (`Sua`):**<br>1. `QL` mở trang sửa phòng ban `id`; hệ thống nạp danh sách ứng viên đủ điều kiện làm Trưởng phòng thuộc phòng ban đó.<br>2. `QL` cập nhật `TenPb`, `MoTa`, chọn `TruongPhong` và gửi biểu mẫu.<br>3. Hệ thống kiểm tra tên phòng không trùng với phòng khác và kiểm tra hợp lệ của ứng viên Trưởng phòng (thuộc phòng ban `maPb`, có tài khoản `TrangThai == 1`, vai trò khác `"QL"`, chưa làm Trưởng phòng ở phòng khác).<br>4. Hệ thống mở `Transaction`: nếu thay đổi Trưởng phòng thì hạ vai trò tài khoản Trưởng phòng cũ từ `"TP"` về `"NV"`, nâng vai trò tài khoản Trưởng phòng mới lên `"TP"`, cập nhật `Chuc_Vu.Soluong`, lưu thông tin `Phong_Ban` và đếm lại `Phong_Ban.Soluong` từ bảng `Nhan_Vien`, sau đó `Commit`.<br><br>**Nhánh C – Chuyển nhân viên sang phòng ban khác (`ChuyenNhanVien`):**<br>1. Từ màn hình Chi tiết phòng ban, `QL` chọn nhân viên (`maNv`) và phòng ban đích (`maPbDich`).<br>2. Hệ thống kiểm tra nhân viên tồn tại, phòng đích tồn tại, phòng đích khác phòng hiện tại và nhân viên đó **không đang là Trưởng phòng** của bất kỳ phòng nào.<br>3. Hệ thống mở `Transaction`: cập nhật `NhanVien.MaPb = maPbDich`, đếm lại `Soluong` thực tế cho cả phòng ban cũ và phòng ban đích, lưu thay đổi và `Commit`. |
| **Luồng ngoại lệ** | - **Trùng mã hoặc tên phòng ban:** Báo lỗi *"Mã phòng ban đã tồn tại."* hoặc *"Tên phòng ban đã được sử dụng."*.<br>- **Bỏ trống Trưởng phòng khi phòng đã có người đủ điều kiện:** Báo lỗi *"Phòng ban phải có đúng một trưởng phòng..."*.<br>- **Ứng viên Trưởng phòng không hợp lệ:** Không thuộc phòng ban, tài khoản bị khóa, đang giữ vai trò `"QL"`, hoặc đang quản lý phòng khác $\rightarrow$ từ chối lưu và hiển thị thông báo lỗi tương ứng.<br>- **Chuyển nhân viên đang là Trưởng phòng:** Chặn thao tác và báo lỗi *"Nhân viên ... đang là trưởng phòng. Hãy bổ nhiệm trưởng phòng thay thế trước khi chuyển phòng."*.<br>- **Xóa phòng ban đang có dữ liệu (`Xoa`):** Nếu `NhanViens.Count > 0` hoặc `TruongPhong != null` $\rightarrow$ chặn xóa và thông báo lỗi.<br>- **Lỗi xung đột CSDL (`DbUpdateException`):** Thực hiện `Rollback` giao dịch và thông báo lỗi an toàn. |
| **Hậu điều kiện** | Cơ cấu phòng ban, sĩ số `Phong_Ban.Soluong`, số lượng vai trò `Chuc_Vu.Soluong` và vai trò `Tai_Khoan.MaCv` (`TP`/`NV`) được đồng bộ nhất quán. |

---

#### 2.3.3. Đặc tả Use Case 3: Phân công ca làm (`UC09`)

| Hạng mục | Nội dung đặc tả (`PhanCongController.FormThietLap`, `LuuThietLap`) |
|---|---|
| **Mã & Tên UC** | **UC09 – Thiết lập phân công ca làm việc** |
| **Tác nhân** | `QL` (Quản lý hệ thống) |
| **Mô tả** | Cho phép `QL` gán một ca làm việc cụ thể trong một khoảng ngày liên tục cho một hoặc nhiều nhân viên đang hoạt động mà chưa bị trùng lịch ca. |
| **Tiền điều kiện** | Người dùng đăng nhập vai trò `QL`; danh mục `Ca_Lam_Viec` và hồ sơ `Nhan_Vien` (có `Tai_Khoan.TrangThai == 1`) đã tồn tại. |
| **Luồng sự kiện chính** | 1. `QL` mở biểu mẫu Thiết lập ca làm (`GET /PhanCong/FormThietLap`), chọn `MaCa`, `NgayBatDau`, `NgayKetThuc` để tải danh sách nhân viên khả dụng.<br>2. Hệ thống kiểm tra `NgayBatDau >= Today`, `NgayKetThuc >= NgayBatDau`, `MaCa` hợp lệ, sau đó truy vấn danh sách nhân viên có tài khoản `TrangThai == 1` và chưa có bản ghi nào trong bảng `Phan_Cong` thuộc đoạn `[NgayBatDau, NgayKetThuc]`.<br>3. `QL` tích chọn danh sách nhân viên (`MaNhanViens`) và nhấn Lưu thiết lập (`POST /PhanCong/LuuThietLap`).<br>4. Hệ thống xác thực lại khoảng ngày, sự tồn tại của `MaCa`, danh sách nhân viên không rỗng, và tái kiểm tra toàn bộ nhân viên được chọn vẫn chưa có lịch phân công trong khoảng ngày đó.<br>5. Hệ thống duyệt qua từng nhân viên và từng ngày từ `NgayBatDau` đến `NgayKetThuc` để khởi tạo danh sách đối tượng `PhanCong(Manv, MaCa, NgayLamViec)`.<br>6. Hệ thống ghi hàng loạt vào bảng `Phan_Cong` (`AddRange` & `SaveChanges`) và chuyển hướng về trang danh sách phân công của ca đó. |
| **Luồng ngoại lệ** | - **2a/4a. Ngày không hợp lệ:** `NgayBatDau < DateTime.Today` $\rightarrow$ báo lỗi *"Ngày bắt đầu không được là ngày trong quá khứ."*; `NgayBatDau > NgayKetThuc` $\rightarrow$ báo lỗi *"Ngày kết thúc phải bằng hoặc sau ngày bắt đầu."*.<br>- **4b. Chưa chọn nhân viên:** `MaNhanViens` rỗng $\rightarrow$ báo lỗi *"Vui lòng chọn ít nhất một nhân viên."*.<br>- **4c. Trùng lịch phân công (vi phạm 1 ca/ngày):** Có ít nhất một nhân viên vừa được phân công ca trong khoảng ngày chọn hoặc tài khoản không còn hợp lệ $\rightarrow$ từ chối lưu toàn bộ lô, yêu cầu tải lại danh sách.<br>- **6a. Vi phạm ràng buộc Unique Index `UX_Phan_Cong_Manv_NgayLamViec`:** Bắt `DbUpdateException` và yêu cầu tải lại danh sách. |
| **Hậu điều kiện** | Các bản ghi phân công mới được lưu vào bảng `Phan_Cong`, đảm bảo mỗi nhân viên chỉ có tối đa 1 ca làm việc trong một ngày. |

---

#### 2.3.4. Đặc tả Use Case 4: Chấm công bằng khuôn mặt qua Camera (`UC10`)

| Hạng mục | Nội dung đặc tả (`Camera/Form1.cs` – `CameraForm` & `Service/FaceService.cs`) |
|---|---|
| **Mã & Tên UC** | **UC10 – Chấm công tự động bằng nhận diện khuôn mặt** |
| **Tác nhân** | `Camera` (Ứng dụng WinForms tại trạm chấm công, tương tác với nhân viên đứng trước ống kính) |
| **Mô tả** | Tự động thu nhận hình ảnh từ camera, phát hiện và đối sánh vector khuôn mặt với dữ liệu mẫu để ghi nhận thời gian chấm vào hoặc chấm ra của nhân viên theo ca phân công. |
| **Tiền điều kiện** | Tệp mô hình `models/haarcascade_frontalface_default.xml` tồn tại; thiết bị camera mặc định (`VideoCapture(0)`) hoạt động; CSDL kết nối thông suốt và bảng `Khuon_Mat` đã có dữ liệu vector mẫu của nhân viên. |
| **Luồng sự kiện chính** | 1. Khi khởi động `CameraForm`, hệ thống khởi tạo `FaceService`, tải toàn bộ bản ghi `Khuon_Mat` (kèm `NhanVien`) vào bộ nhớ đệm và bắt đầu đọc luồng video từ `VideoCapture(0)`.<br>2. Mỗi khi nhận khung hình mới (điều tiết tối thiểu `700 ms`/lần và khóa đơn luồng bằng `SemaphoreSlim`), hệ thống chuyển ảnh sang ảnh xám, phát hiện vùng mặt lớn nhất bằng Haar Cascade, chuẩn hóa về `32 × 32` và trích xuất vector `1024` số thực.<br>3. Hệ thống tính độ tương đồng giữa vector mới với tất cả mẫu trong bộ nhớ và chọn mẫu có độ tương đồng cao nhất đạt từ **`75.0%`** trở lên.<br>4. Hệ thống kiểm tra bộ nhớ chống lặp (`_lanDaXuLy`): nếu nhân viên vừa được xử lý cách đó chưa đầy **8 giây** thì bỏ qua khung hình; ngược lại cập nhật mốc thời gian xử lý.<br>5. **Xét Chấm ra (Check-out):** Hệ thống tìm bản ghi `Lich_Su_Cham_Cong` gần nhất của nhân viên có `ThoiGianVaoThucTe != null`, `ThoiGianRaThucTe == null` và `TrangThai != Leave`. Nếu tồn tại và thời điểm hiện tại nằm trong đoạn `[Start + 30 phút, End + 4 giờ]` của ca đó:<br>   - Ghi `ThoiGianRaThucTe = thoiGianCham`, tính `SoGioLam` làm tròn lên nấc `0.5` giờ, tính lại `TrangThai` (dung sai muộn 10 phút, sớm 5 phút), gán `GhiChu = "Chấm công tự động"`, lưu CSDL và hiển thị *"Chấm ra thành công."* màu xanh.<br>6. **Xét Chấm vào (Check-in):** Nếu không thỏa bước 5, hệ thống tìm lịch `Phan_Cong` của nhân viên trong ngày hiện tại có khung giờ thỏa `thoiGianCham ∈ [Start - 10 phút, End]`, chọn ca gần giờ bắt đầu nhất, thêm mới bản ghi `Lich_Su_Cham_Cong` với `ThoiGianVaoThucTe = thoiGianCham`, tính `TrangThai` (`OnTime` hoặc `Late`), gán `GhiChu = "Chấm công tự động"`, lưu CSDL và hiển thị *"Chấm vào thành công."* màu xanh. |
| **Luồng ngoại lệ** | - **1a. Chưa có mẫu khuôn mặt trong CSDL:** Hiển thị cảnh báo *"Chưa có dữ liệu khuôn mặt trong cơ sở dữ liệu."*.<br>- **2a. Không có khuôn mặt trong khung hình:** `FaceService` ném `InvalidOperationException` $\rightarrow$ hiển thị *"Không tìm thấy khuôn mặt trong khung hình."*.<br>- **3a. Độ tương đồng dưới ngưỡng `< 75.0%`:** Hiển thị *"Không nhận diện được nhân viên."*.<br>- **6a. Ngoài khung giờ ca hoặc không có lịch phân công hôm nay:** Hiển thị *"{HoTen}: Hiện không trong thời gian ca được phân công."*.<br>- **6b. Đã hoàn tất cả chấm vào và chấm ra trong ngày:** Nếu quét lại khi vẫn còn trong khung giờ ca của cùng ngày làm việc, khóa chính `(MaNV, NgayLamViec)` của bảng `Lich_Su_Cham_Cong` ngăn ghi trùng bản ghi mới và hệ thống thông báo lỗi nhận diện/lưu trên giao diện. |
| **Hậu điều kiện** | Bản ghi chấm vào hoặc chấm ra được lưu trực tiếp vào bảng `Lich_Su_Cham_Cong` cùng trạng thái chuyên cần và số giờ làm việc thực tế. |

---

#### 2.3.5. Đặc tả Use Case 5: Xem lịch sử chấm công & Xuất Excel (`UC13`)

| Hạng mục | Nội dung đặc tả (`LichSuChamCongCaNhanController.Index`, `XuatExcel`) |
|---|---|
| **Mã & Tên UC** | **UC13 – Xem lịch sử chấm công theo tháng và Xuất báo cáo Excel** |
| **Tác nhân** | `QL`, `TP`, `NV` |
| **Mô tả** | Cho phép tra cứu chi tiết các ca chấm công cùng chỉ số tổng hợp trong tháng của nhân viên theo đúng phạm vi phân quyền và kết xuất thành tệp bảng tính `.xlsx`. |
| **Tiền điều kiện** | Người dùng đã đăng nhập với một trong ba vai trò `QL`, `TP`, `NV`. |
| **Luồng sự kiện chính** | 1. Người dùng truy cập trang Lịch sử chấm công (`/LichSuChamCongCaNhan/Index`) với các tham số lọc tùy chọn `manv`, `thang`, `nam` (mặc định là tháng/năm hiện tại).<br>2. Hệ thống xác định mã nhân viên được phép xem (`LayMaNhanVienCanXem`):<br>   - Nếu là `NV`: luôn lấy mã nhân viên từ phiên đăng nhập (`User.Identity.Name`), bỏ qua mọi mã `manv` truyền trên URL.<br>   - Nếu là `TP`: nạp danh sách chọn gồm các nhân viên cùng `MaPb`; cho phép xem bản thân hoặc nhân viên thuộc cùng phòng ban.<br>   - Nếu là `QL`: nạp danh sách toàn bộ nhân viên công ty; cho phép xem bất kỳ nhân viên nào tồn tại.<br>3. Hệ thống truy vấn bảng `Lich_Su_Cham_Cong` theo `MaNv`, `Month == thang`, `Year == nam`, sắp xếp giảm dần theo `NgayLamViec`.<br>4. Hệ thống tính toán `TongSoNgayCong`, `SoLanDiMuon`, `SoLanVeSom`, `TongSoGioLam` đóng gói vào `LichSuChamCongThangViewModel` và hiển thị lên giao diện.<br>5. Khi người dùng nhấn **Xuất Excel** (`GET /LichSuChamCongCaNhan/XuatExcel`), hệ thống kiểm tra lại quyền `LayMaNhanVienCanXem`, dùng `ClosedXML` khởi tạo `XLWorkbook` với trang tính `Thang_{thang}_{nam}`, đổ dữ liệu 8 cột định dạng chuẩn và trả tệp `ChamCong_{MaNv}_Thang{thang}_{nam}.xlsx` về trình duyệt. |
| **Luồng ngoại lệ** | - **2a. Truy cập trái phép ngoài phạm vi (`Forbid`):** Nếu `TP` truyền `manv` trên URL thuộc phòng ban khác (hoặc `TP` chưa được phân phòng), hoặc `QL` truyền `manv` không tồn tại trong bảng `Nhan_Vien` $\rightarrow$ hệ thống trả về mã phản hồi `403 Forbid`.<br>- **3a. Tháng không có dữ liệu chấm công:** Hiển thị các chỉ số tổng hợp bằng `0` và xuất tệp Excel chỉ chứa phần tiêu đề báo cáo cùng hàng tiêu đề cột. |
| **Hậu điều kiện** | Dữ liệu CSDL không bị thay đổi (truy vấn `AsNoTracking`); người dùng xem được bảng công trên Web hoặc tải về tệp `.xlsx` hợp lệ. |

---

#### 2.3.6. Đặc tả Use Case 6: Gửi & Duyệt khiếu nại chấm công (`UC14` & `UC15`)

| Hạng mục | Nội dung đặc tả (`KhieuNaiController.GuiKhieuNai`, `XemMinhChung`, `DuyetKhieuNai`) |
|---|---|
| **Mã & Tên UC** | **UC14 & UC15 – Gửi khiếu nại và Xem minh chứng / Phê duyệt khiếu nại chấm công** |
| **Tác nhân** | Người gửi: `NV`, `TP` $\mid$ Người duyệt: `TP` (phạm vi phòng ban, trừ đơn của chính mình), `QL` (toàn hệ thống) |
| **Mô tả** | Cho phép người lao động gửi yêu cầu khiếu nại kèm tài liệu minh chứng cho bản ghi chấm công cá nhân, và cho phép cấp quản lý thẩm định, phê duyệt để tự động hiệu chỉnh trạng thái công. |
| **Tiền điều kiện** | Bản ghi chấm công `(MaNV, NgayLamViec, MaCa)` đã tồn tại trong bảng `Lich_Su_Cham_Cong`. |
| **Luồng sự kiện chính** | **Giai đoạn 1 – Gửi khiếu nại (`GuiKhieuNai` - `NV`, `TP`):**<br>1. Từ trang Lịch sử chấm công cá nhân, người dùng mở form khiếu nại của một ngày công, nhập `LyDo` (tối đa 500 ký tự), đính kèm tệp `FileMinhChung` (tùy chọn) và gửi yêu cầu.<br>2. Hệ thống gán cứng `MaNv = User.Identity.Name`, kiểm tra `ModelState`, xác nhận bản ghi `Lich_Su_Cham_Cong` tồn tại và chưa có khiếu nại nào đang chờ duyệt (`TrangThaiDuyet == null`) cho ngày/ca đó.<br>3. Nếu có tệp đính kèm, hệ thống kiểm tra định dạng thuộc `{.jpg, .jpeg, .png, .webp, .pdf}` và dung lượng `<= 10 MB`, lưu tệp vào `App_Data/uploads/khieu-nai/KN_{MaNv}_{yyyy-MM-dd}_{Guid}{ext}` và ghi nhận chuỗi `private:{fileName}`.<br>4. Hệ thống thêm bản ghi mới vào bảng `Khieu_Nai` với `TrangThaiDuyet = null` (*Chờ duyệt*).<br><br>**Giai đoạn 2 – Thẩm định & Duyệt khiếu nại (`Index`, `XemMinhChung`, `DuyetKhieuNai` - `TP`, `QL`):**<br>5. Người duyệt mở danh sách khiếu nại (`TP` chỉ thấy khiếu nại của nhân viên cùng phòng và không thấy đơn của chính mình; `QL` thấy toàn bộ).<br>6. Nếu có minh chứng, người duyệt gọi `XemMinhChung(maKn)` để hệ thống kiểm tra quyền phòng ban và trả luồng tệp vật lý (`PhysicalFile`).<br>7. Người duyệt chọn **Chấp nhận (`dongY = true`)** hoặc **Từ chối (`dongY = false`)** trên khiếu nại đang chờ xử lý:<br>   - Nếu `dongY = true`: gán `TrangThaiDuyet = true`, `NguoiDuyet = User.Identity.Name`, tìm bản ghi `Lich_Su_Cham_Cong` tương ứng cập nhật `TrangThai = 1` (*Đúng giờ*) và nối chuỗi `"Đã duyệt KN #{Makn}"` vào `GhiChu` (giới hạn 255 ký tự).<br>   - Nếu `dongY = false`: gán `TrangThaiDuyet = false`, `NguoiDuyet = User.Identity.Name`.<br>8. Hệ thống lưu toàn bộ thay đổi vào CSDL trong một lần `SaveChanges()`. |
| **Luồng ngoại lệ** | - **2a. Thiếu lý do hoặc không khớp bản ghi chấm công:** Báo lỗi qua `TempData["LoiGuiKhieuNai"]` và quay về trang lịch sử.<br>- **2b. Gửi trùng khiếu nại đang chờ:** Báo lỗi *"Bản ghi chấm công này đã có khiếu nại đang chờ xử lý."*.<br>- **3a. Tệp minh chứng sai định dạng hoặc quá 10 MB:** Báo lỗi *"Minh chứng phải là ảnh hoặc PDF và không vượt quá 10 MB."*.<br>- **7a. Khiếu nại không tồn tại hoặc đã được duyệt/từ chối trước đó:** Báo lỗi *"Khiếu nại này đã được xử lý trước đó."*.<br>- **7b. `TP` cố tình duyệt khiếu nại của phòng khác hoặc của chính mình:** Trả về mã `403 Forbid`. |
| **Hậu điều kiện** | Trạng thái khiếu nại và mã người duyệt được chốt trong bảng `Khieu_Nai`; nếu được chấp nhận, trạng thái bản ghi `Lich_Su_Cham_Cong` được khôi phục về *Đúng giờ* kèm vết ghi chú. |

---

#### 2.3.7. Đặc tả Use Case 7: Tạo & Duyệt đơn nghỉ phép (`UC16` & `UC17`)

| Hạng mục | Nội dung đặc tả (`NghiPhepController.TaoDon`, `DanhSachCanDuyet`, `XuLy`) |
|---|---|
| **Mã & Tên UC** | **UC16 & UC17 – Tạo đơn xin nghỉ phép và Phê duyệt đơn nghỉ phép** |
| **Tác nhân** | Người tạo đơn: `NV`, `TP` $\mid$ Người duyệt đơn: `TP` (nhân viên cùng phòng, trừ bản thân), `QL` (toàn hệ thống) |
| **Mô tả** | Cho phép nhân viên và Trưởng phòng đăng ký nghỉ phép theo khoảng ngày và cho phép cấp có thẩm quyền phê duyệt để tự động ghi nhận trạng thái *Nghỉ phép* vào lịch sử chấm công. |
| **Tiền điều kiện** | Người tạo đơn đăng nhập vai trò `NV` hoặc `TP`; để đơn được duyệt đồng ý, nhân viên phải đã được phân công ca trong khoảng ngày xin nghỉ và chưa phát sinh chấm công thực tế. |
| **Luồng sự kiện chính** | **Giai đoạn 1 – Tạo đơn nghỉ phép (`TaoDon` - `NV`, `TP`):**<br>1. Người dùng mở biểu mẫu Tạo đơn (`GET /NghiPhep/TaoDon`), nhập `NgayBatDau`, `NgayKetThuc` và `LyDo` (tối đa 255 ký tự) rồi gửi đơn.<br>2. Hệ thống kiểm tra `NgayKetThuc >= NgayBatDau` và `ModelState.IsValid`.<br>3. Hệ thống kiểm tra trong bảng `DonNghiPhep` không tồn tại đơn nào của nhân viên đó đang ở trạng thái *Chờ duyệt (`null` hoặc `0`)* hoặc *Đã duyệt (`1`)* có khoảng thời gian giao với `[NgayBatDau, NgayKetThuc]`.<br>4. Hệ thống tự động cấp mã `MaDonNghi` 5 chữ số chưa sử dụng (`"00001".."99999"`), gán `TrangThai = 0` (*Chờ duyệt*), `NgayGui = Today` và lưu vào bảng `DonNghiPhep`.<br><br>**Giai đoạn 2 – Phê duyệt đơn nghỉ phép (`DanhSachCanDuyet`, `XuLy` - `TP`, `QL`):**<br>5. Người duyệt mở danh sách đơn cần duyệt (`TP` chỉ thấy đơn của nhân viên cùng `MaPb` và khác mã của chính mình; `QL` thấy toàn bộ đơn).<br>6. Người duyệt gửi quyết định xử lý (`POST /NghiPhep/XuLy`) với mã đơn `id` và lựa chọn `dongY`:<br>   - Nếu **Đồng ý (`dongY = true`)**: Hệ thống truy vấn danh sách `Phan_Cong` của nhân viên trong đoạn `[NgayBatDau, NgayKetThuc]`, kiểm tra có ít nhất 1 ca phân công, không có ngày nào bị phân nhiều ca, và chưa có bản ghi `Lich_Su_Cham_Cong` nào trong khoảng ngày đó. Tiếp theo, với mỗi bản ghi `Phan_Cong`, hệ thống tạo một bản ghi `Lich_Su_Cham_Cong` với `TrangThai = 4` (*Nghỉ phép*), giờ vào/ra/số giờ làm = `null`, `GhiChu = "Nghỉ phép theo đơn " + MaDonNghi`, đồng thời cập nhật đơn `TrangThai = 1` (*Đã duyệt*).<br>   - Nếu **Từ chối (`dongY = false`)**: Cập nhật đơn `TrangThai = 2` (*Từ chối*).<br>7. Hệ thống gán `NguoiDuyet = User.Identity.Name` và lưu thay đổi vào CSDL. |
| **Luồng ngoại lệ** | - **2a. Ngày kết thúc trước ngày bắt đầu:** Báo lỗi *"Ngày kết thúc phải bằng hoặc sau ngày bắt đầu."*.<br>- **3a. Trùng khoảng ngày nghỉ với đơn cũ:** Báo lỗi *"Khoảng ngày này đã có đơn đang chờ hoặc đã được duyệt."*.<br>- **6a. Đơn đã xử lý trước đó:** `TrangThai != null && TrangThai != 0` $\rightarrow$ báo lỗi *"Đơn nghỉ phép này đã được xử lý."*.<br>- **6b. `TP` duyệt đơn ngoài thẩm quyền hoặc tự duyệt đơn của mình:** Trả về mã `403 Forbid`.<br>- **6c. Chưa có lịch phân công trong khoảng xin nghỉ (khi duyệt Đồng ý):** Báo lỗi *"Không có ngày được phân công trong khoảng nghỉ này."*.<br>- **6d. Đã có dữ liệu chấm công trong khoảng xin nghỉ (khi duyệt Đồng ý):** Báo lỗi *"Khoảng nghỉ đã có bản ghi chấm công nên không thể duyệt."*. |
| **Hậu điều kiện** | Đơn nghỉ phép được cập nhật trạng thái (`1` – Đã duyệt hoặc `2` – Từ chối) kèm người duyệt; nếu duyệt đồng ý, các ngày có ca phân công được điền sẵn bản ghi *Nghỉ phép* trong bảng `Lich_Su_Cham_Cong`. |

---

### 2.4. Cấu trúc dữ liệu gắn với 7 Use Case chi tiết

Mục này đặc tả chi tiết cấu trúc dữ liệu **Đầu vào** (các lớp trong `Models/`, `ViewModels/` và tham số Action) cùng dữ liệu **Đầu ra** (các bảng CSDL trong `docs/schema.md` bị tác động, ViewModel hiển thị hoặc tệp kết xuất) của 7 Use Case trọng tâm.

#### 2.4.1. UC01 – Đăng nhập hệ thống

- **Dữ liệu Đầu vào (`Models/TaiKhoan.cs`):**

| Nguồn lớp / Tham số | Tên trường | Kiểu dữ liệu C# | Kiểu cột SQL | Ràng buộc Validation & Nghiệp vụ |
|---|---|---|---|---|
| `TaiKhoan` | `MaNv` | `string` | `varchar(5)` | `[Required(ErrorMessage = "Vui long nhap tai khoan")]`, khóa chính bảng `Tai_Khoan`. |
| `TaiKhoan` | `MatKhau` | `string` | `varchar(20)` | `[Required(ErrorMessage = "Vui lonh nhap mat khau")]`, đối chiếu khớp chính xác với cột `MatKhau`. |

- **Dữ liệu Đầu ra:**

| Thành phần Đầu ra | Chi tiết tác động / Kết quả |
|---|---|
| **Bảng CSDL truy vấn** | **Đọc (`SELECT`)** bảng `Tai_Khoan` (`MaNV`, `MatKhau`, `MaCV`, `TrangThai`). Kiểm tra `TrangThai == 1` và `MaCV` khác rỗng. |
| **Phiên xác thực & Điều hướng** | Phát hành HTTP-only Authentication Cookie chứa `ClaimTypes.Name = MaNv` và `ClaimTypes.Role = MaCv`; điều hướng HTTP `302` tới `/LichSuChamCongCaNhan/Index`. |

---

#### 2.4.2. UC05 – Quản lý Phòng ban, Bổ nhiệm Trưởng phòng & Chuyển nhân viên

- **Dữ liệu Đầu vào (`Models/PhongBan.cs` & Tham số Action):**

| Nguồn lớp / Action | Tên trường / Tham số | Kiểu dữ liệu C# | Kiểu cột SQL | Ràng buộc Validation & Nghiệp vụ |
|---|---|---|---|---|
| `PhongBan` (`Them`, `Sua`) | `MaPb` | `string` | `varchar(5)` | `[Required]`, `[StringLength(5)]`; duy nhất khi thêm mới; không cho sửa từ form khi cập nhật (`duLieuGuiLen.MaPb = id.Trim()`). |
| `PhongBan` (`Them`, `Sua`) | `TenPb` | `string` | `nvarchar(100)` | `[Required]`, `[StringLength(100)]`; kiểm tra không trùng `TenPb` với phòng ban khác. |
| `PhongBan` (`Them`, `Sua`) | `MoTa` | `string?` | `nvarchar(255)` | `[StringLength(255)]`, cho phép để trống (`null`). |
| `PhongBan` (`Sua`) | `TruongPhong` | `string?` | `varchar(5)` | Phải chọn khi phòng đã có TP hoặc có ứng viên; ứng viên phải có `NhanVien.MaPb == MaPb`, `TaiKhoan.TrangThai == 1`, `TaiKhoan.MaCv != "QL"`, và không vi phạm Unique Index `UX_Phong_Ban_TruongPhong`. |
| Action `ChuyenNhanVien` | `maNv`, `maPbDich`, `returnMaPb` | `string`, `string`, `string?` | `varchar(5)` | `maNv` và `maPbDich` bắt buộc tồn tại, khác phòng hiện tại; nhân viên không được đang giữ chức `TruongPhong` ở bất kỳ phòng nào. |
| Action `Xoa` | `id` | `string` | `varchar(5)` | Phòng ban phải tồn tại, `NhanViens.Count == 0` và `TruongPhong == null`. |

- **Dữ liệu Đầu ra:**

| Thành phần Đầu ra | Chi tiết tác động / Kết quả |
|---|---|
| **Bảng `Phong_Ban`** | **Thêm / Cập nhật / Xóa** bản ghi (`MaPB`, `TenPB`, `MoTa`, `TruongPhong`, `Soluong`). Đồng bộ lại cột `Soluong` bằng `COUNT(*)` thực tế từ `Nhan_Vien`. |
| **Bảng `Nhan_Vien`** | **Cập nhật** cột `MaPB` của nhân viên được điều chuyển phòng ban. |
| **Bảng `Tai_Khoan` & `Chuc_Vu`** | Khi đổi Trưởng phòng: **Cập nhật** `Tai_Khoan.MaCV` của Trưởng phòng cũ về `"NV"`, Trưởng phòng mới lên `"TP"`, và tăng/giảm cột `Chuc_Vu.Soluong` tương ứng. |
| **Giao diện kết quả** | Hiển thị `TempData["ThongBao"]` hoặc `TempData["Loi"]` trên các View `PhongBan/Index` và `PhongBan/ChiTiet`. |

---

#### 2.4.3. UC09 – Phân công ca làm việc

- **Dữ liệu Đầu vào (`ViewModels/ThietLapCaLamViewModel.cs`):**

| Nguồn lớp | Tên trường | Kiểu dữ liệu C# | Ràng buộc Validation & Nghiệp vụ |
|---|---|---|---|
| `ThietLapCaLamViewModel` | `MaCa` | `string?` | `[Required(ErrorMessage = "Vui lòng chọn ca làm.")]`, phải tồn tại trong bảng `Ca_Lam_Viec` (`varchar(5)`). |
| `ThietLapCaLamViewModel` | `NgayBatDau` | `DateTime?` | `[Required]`, `[DataType(DataType.Date)]`; bắt buộc `NgayBatDau.Value.Date >= DateTime.Today`. |
| `ThietLapCaLamViewModel` | `NgayKetThuc` | `DateTime?` | `[Required]`, `[DataType(DataType.Date)]`; bắt buộc `NgayKetThuc.Value.Date >= NgayBatDau.Value.Date`. |
| `ThietLapCaLamViewModel` | `MaNhanViens` | `List<string>` | Phải có ít nhất 1 mã nhân viên sau khi lọc trùng; mọi nhân viên được chọn phải có `TaiKhoan.TrangThai == 1` và chưa có bản ghi `Phan_Cong` nào trong đoạn `[NgayBatDau, NgayKetThuc]`. |

- **Dữ liệu Đầu ra:**

| Thành phần Đầu ra | Chi tiết tác động / Kết quả |
|---|---|
| **Bảng `Phan_Cong`** | **Thêm mới hàng loạt (`INSERT`)** các bản ghi `(Manv, MaCa, NgayLamViec)` kiểu `(varchar(5), varchar(5), date)`, tuân thủ khóa chính ghép `(Manv, MaCa, NgayLamViec)` và Unique Index `UX_Phan_Cong_Manv_NgayLamViec` `(Manv, NgayLamViec)`. |
| **Giao diện kết quả** | Điều hướng về `PhanCong/Index` hiển thị danh sách nhân sự theo ca và ngày bắt đầu kèm `TempData["ThongBao"]`. |

---

#### 2.4.4. UC10 – Chấm công bằng khuôn mặt qua ứng dụng Camera

- **Dữ liệu Đầu vào (Thiết bị thu hình & Dữ liệu đối chiếu trong CSDL):**

| Nguồn dữ liệu | Tên trường / Đối tượng | Kiểu dữ liệu | Ràng buộc Validation & Nghiệp vụ |
|---|---|---|---|
| Luồng `VideoCapture(0)` | `khungHinh` | `Emgu.CV.Mat` | Khung hình không rỗng (`!khungHinh.IsEmpty`), lấy mẫu tối thiểu mỗi `700 ms`, phải phát hiện được ít nhất 1 khuôn mặt kích thước tối thiểu `30 × 30` pixel qua Haar Cascade. |
| `FaceService` | `vectorMoi` | `string` (JSON `float[1024]`) | Mảng 1024 giá trị cường độ xám chuẩn hóa `[0..1]`; độ tương đồng lớn nhất với tập mẫu `Khuon_Mat.Vector` phải đạt `>= 75.0%`; thời gian cách lần chấm trước của cùng `MaNv` tối thiểu `8 giây`. |
| `Phan_Cong` & `Ca_Lam_Viec` | `Manv`, `MaCa`, `NgayLamViec`, `GioBatDau`, `GioKetThuc` | `string`, `DateOnly`, `TimeOnly` | Chấm ra hợp lệ trong `[Start + 30 phút, End + 4 giờ]`; Chấm vào hợp lệ trong `[Start - 10 phút, End]` (tự cộng +1 ngày cho `End` nếu ca qua đêm `GioKetThuc <= GioBatDau`). |

- **Dữ liệu Đầu ra:**

| Thành phần Đầu ra | Chi tiết tác động / Kết quả |
|---|---|
| **Bảng `Lich_Su_Cham_Cong`** | - **Khi Chấm vào (`INSERT`):** Ghi `MaNV` (`varchar(5)`), `NgayLamViec` (`date`), `MaCa` (`varchar(5)`), `ThoiGianVaoThucTe` (`datetime`), `TrangThai` (`1` = Đúng giờ hoặc `2` = Đi muộn), `GhiChu = "Chấm công tự động"`.<br>- **Khi Chấm ra (`UPDATE`):** Cập nhật bản ghi mở với `ThoiGianRaThucTe` (`datetime`), `SoGioLam` (`decimal(5,1)`, làm tròn lên bội số `0.5`), `TrangThai` (`1`, `2`, `3` hoặc `5`), `GhiChu = "Chấm công tự động"`. |
| **Giao diện WinForms `CameraForm`** | Hiển thị video trực tiếp trên `CameraPic`; cập nhật các nhãn `lblNhanVien`, `lblCaLam` (ĐÃ CHẤM VÀO / ĐÃ CHẤM RA), `lblDoTuongDong` (`%`) và `lblThongBao` theo mã màu trạng thái. |

---

#### 2.4.5. UC13 – Xem lịch sử chấm công & Xuất Excel

- **Dữ liệu Đầu vào (Query String trên Action `Index` & `XuatExcel`):**

| Tham số URL | Kiểu dữ liệu C# | Ràng buộc Validation & Nghiệp vụ |
|---|---|---|
| `manv` | `string?` | Tùy chọn. Với `NV`: bị bỏ qua, luôn gán bằng `User.Identity.Name`. Với `TP`: chỉ hợp lệ nếu thuộc cùng `MaPb` với `TP`. Với `QL`: phải tồn tại trong `Nhan_Vien`. |
| `thang` | `int?` | Tùy chọn; mặc định `DateTime.Now.Month`. |
| `nam` | `int?` | Tùy chọn; mặc định `DateTime.Now.Year`. |

- **Dữ liệu Đầu ra (`ViewModels/LichSuChamCongThangViewModel.cs` & Tệp Excel):**

| Thành phần Đầu ra | Cấu trúc dữ liệu chi tiết |
|---|---|
| **Bảng CSDL truy vấn** | **Đọc (`SELECT`)** bảng `Nhan_Vien` và `Lich_Su_Cham_Cong` theo `(MaNV, Thang, Nam)`. |
| **`LichSuChamCongThangViewModel`** | Gồm: `MaNv` (`string`), `HoTen` (`string`), `Thang` (`int`), `Nam` (`int`), `TongSoNgayCong` (`int`), `SoLanDiMuon` (`int`), `SoLanVeSom` (`int`), `TongSoGioLam` (`decimal`), và `DanhSachChamCong` (`List<LichSuChamCong>`). |
| **Tệp Excel xuất ra (`.xlsx`)** | Tên tệp: `ChamCong_{MaNv}_Thang{thang}_{nam}.xlsx` (`application/vnd.openxmlformats-officedocument.spreadsheetml.sheet`), gồm 1 sheet `Thang_{thang}_{nam}` với 8 cột: `STT` $\mid$ `Ngày làm việc (dd/MM/yyyy)` $\mid$ `Ca làm` $\mid$ `Giờ vào (HH:mm:ss)` $\mid$ `Giờ ra (HH:mm:ss)` $\mid$ `Số giờ làm` $\mid$ `Trạng thái` $\mid$ `Ghi chú`. *(Ngoài ra ở cấp đơn vị, `ThongKeController.XuatExcel` xuất tệp tổng hợp `ThongKeChamCong_{PhamVi}_Thang{Thang}_{Nam}.xlsx` dựa trên `ThongKeViewModel` gồm 9–10 cột tổng hợp theo từng nhân viên).* |

---

#### 2.4.6. UC14 & UC15 – Gửi & Duyệt khiếu nại chấm công

- **Dữ liệu Đầu vào (`ViewModels/GuiKhieuNaiViewModel.cs` & Tham số Action duyệt):**

| Nguồn lớp / Action | Tên trường / Tham số | Kiểu dữ liệu C# | Ràng buộc Validation & Nghiệp vụ |
|---|---|---|---|
| `GuiKhieuNaiViewModel` | `MaNv` | `string` | `[Required]`; Controller luôn ghi đè bằng `User.Identity.Name` để chống giả mạo danh tính. |
| `GuiKhieuNaiViewModel` | `NgayChamCong` | `DateOnly` | `[Required]`; cùng với `MaNv` và `MaCa` phải khớp một bản ghi có thật trong `Lich_Su_Cham_Cong` và chưa có khiếu nại đang chờ duyệt. |
| `GuiKhieuNaiViewModel` | `MaCa` | `string` | `[Required]` (`varchar(5)`). |
| `GuiKhieuNaiViewModel` | `LyDo` | `string` | `[Required(ErrorMessage = "Vui lòng nhập lý do khiếu nại.")]`, `[StringLength(500)]`. |
| `GuiKhieuNaiViewModel` | `FileMinhChung` | `IFormFile?` | Không bắt buộc; nếu có phải có kích thước `> 0` và `<= 10 MB`, phần mở rộng thuộc `{.jpg, .jpeg, .png, .webp, .pdf}`. |
| Action `XemMinhChung` | `maKn` | `int` | Mã khiếu nại phải tồn tại, có `MinhChung` khác rỗng và thuộc phạm vi phòng ban người xem (`TP`) hoặc `QL`. |
| Action `DuyetKhieuNai` | `maKn`, `dongY` | `int`, `bool` | Khiếu nại tồn tại, đang ở trạng thái chờ (`TrangThaiDuyet == null`); nếu người duyệt là `TP` thì người gửi phải cùng `MaPb` và khác mã của chính `TP`. |

- **Dữ liệu Đầu ra:**

| Thành phần Đầu ra | Chi tiết tác động / Kết quả |
|---|---|
| **Hệ thống tệp (`App_Data`)** | Lưu tệp minh chứng tại `App_Data/uploads/khieu-nai/KN_{MaNv}_{yyyy-MM-dd}_{Guid}{ext}` (không công khai qua static files); trả luồng `PhysicalFile` có kiểm tra quyền khi gọi `XemMinhChung`. |
| **Bảng `Khieu_Nai`** | - **Khi gửi (`INSERT`):** Lưu `Manv` (`varchar(5)`), `NgayLamViec` (`date`), `Maca` (`varchar(5)`), `LyDo` (`nvarchar(MAX)`), `MinhChung` (`nvarchar(255)` dạng `private:...`), `TrangThaiDuyet = null`, sinh tự động khóa chính `Makn` (`int IDENTITY`).<br>- **Khi duyệt (`UPDATE`):** Cập nhật `TrangThaiDuyet` (`bit`: `1/true` = Chấp nhận, `0/false` = Từ chối) và `NguoiDuyet` (`varchar(5)`). |
| **Bảng `Lich_Su_Cham_Cong`** | **Cập nhật (`UPDATE`)** khi `dongY == true`: đặt `TrangThai = 1` (*Đúng giờ*) và nối chuỗi `"Đã duyệt KN #{Makn}"` vào cột `GhiChu` (`nvarchar(255)`). |

---

#### 2.4.7. UC16 & UC17 – Tạo & Duyệt đơn nghỉ phép

- **Dữ liệu Đầu vào (`ViewModels/TaoDonNghiPhepViewModel.cs` & Tham số Action xử lý):**

| Nguồn lớp / Action | Tên trường / Tham số | Kiểu dữ liệu C# | Ràng buộc Validation & Nghiệp vụ |
|---|---|---|---|
| `TaoDonNghiPhepViewModel` | `NgayBatDau` | `DateOnly?` | `[Required(ErrorMessage = "Vui lòng chọn ngày bắt đầu.")]`, `[DataType(DataType.Date)]`. |
| `TaoDonNghiPhepViewModel` | `NgayKetThuc` | `DateOnly?` | `[Required(ErrorMessage = "Vui lòng chọn ngày kết thúc.")]`, `[DataType(DataType.Date)]`; bắt buộc `NgayKetThuc >= NgayBatDau`; khoảng ngày không giao với đơn đang chờ hoặc đã duyệt của cùng `MaNv`. |
| `TaoDonNghiPhepViewModel` | `LyDo` | `string` | `[Required(ErrorMessage = "Vui lòng nhập lý do nghỉ.")]`, `[StringLength(255, ErrorMessage = "Lý do không được vượt quá 255 ký tự.")]`. |
| Action `XuLy` | `id`, `dongY` | `string`, `bool` | `id` (`MaDonNghi`, `varchar(5)`) phải tồn tại và đang ở trạng thái chờ (`TrangThai == null || TrangThai == 0`); `TP` chỉ xử lý đơn của nhân viên cùng `MaPb` và khác bản thân; nếu `dongY == true` phải có `Phan_Cong` (tối đa 1 ca/ngày) và chưa có `Lich_Su_Cham_Cong` trong khoảng nghỉ. |

- **Dữ liệu Đầu ra:**

| Thành phần Đầu ra | Chi tiết tác động / Kết quả |
|---|---|
| **Bảng `DonNghiPhep`** | - **Khi tạo đơn (`INSERT`):** Sinh `MaDonNghi` (`varchar(5)` dạng `"00001"`), lưu `MaNV` (`varchar(5)`), `NgayBatDau` (`date`), `NgayKetThuc` (`date`), `LyDo` (`nvarchar(255)`), `TrangThai = 0` (`bigint`), `NguoiDuyet = null`, `NgayGui = Today` (`date`).<br>- **Khi duyệt (`UPDATE`):** Cập nhật `TrangThai = 1` (*Đã duyệt*) hoặc `2` (*Từ chối*), và `NguoiDuyet` (`varchar(5)`). |
| **Bảng `Lich_Su_Cham_Cong`** | **Thêm mới (`INSERT`)** khi `dongY == true`: với mỗi ngày có lịch trong `Phan_Cong` thuộc khoảng nghỉ, tạo 1 bản ghi `(MaNV, NgayLamViec, MaCa)` với `ThoiGianVaoThucTe = null`, `ThoiGianRaThucTe = null`, `SoGioLam = null`, `TrangThai = 4` (`AttendanceStatus.Leave`), `GhiChu = "Nghỉ phép theo đơn {MaDonNghi}"`. |
| **Giao diện kết quả** | Hiển thị danh sách đơn cá nhân tại `NghiPhep/Index` hoặc danh sách phê duyệt tại `NghiPhep/DanhSachCanDuyet` kèm thông báo kết quả xử lý. |
