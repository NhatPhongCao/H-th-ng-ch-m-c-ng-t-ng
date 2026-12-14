/*
    BO DU LIEU CHAM CONG AO 3 THANG

    Tao du lieu cho 3 thang tron gan nhat theo CSDL dang chia se:
    01/09/2026 - 30/11/2026.

    Script nay THAY THE du lieu cham cong trong CSDL HeThongChamCong hien tai.
    Script xoa lich su cu, phan cong cu va cac khieu nai tham chieu lich su cu;
    sau do tao lai phan cong va cham cong cho 3 thang. Nhan vien, tai khoan,
    phong ban, ca lam va du lieu khuon mat duoc giu lai.
    Script dung neu bang DonNghiPhep khong rong. Toan bo thao tac trong giao dich.

    Du lieu duoc tao tu cac tai khoan NV, TP, QL dang hoat dong va 3 ca hien co.
    Nhan vien xoay vong CA01/CA02/CA03 theo tung tuan, lam thu Hai-den-thu Bay,
    nghi Chu Nhat va bo qua ngay nghi mau 02/09/2026.
    Khoang 3% phan cong khong co lich su; don cho duyet/tu choi cung khong tao
    lich su. Don da duyet tao lich su trang thai Nghỉ phép.

    Trang thai cham cong:
      1 Dung gio (co mot so truong hop den dung nguong 10 phut)
      2 Di muon (hon 10 phut)
      3 Ve som (hon 5 phut)
      4 Nghi phep da duyet
      5 Di muon va ve som

    Gio lam duoc lam tron len theo buoc 0,5 gio. CA03 duoc tao gio ra vao
    ngay tiep theo. Khong tao tai khoan moi, khong sua mat khau hay nhan vien.
*/

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF DB_NAME() <> N'HeThongChamCong'
BEGIN
    ;THROW 51200, N'Script nay chi chay tren CSDL HeThongChamCong.', 1;
END;

IF OBJECT_ID(N'dbo.Nhan_Vien') IS NULL
   OR OBJECT_ID(N'dbo.Tai_Khoan') IS NULL
   OR OBJECT_ID(N'dbo.Phong_Ban') IS NULL
   OR OBJECT_ID(N'dbo.Ca_Lam_Viec') IS NULL
   OR OBJECT_ID(N'dbo.Phan_Cong') IS NULL
   OR OBJECT_ID(N'dbo.Lich_Su_Cham_Cong') IS NULL
   OR OBJECT_ID(N'dbo.DonNghiPhep') IS NULL
   OR OBJECT_ID(N'dbo.TrangThaiChamCong') IS NULL
BEGIN
    ;THROW 51201, N'CSDL thieu bang can thiet.', 1;
END;

DECLARE @TuNgay date = DATEFROMPARTS(2026, 9, 1);
DECLARE @DenNgay date = DATEFROMPARTS(2026, 11, 30);

IF EXISTS (SELECT 1 FROM dbo.DonNghiPhep)
BEGIN
    ;THROW 51203, N'Bang DonNghiPhep phai rong truoc khi tao bo du lieu moi.', 1;
END;

IF NOT EXISTS (SELECT 1 FROM dbo.TrangThaiChamCong WHERE MaTrangThai = 1)
   OR NOT EXISTS (SELECT 1 FROM dbo.TrangThaiChamCong WHERE MaTrangThai = 2)
   OR NOT EXISTS (SELECT 1 FROM dbo.TrangThaiChamCong WHERE MaTrangThai = 3)
   OR NOT EXISTS (SELECT 1 FROM dbo.TrangThaiChamCong WHERE MaTrangThai = 4)
   OR NOT EXISTS (SELECT 1 FROM dbo.TrangThaiChamCong WHERE MaTrangThai = 5)
BEGIN
    ;THROW 51204, N'Can co du 5 ma trang thai cham cong tu 1 den 5.', 1;
END;

IF NOT EXISTS
(
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID(N'dbo.Lich_Su_Cham_Cong')
      AND name = N'SoGioLam' AND system_type_id IN (106, 108)
)
BEGIN
    ;THROW 51205, N'Cot SoGioLam phai co kieu decimal/numeric.', 1;
END;

