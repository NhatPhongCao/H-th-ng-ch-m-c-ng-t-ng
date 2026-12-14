/*
    Du lieu mau de thu nghiem cham cong va thong ke.

    Chi chay tren ban sao thu nghiem co ten HeThongChamCong_ThuNghiem.
    Script khong xoa du lieu cu. Moi lan chay se tao cac ma Z... moi.

    Cac truong hop:
      - Dung gio, dung nguong tre 10 phut, tre 11 phut.
      - Ve som, vua tre vua ve som.
      - Don nghi duoc duyet va tao dong cham cong nghi phep.
      - Phan cong khong co lich su cham cong.
      - Don cho duyet va don bi tu choi khong duoc tinh la nghi phep.
      - Hai phong ban de kiem tra pham vi cua truong phong.
*/

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF DB_NAME() <> N'HeThongChamCong_ThuNghiem'
    THROW 51000, N'Hay chon ban sao thu nghiem HeThongChamCong_ThuNghiem truoc khi chay script.', 1;

IF OBJECT_ID(N'dbo.Nhan_Vien') IS NULL
   OR OBJECT_ID(N'dbo.Phong_Ban') IS NULL
   OR OBJECT_ID(N'dbo.Chuc_Vu') IS NULL
   OR OBJECT_ID(N'dbo.Tai_Khoan') IS NULL
   OR OBJECT_ID(N'dbo.Ca_Lam_Viec') IS NULL
   OR OBJECT_ID(N'dbo.Phan_Cong') IS NULL
   OR OBJECT_ID(N'dbo.Lich_Su_Cham_Cong') IS NULL
   OR OBJECT_ID(N'dbo.DonNghiPhep') IS NULL
   OR OBJECT_ID(N'dbo.TrangThaiChamCong') IS NULL
    THROW 51001, N'CSDL thieu bang can thiet. Hay cap nhat schema truoc.', 1;

IF EXISTS (SELECT 1 FROM dbo.Nhan_Vien WHERE MaNV IN ('ZQL1','ZTP1','ZTP2','ZNV1','ZNV2','ZNV3'))
   OR EXISTS (SELECT 1 FROM dbo.Phong_Ban WHERE MaPB IN ('ZP001','ZP002'))
   OR EXISTS (SELECT 1 FROM dbo.Ca_Lam_Viec WHERE MaCa = 'ZCA01')
   OR EXISTS (SELECT 1 FROM dbo.DonNghiPhep WHERE MaDonNghi IN ('ZNP01','ZNP02','ZNP03','ZNP04'))
    THROW 51002, N'Ma Z... da ton tai. Hay dung ban sao sach hoac doi cac ma mau trong script.', 1;

IF NOT EXISTS (SELECT 1 FROM dbo.Chuc_Vu WHERE MaCV = 'QL')
   OR NOT EXISTS (SELECT 1 FROM dbo.Chuc_Vu WHERE MaCV = 'TP')
   OR NOT EXISTS (SELECT 1 FROM dbo.Chuc_Vu WHERE MaCV = 'NV')
    THROW 51003, N'Can co san cac chuc vu QL, TP va NV trong bang Chuc_Vu.', 1;

IF NOT EXISTS (SELECT 1 FROM dbo.TrangThaiChamCong WHERE MaTrangThai = 1)
   OR NOT EXISTS (SELECT 1 FROM dbo.TrangThaiChamCong WHERE MaTrangThai = 2)
   OR NOT EXISTS (SELECT 1 FROM dbo.TrangThaiChamCong WHERE MaTrangThai = 3)
   OR NOT EXISTS (SELECT 1 FROM dbo.TrangThaiChamCong WHERE MaTrangThai = 4)
   OR NOT EXISTS (SELECT 1 FROM dbo.TrangThaiChamCong WHERE MaTrangThai = 5)
    THROW 51004, N'Bang TrangThaiChamCong phai co du 5 ma trang thai tu 1 den 5.', 1;

