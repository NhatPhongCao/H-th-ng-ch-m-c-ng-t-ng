/*
    Bo sung du lieu thu nghiem vao BAN SAO cua CSDL hien tai.
    Khong chay tren CSDL dang dung. Hay khoi phuc ban sao voi ten:
    HeThongChamCong_ThuNghiem truoc khi chay.

    Dua tren du lieu hien tai: 4 phong ban, 3 ca (06-14, 14-22, 22-06),
    63 phan cong, 10 lich su cham cong va chua co don nghi phep.
    Script giu nguyen cac dong hien co; bo sung cho phan cong NV va TP chua co
    lich su. Cac phan cong QL, nhan vien chua co phong ban va mot so ca NV/TP
    van de trong de thu nghiem truong hop vang mat/chua co cham cong.

    Cac truong hop bo sung:
      1. Dung nguong tre 10 phut (van la Dung gio).
      2. Tre 11 phut, ve som 6 phut va vua tre vua ve som.
      3. Nghi phep da duyet: tao don va dong lich su nghi phep, khong co gio.
      4. Don cho duyet/bi tu choi: khong tao lich su cham cong.
      5. Ca dem CA03: gio ra nam vao ngay hom sau.
      6. Van de lai mot so phan cong khong co lich su de thong ke so sanh.
*/

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF DB_NAME() <> N'HeThongChamCong_ThuNghiem'
BEGIN
    ;THROW 51100, N'Hay chon ban sao HeThongChamCong_ThuNghiem. Script khong chay tren CSDL dang dung.', 1;
END;

IF OBJECT_ID(N'dbo.Phan_Cong') IS NULL
   OR OBJECT_ID(N'dbo.Lich_Su_Cham_Cong') IS NULL
   OR OBJECT_ID(N'dbo.DonNghiPhep') IS NULL
   OR OBJECT_ID(N'dbo.Nhan_Vien') IS NULL
   OR OBJECT_ID(N'dbo.Phong_Ban') IS NULL
   OR OBJECT_ID(N'dbo.Tai_Khoan') IS NULL
   OR OBJECT_ID(N'dbo.Ca_Lam_Viec') IS NULL
BEGIN
    ;THROW 51101, N'CSDL thieu bang can thiet.', 1;
END;

IF EXISTS (SELECT 1 FROM dbo.DonNghiPhep)
BEGIN
    ;THROW 51102, N'Script nay duoc thiet ke cho ban sao chua co don nghi phep. Hay dung ban sao sach.', 1;
END;

IF EXISTS (SELECT 1 FROM dbo.DonNghiPhep WHERE MaDonNghi BETWEEN 'T0001' AND 'T0012')
BEGIN
    ;THROW 51103, N'Ma don thu nghiem T0001-T0012 da ton tai.', 1;
END;

IF NOT EXISTS (SELECT 1 FROM dbo.TrangThaiChamCong WHERE MaTrangThai = 1)
   OR NOT EXISTS (SELECT 1 FROM dbo.TrangThaiChamCong WHERE MaTrangThai = 2)
   OR NOT EXISTS (SELECT 1 FROM dbo.TrangThaiChamCong WHERE MaTrangThai = 3)
   OR NOT EXISTS (SELECT 1 FROM dbo.TrangThaiChamCong WHERE MaTrangThai = 4)
   OR NOT EXISTS (SELECT 1 FROM dbo.TrangThaiChamCong WHERE MaTrangThai = 5)
BEGIN
    ;THROW 51104, N'Can co du 5 ma trang thai cham cong tu 1 den 5.', 1;
END;

IF NOT EXISTS
(
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID(N'dbo.Lich_Su_Cham_Cong')
      AND name = N'SoGioLam' AND system_type_id IN (106, 108)
)
BEGIN
    ;THROW 51105, N'Cot SoGioLam phai co kieu decimal/numeric.', 1;
