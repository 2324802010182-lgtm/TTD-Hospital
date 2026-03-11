-- Script cập nhật bảng DonThuoc để thêm thông tin phát thuốc
-- Chạy script này trong SQL Server Management Studio

USE EHealthCare;
GO

-- Thêm cột MaNV_PhatThuoc (Mã nhân viên phát thuốc)
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[DonThuoc]') AND name = 'MaNV_PhatThuoc')
BEGIN
    ALTER TABLE [dbo].[DonThuoc]
    ADD MaNV_PhatThuoc NVARCHAR(10) NULL;
    PRINT 'Đã thêm cột MaNV_PhatThuoc vào bảng DonThuoc';
END
ELSE
BEGIN
    PRINT 'Cột MaNV_PhatThuoc đã tồn tại';
END
GO

-- Thêm cột NgayPhatThuoc (Ngày phát thuốc)
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[DonThuoc]') AND name = 'NgayPhatThuoc')
BEGIN
    ALTER TABLE [dbo].[DonThuoc]
    ADD NgayPhatThuoc DATETIME NULL;
    PRINT 'Đã thêm cột NgayPhatThuoc vào bảng DonThuoc';
END
ELSE
BEGIN
    PRINT 'Cột NgayPhatThuoc đã tồn tại';
END
GO

-- Thêm Foreign Key constraint cho MaNV_PhatThuoc
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_DonThuoc_NhanVien_PhatThuoc')
BEGIN
    ALTER TABLE [dbo].[DonThuoc]
    ADD CONSTRAINT FK_DonThuoc_NhanVien_PhatThuoc
    FOREIGN KEY (MaNV_PhatThuoc) REFERENCES [dbo].[NhanVien](MaNV);
    PRINT 'Đã thêm Foreign Key constraint FK_DonThuoc_NhanVien_PhatThuoc';
END
ELSE
BEGIN
    PRINT 'Foreign Key constraint FK_DonThuoc_NhanVien_PhatThuoc đã tồn tại';
END
GO

PRINT 'Hoàn tất cập nhật bảng DonThuoc!';
GO