IF NOT EXISTS
(
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID(N'dbo.Lich_Su_Cham_Cong')
      AND name = N'SoGioLam' AND system_type_id IN (106,108)
)
    THROW 51005, N'Cot SoGioLam chua la kieu decimal/numeric. Hay cap nhat schema theo giai doan 1 va 2 truoc.', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @NgayGanNhat date = DATEADD(DAY, -1, CONVERT(date, GETDATE()));
    DECLARE @NgayLam TABLE (ThuTu int PRIMARY KEY, Ngay date NOT NULL UNIQUE);
    DECLARE @NgayHienTai date = @NgayGanNhat;
    DECLARE @Dem int = 1;

    -- Lay 8 ngay lam viec gan nhat, bo qua thu Bay va Chu Nhat.
    WHILE @Dem <= 8
    BEGIN
        IF DATEDIFF(DAY, CONVERT(date, '19000101'), @NgayHienTai) % 7 NOT IN (5, 6)
        BEGIN
            INSERT INTO @NgayLam (ThuTu, Ngay) VALUES (@Dem, @NgayHienTai);
            SET @Dem += 1;
        END;
        SET @NgayHienTai = DATEADD(DAY, -1, @NgayHienTai);
    END;

    -- Tao phong ban truoc; truong phong duoc cap nhat sau khi tao nhan vien.
    INSERT INTO dbo.Phong_Ban (MaPB, TenPB, MoTa, TruongPhong, SoLuong)
    VALUES ('ZP001', N'Phòng thử nghiệm A', N'Dữ liệu mẫu thống kê', NULL, 3),
           ('ZP002', N'Phòng thử nghiệm B', N'Dữ liệu mẫu kiểm tra phạm vi', NULL, 2);

    INSERT INTO dbo.Nhan_Vien (MaNV, HoTen, NgaySinh, Email, DiaChi, SDT, GioiTinh, MaPB)
    VALUES
      ('ZQL1', N'Quản lý mẫu', '1985-04-12', 'zql1@example.test', N'Địa chỉ thử nghiệm', '0900000001', N'Nam', NULL),
      ('ZTP1', N'Trưởng phòng A', '1988-06-20', 'ztp1@example.test', N'Địa chỉ thử nghiệm', '0900000002', N'Nữ', 'ZP001'),
      ('ZTP2', N'Trưởng phòng B', '1987-09-15', 'ztp2@example.test', N'Địa chỉ thử nghiệm', '0900000003', N'Nam', 'ZP002'),
      ('ZNV1', N'Nhân viên A1', '1995-02-10', 'znv1@example.test', N'Địa chỉ thử nghiệm', '0900000004', N'Nữ', 'ZP001'),
      ('ZNV2', N'Nhân viên A2', '1993-11-08', 'znv2@example.test', N'Địa chỉ thử nghiệm', '0900000005', N'Nam', 'ZP001'),
      ('ZNV3', N'Nhân viên B1', '1997-07-25', 'znv3@example.test', N'Địa chỉ thử nghiệm', '0900000006', N'Nữ', 'ZP002');

    UPDATE dbo.Phong_Ban SET TruongPhong = 'ZTP1' WHERE MaPB = 'ZP001';
    UPDATE dbo.Phong_Ban SET TruongPhong = 'ZTP2' WHERE MaPB = 'ZP002';

    -- Tai khoan thu nghiem; mat khau mau la chuoi thuong theo yeu cau hien tai.
    INSERT INTO dbo.Tai_Khoan (MaNV, MatKhau, MaCV, TrangThai)
    VALUES ('ZQL1', 'ThuNghiem01', 'QL', 1),
           ('ZTP1', 'ThuNghiem02', 'TP', 1),
           ('ZTP2', 'ThuNghiem03', 'TP', 1),
           ('ZNV1', 'ThuNghiem04', 'NV', 1),
           ('ZNV2', 'ThuNghiem05', 'NV', 1),
           ('ZNV3', 'ThuNghiem06', 'NV', 1);

    UPDATE dbo.Chuc_Vu SET Soluong = ISNULL(Soluong, 0) + 1 WHERE MaCV = 'QL';
    UPDATE dbo.Chuc_Vu SET Soluong = ISNULL(Soluong, 0) + 2 WHERE MaCV = 'TP';
    UPDATE dbo.Chuc_Vu SET Soluong = ISNULL(Soluong, 0) + 3 WHERE MaCV = 'NV';

    INSERT INTO dbo.Ca_Lam_Viec (MaCa, GioBatDau, GioKetThuc)
    VALUES ('ZCA01', '08:00', '16:00');

    -- ZNV1 co du 8 phan cong de kiem tra cac truong hop chinh.
    INSERT INTO dbo.Phan_Cong (Manv, MaCa, NgayLamViec)
    SELECT 'ZNV1', 'ZCA01', Ngay FROM @NgayLam;

    -- Cac truong hop phat sinh them trong hai phong ban.
    INSERT INTO dbo.Phan_Cong (Manv, MaCa, NgayLamViec)
    SELECT 'ZNV2', 'ZCA01', Ngay FROM @NgayLam WHERE ThuTu IN (1, 2, 3);
    INSERT INTO dbo.Phan_Cong (Manv, MaCa, NgayLamViec)
    SELECT 'ZNV3', 'ZCA01', Ngay FROM @NgayLam WHERE ThuTu IN (1, 2);

    -- Trang thai: 1 dung gio (gom dung nguong tre 10 phut), 2 tre 11 phut,
    -- 3 ve som, 5 vua tre vua ve som. So gio lam tron len moi 30 phut.
    INSERT INTO dbo.Lich_Su_Cham_Cong
        (MaNV, NgayLamViec, ThoiGianVaoThucTe, ThoiGianRaThucTe, SoGioLam, MaCa, GhiChu, TrangThai)
    SELECT 'ZNV1', Ngay, DATEADD(MINUTE, VaoPhut, CAST(Ngay AS datetime)),
           DATEADD(MINUTE, RaPhut, CAST(Ngay AS datetime)), SoGio, 'ZCA01', GhiChu, TrangThai
    FROM (VALUES
        (1, 480, 960, CAST(8.0 AS decimal(5,1)), N'Đúng giờ', 1),
        (2, 490, 920, CAST(7.5 AS decimal(5,1)), N'Trễ đúng ngưỡng 10 phút', 1),
        (3, 491, 960, CAST(8.0 AS decimal(5,1)), N'Trễ 11 phút', 2),
        (4, 480, 950, CAST(8.0 AS decimal(5,1)), N'Về sớm 10 phút', 3),
        (5, 491, 950, CAST(8.0 AS decimal(5,1)), N'Trễ và về sớm', 5)
    ) AS Mau(ThuTu, VaoPhut, RaPhut, SoGio, GhiChu, TrangThai)
    INNER JOIN @NgayLam d ON d.ThuTu = Mau.ThuTu;

    INSERT INTO dbo.Lich_Su_Cham_Cong
        (MaNV, NgayLamViec, ThoiGianVaoThucTe, ThoiGianRaThucTe, SoGioLam, MaCa, GhiChu, TrangThai)
    SELECT 'ZNV2', d.Ngay, DATEADD(MINUTE, 480, CAST(d.Ngay AS datetime)),
           DATEADD(MINUTE, 960, CAST(d.Ngay AS datetime)), 8.0, 'ZCA01', N'Đúng giờ', 1
    FROM @NgayLam d WHERE d.ThuTu IN (1, 2);

    INSERT INTO dbo.Lich_Su_Cham_Cong
        (MaNV, NgayLamViec, ThoiGianVaoThucTe, ThoiGianRaThucTe, SoGioLam, MaCa, GhiChu, TrangThai)
    SELECT 'ZNV3', d.Ngay, DATEADD(MINUTE, 480, CAST(d.Ngay AS datetime)),
           DATEADD(MINUTE, 960, CAST(d.Ngay AS datetime)), 8.0, 'ZCA01', N'Đúng giờ', 1
    FROM @NgayLam d WHERE d.ThuTu = 1;

    -- Don duoc duyet, cho duyet, tu choi va don o phong ban thu hai.
    INSERT INTO dbo.DonNghiPhep
        (MaDonNghi, MaNV, NgayBatDau, NgayKetThuc, LyDo, TrangThai, NguoiDuyet, NgayGui)
    SELECT 'ZNP01', 'ZNV1', Ngay, Ngay, N'Nghỉ phép đã được duyệt', 1, 'ZTP1', DATEADD(DAY, -10, Ngay)
    FROM @NgayLam WHERE ThuTu = 6;

    INSERT INTO dbo.DonNghiPhep
        (MaDonNghi, MaNV, NgayBatDau, NgayKetThuc, LyDo, TrangThai, NguoiDuyet, NgayGui)
    SELECT 'ZNP02', 'ZNV1', Ngay, Ngay, N'Đơn đang chờ duyệt', 0, NULL, DATEADD(DAY, -1, Ngay)
    FROM @NgayLam WHERE ThuTu = 7;

    INSERT INTO dbo.DonNghiPhep
        (MaDonNghi, MaNV, NgayBatDau, NgayKetThuc, LyDo, TrangThai, NguoiDuyet, NgayGui)
    SELECT 'ZNP03', 'ZNV1', Ngay, Ngay, N'Đơn đã bị từ chối', 2, 'ZTP1', DATEADD(DAY, -1, Ngay)
    FROM @NgayLam WHERE ThuTu = 8;

    INSERT INTO dbo.DonNghiPhep
        (MaDonNghi, MaNV, NgayBatDau, NgayKetThuc, LyDo, TrangThai, NguoiDuyet, NgayGui)
    SELECT 'ZNP04', 'ZNV3', Ngay, Ngay, N'Đơn chờ duyệt ở phòng B', 0, NULL, DATEADD(DAY, -1, Ngay)
    FROM @NgayLam WHERE ThuTu = 2;

    -- Don nghi da duyet tao lich su nghi phep, khong co gio vao/ra va so gio lam.
    INSERT INTO dbo.Lich_Su_Cham_Cong
        (MaNV, NgayLamViec, ThoiGianVaoThucTe, ThoiGianRaThucTe, SoGioLam, MaCa, GhiChu, TrangThai)
    SELECT 'ZNV1', d.Ngay, NULL, NULL, NULL, 'ZCA01', N'Nghỉ phép - ZNP01', 4
    FROM @NgayLam d WHERE d.ThuTu = 6;

    COMMIT TRANSACTION;

    SELECT N'Da tao du lieu thu nghiem.' AS KetQua;
    SELECT ThuTu, Ngay FROM @NgayLam ORDER BY ThuTu;
    SELECT MaPB, TenPB, TruongPhong, SoLuong FROM dbo.Phong_Ban WHERE MaPB IN ('ZP001','ZP002');
    SELECT nv.MaNV, nv.HoTen, nv.MaPB, COUNT(pc.NgayLamViec) AS LuotPhanCong,
           COUNT(ls.NgayLamViec) AS LuotCoLichSu
    FROM dbo.Nhan_Vien nv
    LEFT JOIN dbo.Phan_Cong pc ON pc.Manv = nv.MaNV
    LEFT JOIN dbo.Lich_Su_Cham_Cong ls ON ls.MaNV = pc.Manv AND ls.NgayLamViec = pc.NgayLamViec
    WHERE nv.MaNV IN ('ZNV1','ZNV2','ZNV3')
    GROUP BY nv.MaNV, nv.HoTen, nv.MaPB
    ORDER BY nv.MaNV;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
