-- Script sửa lại cột MaNV_PhatThuoc với độ dài đúng
-- Chạy script này trong SQL Server Management Studio

USE EHealthCare;
GO

-- Bước 1: Xóa Foreign Key constraint nếu tồn tại
IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_DonThuoc_NhanVien_PhatThuoc')
BEGIN
    ALTER TABLE [dbo].[DonThuoc]
    DROP CONSTRAINT FK_DonThuoc_NhanVien_PhatThuoc;
    PRINT 'Đã xóa Foreign Key constraint FK_DonThuoc_NhanVien_PhatThuoc';
END
GO

-- Bước 2: Xóa cột MaNV_PhatThuoc nếu tồn tại
IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[DonThuoc]') AND name = 'MaNV_PhatThuoc')
BEGIN
    ALTER TABLE [dbo].[DonThuoc]
    DROP COLUMN MaNV_PhatThuoc;
    PRINT 'Đã xóa cột MaNV_PhatThuoc';
END
GO

-- Bước 3: Tạo lại cột MaNV_PhatThuoc với độ dài đúng NVARCHAR(10)
ALTER TABLE [dbo].[DonThuoc]
ADD MaNV_PhatThuoc NVARCHAR(10) NULL;
PRINT 'Đã tạo lại cột MaNV_PhatThuoc với kiểu NVARCHAR(10)';
GO

-- Bước 4: Kiểm tra và tạo cột NgayPhatThuoc nếu chưa có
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

-- Bước 5: Tạo Foreign Key constraint
ALTER TABLE [dbo].[DonThuoc]
ADD CONSTRAINT FK_DonThuoc_NhanVien_PhatThuoc
FOREIGN KEY (MaNV_PhatThuoc) REFERENCES [dbo].[NhanVien](MaNV);
PRINT 'Đã thêm Foreign Key constraint FK_DonThuoc_NhanVien_PhatThuoc';
GO

PRINT '==============================================';
PRINT 'Hoàn tất sửa lỗi bảng DonThuoc!';
PRINT 'Cột MaNV_PhatThuoc: NVARCHAR(10)';
PRINT 'Cột NgayPhatThuoc: DATETIME';
PRINT '==============================================';
GO

