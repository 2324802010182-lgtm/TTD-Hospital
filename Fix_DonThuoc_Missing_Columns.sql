-- Script để thêm các cột thiếu vào bảng DonThuoc
-- Chạy script này trong SQL Server Management Studio để sửa lỗi "Invalid column name"

USE [EHealthCare]
GO

-- Kiểm tra và thêm cột MaNV_PhatThuoc
IF NOT EXISTS (
    SELECT * 
    FROM sys.columns 
    WHERE object_id = OBJECT_ID(N'[dbo].[DonThuoc]') 
    AND name = 'MaNV_PhatThuoc'
)
BEGIN
    ALTER TABLE [dbo].[DonThuoc]
    ADD [MaNV_PhatThuoc] [nvarchar](10) NULL;
    
    PRINT 'Đã thêm cột MaNV_PhatThuoc vào bảng DonThuoc thành công!';
END
ELSE
BEGIN
    PRINT 'Cột MaNV_PhatThuoc đã tồn tại trong bảng DonThuoc.';
END
GO

-- Kiểm tra và thêm cột NgayPhatThuoc
IF NOT EXISTS (
    SELECT * 
    FROM sys.columns 
    WHERE object_id = OBJECT_ID(N'[dbo].[DonThuoc]') 
    AND name = 'NgayPhatThuoc'
)
BEGIN
    ALTER TABLE [dbo].[DonThuoc]
    ADD [NgayPhatThuoc] [datetime] NULL;
    
    PRINT 'Đã thêm cột NgayPhatThuoc vào bảng DonThuoc thành công!';
END
ELSE
BEGIN
    PRINT 'Cột NgayPhatThuoc đã tồn tại trong bảng DonThuoc.';
END
GO

-- Thêm Foreign Key constraint cho MaNV_PhatThuoc (nếu chưa có)
IF NOT EXISTS (
    SELECT * 
    FROM sys.foreign_keys 
    WHERE name = 'FK_DonThuoc_NhanVien_PhatThuoc'
)
BEGIN
    ALTER TABLE [dbo].[DonThuoc]
    ADD CONSTRAINT [FK_DonThuoc_NhanVien_PhatThuoc]
    FOREIGN KEY([MaNV_PhatThuoc]) REFERENCES [dbo].[NhanVien]([MaNV]);
    
    PRINT 'Đã thêm Foreign Key constraint FK_DonThuoc_NhanVien_PhatThuoc thành công!';
END
ELSE
BEGIN
    PRINT 'Foreign Key constraint FK_DonThuoc_NhanVien_PhatThuoc đã tồn tại.';
END
GO

PRINT 'Hoàn tất! Các cột đã được thêm vào bảng DonThuoc.';
GO

