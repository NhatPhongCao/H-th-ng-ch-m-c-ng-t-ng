-- ============================================================================
-- Chặng 0: Bổ sung các khóa ngoại (FK) và Unique Filtered Index còn thiếu
-- Hãy sao lưu database [HeThongChamCong] và chạy 01_check_data_integrity.sql
-- để xác nhận không có dữ liệu vi phạm trước khi thực thi script này trong SSMS.
-- ============================================================================

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;
GO

-- 1. Chặn thực thi nếu còn dữ liệu vi phạm
IF EXISTS
(
    SELECT 1
    FROM dbo.Nhan_Vien AS nv
    LEFT JOIN dbo.Phong_Ban AS pb ON nv.MaPB = pb.MaPB
    WHERE nv.MaPB IS NOT NULL AND pb.MaPB IS NULL
)
BEGIN
    THROW 51001, N'Có nhân viên mang MaPB không tồn tại trong Phong_Ban. Hãy chạy 01_check_data_integrity.sql để xử lý trước.', 1;
END;

IF EXISTS
(
    SELECT 1
    FROM dbo.Phong_Ban AS pb
    LEFT JOIN dbo.Nhan_Vien AS nv ON pb.TruongPhong = nv.MaNV
    WHERE pb.TruongPhong IS NOT NULL AND nv.MaNV IS NULL
)
BEGIN
    THROW 51002, N'Có phòng ban mang mã TruongPhong không tồn tại trong Nhan_Vien. Hãy chạy 01_check_data_integrity.sql để xử lý trước.', 1;
END;

IF EXISTS
(
    SELECT pb.TruongPhong
    FROM dbo.Phong_Ban AS pb
    WHERE pb.TruongPhong IS NOT NULL
    GROUP BY pb.TruongPhong
    HAVING COUNT(*) > 1
)
BEGIN
    THROW 51003, N'Có nhân viên đang làm TruongPhong cho nhiều phòng ban. Hãy chạy 01_check_data_integrity.sql để xử lý trước.', 1;
END;

IF EXISTS
(
    SELECT 1
    FROM dbo.Khuon_Mat AS km
    LEFT JOIN dbo.Nhan_Vien AS nv ON km.MaNV = nv.MaNV
    WHERE nv.MaNV IS NULL
)
BEGIN
    THROW 51004, N'Có bản ghi Khuon_Mat mang MaNV không tồn tại trong Nhan_Vien. Hãy chạy 01_check_data_integrity.sql để xử lý trước.', 1;
END;
GO

-- 2. Tạo 3 Foreign Keys (ON DELETE NO ACTION) và Unique Filtered Index trong Transaction
BEGIN TRY
    BEGIN TRANSACTION;

    -- 2.1. FK: Nhan_Vien.MaPB -> Phong_Ban.MaPB
    IF NOT EXISTS
    (
        SELECT 1
        FROM sys.foreign_key_columns AS fkc
        INNER JOIN sys.columns AS cp
            ON fkc.parent_object_id = cp.object_id AND fkc.parent_column_id = cp.column_id
        WHERE fkc.parent_object_id = OBJECT_ID(N'dbo.Nhan_Vien')
          AND fkc.referenced_object_id = OBJECT_ID(N'dbo.Phong_Ban')
          AND cp.name = N'MaPB'
    )
    BEGIN
        ALTER TABLE dbo.Nhan_Vien WITH CHECK
            ADD CONSTRAINT FK_Nhan_Vien_Phong_Ban_MaPB
            FOREIGN KEY (MaPB) REFERENCES dbo.Phong_Ban (MaPB)
            ON DELETE NO ACTION;

        ALTER TABLE dbo.Nhan_Vien CHECK CONSTRAINT FK_Nhan_Vien_Phong_Ban_MaPB;
    END;

    -- 2.2. FK: Phong_Ban.TruongPhong -> Nhan_Vien.MaNV
    IF NOT EXISTS
    (
        SELECT 1
        FROM sys.foreign_key_columns AS fkc
        INNER JOIN sys.columns AS cp
            ON fkc.parent_object_id = cp.object_id AND fkc.parent_column_id = cp.column_id
        WHERE fkc.parent_object_id = OBJECT_ID(N'dbo.Phong_Ban')
          AND fkc.referenced_object_id = OBJECT_ID(N'dbo.Nhan_Vien')
          AND cp.name = N'TruongPhong'
    )
    BEGIN
        ALTER TABLE dbo.Phong_Ban WITH CHECK
            ADD CONSTRAINT FK_Phong_Ban_Nhan_Vien_TruongPhong
            FOREIGN KEY (TruongPhong) REFERENCES dbo.Nhan_Vien (MaNV)
            ON DELETE NO ACTION;

        ALTER TABLE dbo.Phong_Ban CHECK CONSTRAINT FK_Phong_Ban_Nhan_Vien_TruongPhong;
    END;

    -- 2.3. FK: Khuon_Mat.MaNV -> Nhan_Vien.MaNV (tên khớp HeThongChamCongContext)
    IF NOT EXISTS
    (
        SELECT 1
        FROM sys.foreign_key_columns AS fkc
        INNER JOIN sys.columns AS cp
            ON fkc.parent_object_id = cp.object_id AND fkc.parent_column_id = cp.column_id
        WHERE fkc.parent_object_id = OBJECT_ID(N'dbo.Khuon_Mat')
          AND fkc.referenced_object_id = OBJECT_ID(N'dbo.Nhan_Vien')
          AND cp.name = N'MaNV'
    )
    BEGIN
        ALTER TABLE dbo.Khuon_Mat WITH CHECK
            ADD CONSTRAINT FK_Vector_Khuon_Mat_Nhan_Vien
            FOREIGN KEY (MaNV) REFERENCES dbo.Nhan_Vien (MaNV)
            ON DELETE NO ACTION;

        ALTER TABLE dbo.Khuon_Mat CHECK CONSTRAINT FK_Vector_Khuon_Mat_Nhan_Vien;
    END;

    -- 2.4. Unique Filtered Index: UX_Phong_Ban_TruongPhong
    IF NOT EXISTS
    (
        SELECT 1
        FROM sys.indexes
        WHERE name = N'UX_Phong_Ban_TruongPhong'
          AND object_id = OBJECT_ID(N'dbo.Phong_Ban')
    )
    BEGIN
        CREATE UNIQUE NONCLUSTERED INDEX UX_Phong_Ban_TruongPhong
            ON dbo.Phong_Ban (TruongPhong)
            WHERE [TruongPhong] IS NOT NULL;
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