END;

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @Mau TABLE
    (
        MaNV varchar(5) NOT NULL,
        MaPB varchar(5) NOT NULL,
        MaCa varchar(5) NOT NULL,
        NgayLamViec date NOT NULL,
        ThuTuPhong int NOT NULL,
        LoaiMau int NOT NULL,
        MaDonNghi varchar(5) NULL
    );

    ;WITH PhanCongThieu AS
    (
        SELECT pc.Manv AS MaNV, nv.MaPB, pc.MaCa, pc.NgayLamViec,
               ca.GioBatDau, ca.GioKetThuc,
               tk.MaCV,
               CASE WHEN tp.MaNV IS NULL THEN 0 ELSE 1 END AS CoTruongPhong,
               ROW_NUMBER() OVER
                   (PARTITION BY nv.MaPB, tk.MaCV ORDER BY pc.NgayLamViec, pc.Manv, pc.MaCa) AS ThuTuPhong,
               ROW_NUMBER() OVER
                   (PARTITION BY pc.MaCa ORDER BY pc.NgayLamViec, pc.Manv) AS ThuTuCa
        FROM dbo.Phan_Cong pc
        INNER JOIN dbo.Nhan_Vien nv ON nv.MaNV = pc.Manv
        INNER JOIN dbo.Tai_Khoan tk ON tk.MaNV = nv.MaNV AND tk.MaCV IN ('NV', 'TP')
        INNER JOIN dbo.Ca_Lam_Viec ca ON ca.MaCa = pc.MaCa
        LEFT JOIN dbo.Phong_Ban pb ON pb.MaPB = nv.MaPB
        LEFT JOIN dbo.Tai_Khoan tp ON tp.MaNV = pb.TruongPhong AND tp.MaCV = 'TP'
        LEFT JOIN dbo.Lich_Su_Cham_Cong ls
            ON ls.MaNV = pc.Manv AND ls.MaCa = pc.MaCa AND ls.NgayLamViec = pc.NgayLamViec
        WHERE ls.MaNV IS NULL AND nv.MaPB IS NOT NULL
    ),
    GanLoai AS
    (
        SELECT *,
            CASE
                -- Bao dam it nhat mot ban ghi cua ca dem de kiem tra gio qua ngay.
                WHEN MaCa = 'CA03' AND ThuTuCa = 1 THEN 2
                -- Truong phong co cham cong nhung khong tu duyet don nghi phep.
                WHEN MaCV = 'TP' AND ThuTuPhong = 1 THEN 1
                WHEN MaCV = 'TP' AND ThuTuPhong = 2 THEN 2
                WHEN MaCV = 'TP' AND ThuTuPhong = 3 THEN 3
                WHEN MaCV = 'TP' AND ThuTuPhong = 4 THEN 5
                WHEN MaCV = 'TP' AND ThuTuPhong = 5 THEN 8
                WHEN MaCV = 'TP' AND ThuTuPhong >= 6 AND (ThuTuPhong - 6) % 5 = 0 THEN 1
                WHEN MaCV = 'TP' AND ThuTuPhong >= 6 AND (ThuTuPhong - 6) % 5 = 1 THEN 2
                WHEN MaCV = 'TP' AND ThuTuPhong >= 6 AND (ThuTuPhong - 6) % 5 = 2 THEN 3
                WHEN MaCV = 'TP' AND ThuTuPhong >= 6 AND (ThuTuPhong - 6) % 5 = 3 THEN 5
                WHEN MaCV = 'TP' THEN 8
                WHEN MaCV = 'NV' AND CoTruongPhong = 1 AND ThuTuPhong = 1 THEN 1 -- dung nguong 10 phut
                WHEN MaCV = 'NV' AND CoTruongPhong = 1 AND ThuTuPhong = 2 THEN 2 -- tre 11 phut
                WHEN MaCV = 'NV' AND CoTruongPhong = 1 AND ThuTuPhong = 3 THEN 3 -- ve som 6 phut
                WHEN MaCV = 'NV' AND CoTruongPhong = 1 AND ThuTuPhong = 4 THEN 5 -- tre va ve som
                WHEN MaCV = 'NV' AND CoTruongPhong = 1 AND ThuTuPhong = 5 THEN 4 -- nghi phep da duyet
                WHEN MaCV = 'NV' AND CoTruongPhong = 1 AND ThuTuPhong = 6 THEN 6 -- don cho duyet
                WHEN MaCV = 'NV' AND CoTruongPhong = 1 AND ThuTuPhong = 7 THEN 7 -- don bi tu choi
                WHEN MaCV = 'NV' AND CoTruongPhong = 1 AND ThuTuPhong = 8 THEN 8 -- vang mat
                WHEN MaCV = 'NV' AND CoTruongPhong = 0 AND ThuTuPhong = 1 THEN 1
                WHEN MaCV = 'NV' AND CoTruongPhong = 0 AND ThuTuPhong = 2 THEN 2
                WHEN MaCV = 'NV' AND CoTruongPhong = 0 AND ThuTuPhong = 3 THEN 3
                WHEN MaCV = 'NV' AND CoTruongPhong = 0 AND ThuTuPhong = 4 THEN 5
                WHEN MaCV = 'NV' AND CoTruongPhong = 0 AND ThuTuPhong IN (5, 10, 15) THEN 8
                WHEN MaCV = 'NV' AND CoTruongPhong = 0 AND ThuTuPhong = 6 THEN 1
                WHEN MaCV = 'NV' AND CoTruongPhong = 0 AND ThuTuPhong = 7 THEN 2
                WHEN MaCV = 'NV' AND CoTruongPhong = 0 AND ThuTuPhong = 8 THEN 3
                WHEN (ThuTuPhong - 9) % 5 = 0 THEN 1
                WHEN (ThuTuPhong - 9) % 5 = 1 THEN 2
                WHEN (ThuTuPhong - 9) % 5 = 2 THEN 3
                WHEN (ThuTuPhong - 9) % 5 = 3 THEN 5
                ELSE 8
            END AS LoaiMau
        FROM PhanCongThieu
    ),
    ThemMaDon AS
    (
        SELECT *,
            CASE WHEN LoaiMau IN (4, 6, 7) THEN
                'T' + RIGHT('0000' + CONVERT(varchar(4), ROW_NUMBER() OVER
                    (PARTITION BY CASE WHEN LoaiMau IN (4, 6, 7) THEN 1 ELSE 0 END
                     ORDER BY MaPB, NgayLamViec, MaNV)), 4)
            ELSE NULL END AS MaDonNghi
        FROM GanLoai
    )
    INSERT INTO @Mau (MaNV, MaPB, MaCa, NgayLamViec, ThuTuPhong, LoaiMau, MaDonNghi)
    SELECT MaNV, MaPB, MaCa, NgayLamViec, ThuTuPhong, LoaiMau, MaDonNghi
    FROM ThemMaDon;

    IF NOT EXISTS (SELECT 1 FROM @Mau WHERE LoaiMau IN (1, 2, 3, 4, 5))
    BEGIN
        ;THROW 51106, N'Khong tim thay phan cong NV thieu lich su de bo sung.', 1;
    END;

    -- Moi nhan vien duoc TP cung phong duyet; don cho duyet chua co nguoi duyet.
    INSERT INTO dbo.DonNghiPhep
        (MaDonNghi, MaNV, NgayBatDau, NgayKetThuc, LyDo, TrangThai, NguoiDuyet, NgayGui)
    SELECT m.MaDonNghi, m.MaNV, m.NgayLamViec, m.NgayLamViec,
           CASE m.LoaiMau
               WHEN 4 THEN N'Nghỉ phép đã được trưởng phòng duyệt (dữ liệu thử nghiệm).'
               WHEN 6 THEN N'Đơn nghỉ phép đang chờ duyệt (dữ liệu thử nghiệm).'
               ELSE N'Đơn nghỉ phép đã bị từ chối (dữ liệu thử nghiệm).'
           END,
           CASE m.LoaiMau WHEN 4 THEN 1 WHEN 6 THEN 0 ELSE 2 END,
           CASE WHEN m.LoaiMau = 6 THEN NULL ELSE pb.TruongPhong END,
           DATEADD(DAY, -2, m.NgayLamViec)
    FROM @Mau m
    INNER JOIN dbo.Nhan_Vien nv ON nv.MaNV = m.MaNV
    INNER JOIN dbo.Phong_Ban pb ON pb.MaPB = nv.MaPB
    WHERE m.LoaiMau IN (4, 6, 7)
      AND pb.TruongPhong IS NOT NULL;

    -- Tao lich su cho cac truong hop co cham cong va nghi phep da duyet.
    ;WITH CaThucTe AS
    (
        SELECT m.MaNV, m.MaCa, m.NgayLamViec, m.LoaiMau, m.MaDonNghi,
               DATEADD(MINUTE, DATEDIFF(MINUTE, CONVERT(time, '00:00:00'), ca.GioBatDau),
                   CAST(m.NgayLamViec AS datetime2)) AS GioBatDauThucTe,
               DATEADD(DAY, CASE WHEN ca.GioKetThuc <= ca.GioBatDau THEN 1 ELSE 0 END,
                   DATEADD(MINUTE, DATEDIFF(MINUTE, CONVERT(time, '00:00:00'), ca.GioKetThuc),
                       CAST(m.NgayLamViec AS datetime2))) AS GioKetThucThucTe
        FROM @Mau m
        INNER JOIN dbo.Ca_Lam_Viec ca ON ca.MaCa = m.MaCa
        WHERE m.LoaiMau IN (1, 2, 3, 4, 5)
    ),
    GioCham AS
    (
        SELECT *,
            CASE WHEN LoaiMau IN (2, 5) THEN DATEADD(MINUTE, 11, GioBatDauThucTe)
                 WHEN LoaiMau = 1 THEN DATEADD(MINUTE, 10, GioBatDauThucTe)
                 ELSE GioBatDauThucTe END AS GioVao,
            CASE WHEN LoaiMau IN (3, 5) THEN DATEADD(MINUTE, -6, GioKetThucThucTe)
                 ELSE GioKetThucThucTe END AS GioRa
        FROM CaThucTe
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
               WHEN 1 THEN N'Dữ liệu thử nghiệm: đến đúng ngưỡng 10 phút.'
               WHEN 2 THEN N'Dữ liệu thử nghiệm: đến muộn 11 phút.'
               WHEN 3 THEN N'Dữ liệu thử nghiệm: về sớm 6 phút.'
               WHEN 4 THEN N'Nghỉ phép đã duyệt - ' + MaDonNghi
               WHEN 5 THEN N'Dữ liệu thử nghiệm: đến muộn và về sớm.'
           END,
           CASE WHEN LoaiMau = 4 THEN 4 ELSE LoaiMau END
    FROM GioCham;

    COMMIT TRANSACTION;

    SELECT N'Đã bổ sung dữ liệu thử nghiệm vào bản sao.' AS KetQua;
    SELECT TrangThai, COUNT(*) AS SoBanGhi
    FROM dbo.Lich_Su_Cham_Cong
    GROUP BY TrangThai ORDER BY TrangThai;
    SELECT COUNT(*) AS PhanCongChuaCoLichSu
    FROM dbo.Phan_Cong pc
    LEFT JOIN dbo.Lich_Su_Cham_Cong ls
      ON ls.MaNV = pc.Manv AND ls.MaCa = pc.MaCa AND ls.NgayLamViec = pc.NgayLamViec
    WHERE ls.MaNV IS NULL;
    SELECT TrangThai, COUNT(*) AS SoDon
    FROM dbo.DonNghiPhep
    GROUP BY TrangThai ORDER BY TrangThai;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
