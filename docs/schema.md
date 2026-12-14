# Database Schema: HeThongChamCong

## Ca_Lam_Viec

| Column | Type | Length/Precision | Nullable | PK | Identity |
|---|---|---|---|---|---|
| MaCa | varchar | 5 | NO | PK |  |
| GioBatDau | time | 5 | NO |  |  |
| GioKetThuc | time | 5 | NO |  |  |

## Chuc_Vu

| Column | Type | Length/Precision | Nullable | PK | Identity |
|---|---|---|---|---|---|
| MaCV | varchar | 5 | NO | PK |  |
| ChucVu | nvarchar | 50 | NO |  |  |
| Soluong | int | 4 | YES |  |  |

## DonNghiPhep

| Column | Type | Length/Precision | Nullable | PK | Identity |
|---|---|---|---|---|---|
| MaDonNghi | varchar | 5 | NO | PK |  |
| MaNV | varchar | 5 | NO |  |  |
| NgayBatDau | date | 3 | NO |  |  |
| NgayKetThuc | date | 3 | NO |  |  |
| LyDo | nvarchar | 255 | NO |  |  |
| TrangThai | bigint | 8 | YES |  |  |
| NguoiDuyet | varchar | 5 | YES |  |  |
| NgayGui | date | 3 | NO |  |  |

**Foreign Keys:**
- `FK_DonNghiPhep_Nhan_Vien`: `NguoiDuyet` -> `Nhan_Vien.MaNV`
- `FK_DonNghiPhep_Nhan_Vien1`: `MaNV` -> `Nhan_Vien.MaNV`

## Khieu_Nai

| Column | Type | Length/Precision | Nullable | PK | Identity |
|---|---|---|---|---|---|
| Makn | int | 4 | NO | PK | YES |
| Manv | varchar | 5 | NO |  |  |
| NgayLamViec | date | 3 | NO |  |  |
| Maca | varchar | 5 | NO |  |  |
| LyDo | nvarchar | MAX | NO |  |  |
| MinhChung | nvarchar | 255 | YES |  |  |
| TrangThaiDuyet | bit | 1 | YES |  |  |
| NguoiDuyet | varchar | 5 | YES |  |  |

**Foreign Keys:**
- `FK_Khieu_Nai_Lich_Su_Cham_Cong`: `Manv` -> `Lich_Su_Cham_Cong.MaNV`
- `FK_Khieu_Nai_Lich_Su_Cham_Cong`: `NgayLamViec` -> `Lich_Su_Cham_Cong.NgayLamViec`
- `FK_Khieu_Nai_Nhan_Vien`: `Manv` -> `Nhan_Vien.MaNV`
- `FK_Khieu_Nai_Nhan_Vien1`: `NguoiDuyet` -> `Nhan_Vien.MaNV`

## Khuon_Mat

| Column | Type | Length/Precision | Nullable | PK | Identity |
|---|---|---|---|---|---|
| MaVector | int | 4 | NO | PK | YES |
| MaNV | varchar | 5 | NO |  |  |
| Vector | nvarchar | MAX | NO |  |  |
| NgayTao | datetime | 8 | NO |  |  |

## Lich_Su_Cham_Cong

| Column | Type | Length/Precision | Nullable | PK | Identity |
|---|---|---|---|---|---|
| MaNV | varchar | 5 | NO | PK |  |
| NgayLamViec | date | 3 | NO | PK |  |
| ThoiGianVaoThucTe | datetime | 8 | YES |  |  |
| ThoiGianRaThucTe | datetime | 8 | YES |  |  |
| SoGioLam | decimal | 5,1 | YES |  |  |
| MaCa | varchar | 5 | NO |  |  |
| GhiChu | nvarchar | 255 | YES |  |  |
| TrangThai | int | 4 | YES |  |  |

**Foreign Keys:**
- `FK_Lich_Su_Cham_Cong_Phan_Cong_Ca`: `MaNV` -> `Phan_Cong.Manv`
- `FK_Lich_Su_Cham_Cong_Phan_Cong_Ca`: `MaCa` -> `Phan_Cong.MaCa`
- `FK_Lich_Su_Cham_Cong_Phan_Cong_Ca`: `NgayLamViec` -> `Phan_Cong.NgayLamViec`
- `FK_Lich_Su_Cham_Cong_TrangThaiChamCong`: `TrangThai` -> `TrangThaiChamCong.MaTrangThai`

## Nhan_Vien

| Column | Type | Length/Precision | Nullable | PK | Identity |
|---|---|---|---|---|---|
| MaNV | varchar | 5 | NO | PK |  |
| HoTen | nvarchar | 50 | NO |  |  |
| NgaySinh | datetime | 8 | NO |  |  |
| Email | nvarchar | 50 | NO |  |  |
| DiaChi | nvarchar | 70 | YES |  |  |
| SDT | varchar | 10 | NO |  |  |
| GioiTinh | nvarchar | 5 | YES |  |  |
| MaPB | varchar | 5 | YES |  |  |

## Phan_Cong

| Column | Type | Length/Precision | Nullable | PK | Identity |
|---|---|---|---|---|---|
| Manv | varchar | 5 | NO | PK |  |
| MaCa | varchar | 5 | NO | PK |  |
| NgayLamViec | date | 3 | NO | PK |  |

**Foreign Keys:**
- `FK_Phan_Cong_Ca_Nhan_Vien`: `Manv` -> `Nhan_Vien.MaNV`
- `FK_PhanCong_CaLamViec`: `MaCa` -> `Ca_Lam_Viec.MaCa`

**Unique Indexes:**
- `UX_Phan_Cong_Manv_NgayLamViec`: (Manv, NgayLamViec)

## Phong_Ban

| Column | Type | Length/Precision | Nullable | PK | Identity |
|---|---|---|---|---|---|
| MaPB | varchar | 5 | NO | PK |  |
| TenPB | nvarchar | 100 | NO |  |  |
| MoTa | nvarchar | 255 | YES |  |  |
| TruongPhong | varchar | 5 | YES |  |  |
| Soluong | int | 4 | YES |  |  |

## sysdiagrams

| Column | Type | Length/Precision | Nullable | PK | Identity |
|---|---|---|---|---|---|
| name | sysname | 256 | NO |  |  |
| principal_id | int | 4 | NO |  |  |
| diagram_id | int | 4 | NO | PK | YES |
| version | int | 4 | YES |  |  |
| definition | varbinary | MAX | YES |  |  |

**Unique Indexes:**
- `UK_principal_name`: (principal_id, name)

## Tai_Khoan

| Column | Type | Length/Precision | Nullable | PK | Identity |
|---|---|---|---|---|---|
| MaNV | varchar | 5 | NO | PK |  |
| MatKhau | varchar | 20 | NO |  |  |
| MaCV | varchar | 5 | YES |  |  |
| TrangThai | int | 4 | YES |  |  |

**Foreign Keys:**
- `FK_Tai_Khoan_Nhan_Vien`: `MaCV` -> `Chuc_Vu.MaCV`
- `FK_Tai_Khoan_Nhan_Vien1`: `MaNV` -> `Nhan_Vien.MaNV`

## TrangThaiChamCong

| Column | Type | Length/Precision | Nullable | PK | Identity |
|---|---|---|---|---|---|
| MaTrangThai | int | 4 | NO | PK |  |
| TrangThai | nvarchar | 50 | NO |  |  |

