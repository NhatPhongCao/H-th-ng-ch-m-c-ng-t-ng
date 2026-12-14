-- Giai đoạn 1 và 2: giờ làm theo nửa giờ và một ca mỗi ngày.
-- Hãy sao lưu cơ sở dữ liệu trước khi chạy tập lệnh này trong SQL Server Management Studio.

SET XACT_ABORT ON;
GO

-- Không tự xóa hoặc gộp phân công bị trùng. Dừng để người quản trị kiểm tra dữ liệu.
IF EXISTS
(
    SELECT Manv, NgayLamViec
    FROM dbo.Phan_Cong
    GROUP BY Manv, NgayLamViec
    HAVING COUNT(*) > 1
)
BEGIN
    THROW 51000, N'Đang có nhân viên được phân nhiều ca trong cùng ngày. Hãy kiểm tra dữ liệu trước khi thêm ràng buộc.', 1;
END;
GO

BEGIN TRY
    BEGIN TRANSACTION;

    -- Lưu số giờ theo bước 0,5 giờ, ví dụ 7,5.
    ALTER TABLE dbo.Lich_Su_Cham_Cong
        ALTER COLUMN SoGioLam decimal(5, 1) NULL;

    -- Bảo đảm một nhân viên chỉ có tối đa một ca trong một ngày.
    IF NOT EXISTS
    (
        SELECT 1
        FROM sys.indexes
        WHERE name = N'UX_Phan_Cong_Manv_NgayLamViec'
          AND object_id = OBJECT_ID(N'dbo.Phan_Cong')
    )
    BEGIN
        CREATE UNIQUE INDEX UX_Phan_Cong_Manv_NgayLamViec
            ON dbo.Phan_Cong (Manv, NgayLamViec);
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