BEGIN TRY
    BEGIN TRANSACTION;

    -- Xoa khieu nai tham chieu den lich su cu truoc khi xoa lich su.
    DELETE kn
    FROM dbo.Khieu_Nai kn
    INNER JOIN dbo.Lich_Su_Cham_Cong ls
        ON ls.MaNV = kn.Manv AND ls.NgayLamViec = kn.NgayLamViec;

    -- Thay the cac phan cong va lich su cu; giu lai nhan vien/tai khoan/ca.
    DELETE FROM dbo.Lich_Su_Cham_Cong;
    DELETE FROM dbo.Phan_Cong;

    -- Danh so 3 ca theo ma CA01, CA02, CA03.
    DECLARE @Ca TABLE (SoCa int PRIMARY KEY, MaCa varchar(5) UNIQUE);
    INSERT INTO @Ca (SoCa, MaCa)
    SELECT ROW_NUMBER() OVER (ORDER BY MaCa), MaCa
    FROM dbo.Ca_Lam_Viec
    WHERE MaCa IN ('CA01', 'CA02', 'CA03');

    IF (SELECT COUNT(*) FROM @Ca) <> 3
    BEGIN
        ;THROW 51206, N'Can co du ba ca CA01, CA02 va CA03.', 1;
    END;

    -- Chia deu nhan vien vao 3 vi tri bat dau trong vong xoay ca hang tuan.
    DECLARE @NhanVien TABLE
    (
        MaNV varchar(5) PRIMARY KEY,
        MaPB varchar(5) NULL,
        MaCV varchar(5) NOT NULL,
        SoCa int NOT NULL
    );

    ;WITH DanhSach AS
    (
        SELECT nv.MaNV, nv.MaPB, tk.MaCV,
               ROW_NUMBER() OVER (ORDER BY nv.MaNV) AS SoThuTu
        FROM dbo.Nhan_Vien nv
        INNER JOIN dbo.Tai_Khoan tk ON tk.MaNV = nv.MaNV
        WHERE tk.TrangThai = 1 AND tk.MaCV IN ('NV', 'TP', 'QL')
    )
    INSERT INTO @NhanVien (MaNV, MaPB, MaCV, SoCa)
    SELECT MaNV, MaPB, MaCV, ((SoThuTu - 1) % 3) + 1
    FROM DanhSach;

    IF (SELECT COUNT(*) FROM @NhanVien) = 0
    BEGIN
        ;THROW 51207, N'Khong tim thay tai khoan NV, TP hoac QL dang hoat dong.', 1;
    END;

    -- Lap cac ngay lam viec thu Hai-den-thu Bay; nghi Chu Nhat va bo qua ngay mau.
    DECLARE @NgayLam TABLE (Ngay date PRIMARY KEY);
    DECLARE @NgayNghi TABLE (Ngay date PRIMARY KEY);
    INSERT INTO @NgayNghi (Ngay) VALUES (DATEFROMPARTS(2026, 9, 2));

    DECLARE @NgayHienTai date = @TuNgay;
    WHILE @NgayHienTai <= @DenNgay
    BEGIN
        -- 1900-01-01 la thu Hai; chi bo qua Chu Nhat (6).
        IF DATEDIFF(DAY, CONVERT(date, '19000101'), @NgayHienTai) % 7 <> 6
           AND NOT EXISTS (SELECT 1 FROM @NgayNghi WHERE Ngay = @NgayHienTai)
            INSERT INTO @NgayLam (Ngay) VALUES (@NgayHienTai);

        SET @NgayHienTai = DATEADD(DAY, 1, @NgayHienTai);
    END;

    -- Tao mot phan cong moi cho moi nhan vien trong moi ngay lam viec.
    -- DATEDIFF(WEEK) doi ca sau moi tuan; cac ngay cung tuan dung chung mot ca.
    DECLARE @KeHoach TABLE
    (
        MaNV varchar(5) NOT NULL,
        MaPB varchar(5) NULL,
        MaCV varchar(5) NOT NULL,
        MaCa varchar(5) NOT NULL,
        NgayLamViec date NOT NULL,
        GiaTriMau int NOT NULL,
        PRIMARY KEY (MaNV, NgayLamViec)
    );

    INSERT INTO @KeHoach (MaNV, MaPB, MaCV, MaCa, NgayLamViec, GiaTriMau)
    SELECT nv.MaNV, nv.MaPB, nv.MaCV, ca.MaCa, ngay.Ngay,
           CONVERT(int, ABS(CONVERT(bigint, CHECKSUM(CONCAT(nv.MaNV, CONVERT(char(8), ngay.Ngay, 112))))) % 100)
    FROM @NhanVien nv
    CROSS JOIN @NgayLam ngay
    INNER JOIN @Ca ca
        ON ca.SoCa = ((nv.SoCa - 1 + DATEDIFF(WEEK, @TuNgay, ngay.Ngay)) % 3) + 1
    -- Ca CA03 ket thuc luc 06:00 ngay hom sau, nen khong xep CA03 vao toi thu Bay.
    -- Nhu vay khong co cham cong nao phat sinh vao Chu Nhat.
    WHERE ca.MaCa <> 'CA03'
       OR DATEDIFF(DAY, CONVERT(date, '19000101'), ngay.Ngay) % 7 <> 5;

    INSERT INTO dbo.Phan_Cong (Manv, MaCa, NgayLamViec)
    SELECT MaNV, MaCa, NgayLamViec FROM @KeHoach;

    -- Tao don nghi cho nhan vien thuoc cac phong co truong phong mang vai tro TP.
    -- Moi phong co mot don duyet (2 ngay), mot don cho duyet va mot don tu choi.
    DECLARE @LoaiDon TABLE
    (
        MaPB varchar(5) NOT NULL,
        ThuTuNhanVien int NOT NULL,
        MaDonNghi varchar(5) NOT NULL,
        NgayBatDau date NOT NULL,
        NgayKetThuc date NOT NULL,
        TrangThai bigint NOT NULL,
        NgayGui date NOT NULL,
        LyDo nvarchar(255) NOT NULL,
        PRIMARY KEY (MaPB, ThuTuNhanVien)
    );

    INSERT INTO @LoaiDon (MaPB, ThuTuNhanVien, MaDonNghi, NgayBatDau, NgayKetThuc, TrangThai, NgayGui, LyDo)
    VALUES
      ('PB01', 1, 'V0001', '20261012', '20261013', 1, '20261001', N'Nghỉ phép cá nhân đã được duyệt.'),
      ('PB01', 2, 'V0002', '20261123', '20261123', 0, '20261118', N'Đơn nghỉ phép đang chờ trưởng phòng duyệt.'),
      ('PB01', 3, 'V0003', '20261027', '20261027', 2, '20261020', N'Đơn nghỉ phép đã bị từ chối.'),
      ('PB02', 1, 'V0004', '20261012', '20261013', 1, '20261001', N'Nghỉ phép gia đình đã được duyệt.'),
      ('PB02', 2, 'V0005', '20261123', '20261123', 0, '20261118', N'Đơn nghỉ phép đang chờ trưởng phòng duyệt.'),
      ('PB02', 3, 'V0006', '20261027', '20261027', 2, '20261020', N'Đơn nghỉ phép đã bị từ chối.'),
      ('PB04', 1, 'V0007', '20261012', '20261013', 1, '20261001', N'Nghỉ phép cá nhân đã được duyệt.'),
      ('PB04', 2, 'V0008', '20261123', '20261123', 0, '20261118', N'Đơn nghỉ phép đang chờ trưởng phòng duyệt.'),
      ('PB04', 3, 'V0009', '20261027', '20261027', 2, '20261020', N'Đơn nghỉ phép đã bị từ chối.');

    DECLARE @DonNghi TABLE
    (
        MaDonNghi varchar(5) PRIMARY KEY,
        MaNV varchar(5) NOT NULL,
        MaPB varchar(5) NOT NULL,
        NgayBatDau date NOT NULL,
        NgayKetThuc date NOT NULL,
        TrangThai bigint NOT NULL,
        NguoiDuyet varchar(5) NULL,
        NgayGui date NOT NULL,
        LyDo nvarchar(255) NOT NULL
    );

    ;WITH NhanVienTheoPhong AS
    (
        SELECT nv.MaNV, nv.MaPB, pb.TruongPhong,
               ROW_NUMBER() OVER (PARTITION BY nv.MaPB ORDER BY nv.MaNV) AS ThuTu
        FROM @NhanVien nv
        INNER JOIN dbo.Phong_Ban pb ON pb.MaPB = nv.MaPB
        INNER JOIN dbo.Tai_Khoan tp ON tp.MaNV = pb.TruongPhong AND tp.MaCV = 'TP'
        WHERE nv.MaCV = 'NV'
    )
    INSERT INTO @DonNghi (MaDonNghi, MaNV, MaPB, NgayBatDau, NgayKetThuc, TrangThai, NguoiDuyet, NgayGui, LyDo)
    SELECT l.MaDonNghi, n.MaNV, l.MaPB, l.NgayBatDau, l.NgayKetThuc, l.TrangThai,
           CASE WHEN l.TrangThai = 0 THEN NULL ELSE n.TruongPhong END,
           l.NgayGui, l.LyDo
    FROM @LoaiDon l
    INNER JOIN NhanVienTheoPhong n ON n.MaPB = l.MaPB AND n.ThuTu = l.ThuTuNhanVien;

    IF (SELECT COUNT(*) FROM @DonNghi) <> 9
    BEGIN
        ;THROW 51208, N'Can co it nhat 3 nhan vien NV va mot truong phong vai tro TP tai PB01, PB02, PB04.', 1;
    END;

    INSERT INTO dbo.DonNghiPhep
        (MaDonNghi, MaNV, NgayBatDau, NgayKetThuc, LyDo, TrangThai, NguoiDuyet, NgayGui)
    SELECT MaDonNghi, MaNV, NgayBatDau, NgayKetThuc, LyDo, TrangThai, NguoiDuyet, NgayGui
    FROM @DonNghi;

    -- Tao lich su theo tinh huong. Nghi duoc duyet co trang thai 4 va khong co gio.
    ;WITH GioCa AS
    (
        SELECT k.MaNV, k.MaCa, k.NgayLamViec, k.GiaTriMau,
               ca.GioBatDau, ca.GioKetThuc,
               d.TrangThai AS TrangThaiDon,
               d.MaDonNghi,
               DATEADD(MINUTE, DATEDIFF(MINUTE, CONVERT(time, '00:00:00'), ca.GioBatDau),
                   CAST(k.NgayLamViec AS datetime2)) AS GioBatDauCa,
               DATEADD(DAY, CASE WHEN ca.GioKetThuc <= ca.GioBatDau THEN 1 ELSE 0 END,
                   DATEADD(MINUTE, DATEDIFF(MINUTE, CONVERT(time, '00:00:00'), ca.GioKetThuc),
                       CAST(k.NgayLamViec AS datetime2))) AS GioKetThucCa
        FROM @KeHoach k
        INNER JOIN dbo.Ca_Lam_Viec ca ON ca.MaCa = k.MaCa
        OUTER APPLY
        (
            SELECT TOP (1) dn.TrangThai, dn.MaDonNghi
            FROM @DonNghi dn
            WHERE dn.MaNV = k.MaNV
              AND k.NgayLamViec BETWEEN dn.NgayBatDau AND dn.NgayKetThuc
            ORDER BY dn.NgayBatDau
        ) d
    ),
    PhanLoai AS
    (
        SELECT *,
            CASE
                WHEN TrangThaiDon = 1 THEN 4
                WHEN TrangThaiDon IN (0, 2) THEN 9
                WHEN GiaTriMau < 72 THEN 1
                WHEN GiaTriMau < 87 THEN 2
                WHEN GiaTriMau < 94 THEN 3
                WHEN GiaTriMau < 97 THEN 5
                ELSE 8
            END AS LoaiMau
        FROM GioCa
    ),
    GioThucTe AS
    (
        SELECT *,
            CASE
                WHEN LoaiMau = 1 AND GiaTriMau = 0 THEN DATEADD(MINUTE, 10, GioBatDauCa)
                WHEN LoaiMau = 1 THEN DATEADD(MINUTE, GiaTriMau % 10, GioBatDauCa)
                WHEN LoaiMau = 2 AND GiaTriMau = 72 THEN DATEADD(MINUTE, 11, GioBatDauCa)
                WHEN LoaiMau = 2 THEN DATEADD(MINUTE, 31 + GiaTriMau % 10, GioBatDauCa)
                WHEN LoaiMau = 5 AND GiaTriMau = 94 THEN DATEADD(MINUTE, 11, GioBatDauCa)
                WHEN LoaiMau = 5 THEN DATEADD(MINUTE, 31, GioBatDauCa)
                ELSE GioBatDauCa
            END AS GioVao,
            CASE
                WHEN LoaiMau = 3 AND GiaTriMau = 87 THEN DATEADD(MINUTE, -6, GioKetThucCa)
                WHEN LoaiMau = 3 THEN DATEADD(MINUTE, -31 - GiaTriMau % 10, GioKetThucCa)
                WHEN LoaiMau = 5 AND GiaTriMau = 94 THEN DATEADD(MINUTE, -6, GioKetThucCa)
                WHEN LoaiMau = 5 THEN DATEADD(MINUTE, -30, GioKetThucCa)
                ELSE GioKetThucCa
            END AS GioRa
        FROM PhanLoai
    )
    INSERT INTO dbo.Lich_Su_Cham_Cong
        (MaNV, NgayLamViec, ThoiGianVaoThucTe, ThoiGianRaThucTe, SoGioLam, MaCa, GhiChu, TrangThai)
    SELECT MaNV, NgayLamViec,
           CASE WHEN LoaiMau = 4 THEN NULL ELSE CONVERT(datetime, GioVao) END,
           CASE WHEN LoaiMau = 4 THEN NULL ELSE CONVERT(datetime, GioRa) END,
           CASE WHEN LoaiMau = 4 THEN NULL
                ELSE CONVERT(decimal(5,1), CEILING(DATEDIFF(MINUTE, GioVao, GioRa) / 30.0) * 0.5) END,
           MaCa,
           CASE LoaiMau
               WHEN 1 THEN CASE WHEN GiaTriMau = 0 THEN N'Đến đúng ngưỡng 10 phút.' ELSE N'Đúng giờ.' END
               WHEN 2 THEN CASE WHEN GiaTriMau = 72 THEN N'Đến muộn 11 phút.' ELSE N'Đi muộn.' END
               WHEN 3 THEN CASE WHEN GiaTriMau = 87 THEN N'Về sớm 6 phút.' ELSE N'Về sớm.' END
               WHEN 4 THEN N'Nghỉ phép đã duyệt - ' + MaDonNghi
               WHEN 5 THEN CASE WHEN GiaTriMau = 94 THEN N'Đến muộn 11 phút và về sớm 6 phút.' ELSE N'Đi muộn và về sớm.' END
           END,
           CASE WHEN LoaiMau = 4 THEN 4 ELSE LoaiMau END
    FROM GioThucTe
    WHERE LoaiMau IN (1, 2, 3, 4, 5);

    COMMIT TRANSACTION;

    -- Tong hop de kiem tra sau khi chay.
    SELECT TrangThai, COUNT(*) AS SoBanGhi
    FROM dbo.Lich_Su_Cham_Cong
    WHERE NgayLamViec BETWEEN @TuNgay AND @DenNgay
    GROUP BY TrangThai ORDER BY TrangThai;

    SELECT COUNT(*) AS TongPhanCong,
           SUM(CASE WHEN ls.MaNV IS NOT NULL THEN 1 ELSE 0 END) AS LuotCoLichSu,
           SUM(CASE WHEN ls.MaNV IS NULL THEN 1 ELSE 0 END) AS LuotChuaCoLichSu
    FROM dbo.Phan_Cong pc
    LEFT JOIN dbo.Lich_Su_Cham_Cong ls
      ON ls.MaNV = pc.Manv AND ls.MaCa = pc.MaCa AND ls.NgayLamViec = pc.NgayLamViec
    WHERE pc.NgayLamViec BETWEEN @TuNgay AND @DenNgay;

    SELECT TrangThai, COUNT(*) AS SoDon
    FROM dbo.DonNghiPhep
    WHERE NgayBatDau <= @DenNgay AND NgayKetThuc >= @TuNgay
    GROUP BY TrangThai ORDER BY TrangThai;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;

