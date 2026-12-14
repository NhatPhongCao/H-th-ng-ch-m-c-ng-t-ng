-- ============================================================================
-- Chặng 0: Kiểm tra tính toàn vẹn dữ liệu (CHỈ ĐỌC - SELECT ONLY)
-- Chạy script này trên database [HeThongChamCong] trước khi chạy 02_add_missing_constraints.sql.
-- Yêu cầu: 4 truy vấn đầu tiên (1 -> 4) phải trả về 0 dòng trước khi tạo FK & Unique Index.
-- ============================================================================

-- 1. Kiểm tra nhân viên có MaPB khác NULL nhưng không tồn tại trong bảng Phong_Ban
--    (Chặn lỗi khi tạo FK: Nhan_Vien.MaPB -> Phong_Ban.MaPB)
SELECT
    nv.MaNV,
    nv.HoTen,
    nv.MaPB AS MaPB_KhongTonTai
FROM dbo.Nhan_Vien AS nv
LEFT JOIN dbo.Phong_Ban AS pb
    ON nv.MaPB = pb.MaPB
WHERE nv.MaPB IS NOT NULL
  AND pb.MaPB IS NULL;

-- 2. Kiểm tra phòng ban có TruongPhong khác NULL nhưng không tồn tại trong bảng Nhan_Vien
--    (Chặn lỗi khi tạo FK: Phong_Ban.TruongPhong -> Nhan_Vien.MaNV)
SELECT
    pb.MaPB,
    pb.TenPB,
    pb.TruongPhong AS TruongPhong_KhongTonTai
FROM dbo.Phong_Ban AS pb
LEFT JOIN dbo.Nhan_Vien AS nv
    ON pb.TruongPhong = nv.MaNV
WHERE pb.TruongPhong IS NOT NULL
  AND nv.MaNV IS NULL;

-- 3. Kiểm tra nhân viên đang đứng tên TruongPhong ở từ 2 phòng ban trở lên
--    (Chặn lỗi khi tạo Unique Filtered Index: UX_Phong_Ban_TruongPhong)
SELECT
    pb.TruongPhong,
    COUNT(*) AS SoPhongBanPhuTrach,
    STRING_AGG(pb.MaPB, ', ') AS DanhSachMaPB
FROM dbo.Phong_Ban AS pb
WHERE pb.TruongPhong IS NOT NULL
GROUP BY pb.TruongPhong
HAVING COUNT(*) > 1;

-- 4. Kiểm tra dữ liệu khuôn mặt có MaNV không tồn tại trong bảng Nhan_Vien
--    (Chặn lỗi khi tạo FK: Khuon_Mat.MaNV -> Nhan_Vien.MaNV)
SELECT
    km.MaVector,
    km.MaNV AS MaNV_KhongTonTai,
    km.NgayTao
FROM dbo.Khuon_Mat AS km
LEFT JOIN dbo.Nhan_Vien AS nv
    ON km.MaNV = nv.MaNV
WHERE nv.MaNV IS NULL;

-- ============================================================================
-- Kiểm tra tham khảo theo luật nghiệp vụ (không chặn tạo FK/Index vật lý,
-- nhưng cần rà soát để chuẩn bị cho Chặng 1 - Quản lý Phòng Ban):
-- ============================================================================

-- 5a. Trưởng phòng không thuộc chính phòng ban mình quản lý (Nhan_Vien.MaPB <> Phong_Ban.MaPB)
SELECT
    pb.MaPB,
    pb.TenPB,
    pb.TruongPhong,
    nv.HoTen AS TenTruongPhong,
    nv.MaPB AS MaPB_HienTaiCuaNhanVien
FROM dbo.Phong_Ban AS pb
INNER JOIN dbo.Nhan_Vien AS nv
    ON pb.TruongPhong = nv.MaNV
WHERE nv.MaPB IS NULL
   OR nv.MaPB <> pb.MaPB;

-- 5b. Nhân viên chưa được gán phòng ban (MaPB IS NULL)
SELECT
    nv.MaNV,
    nv.HoTen,
    nv.Email
FROM dbo.Nhan_Vien AS nv
WHERE nv.MaPB IS NULL;
