-- Script để thêm cột GiaTien vào bảng ChiTietDonThuoc
-- Chạy script này để cập nhật database

USE [EHealthCare]
GO

-- Kiểm tra xem cột đã tồn tại chưa, nếu chưa thì thêm vào
IF NOT EXISTS (
    SELECT * 
    FROM INFORMATION_SCHEMA.COLUMNS 
    WHERE TABLE_NAME = 'ChiTietDonThuoc' 
    AND COLUMN_NAME = 'GiaTien'
)
BEGIN
    ALTER TABLE [dbo].[ChiTietDonThuoc]
    ADD [GiaTien] [decimal](18, 0) NULL;
    
    PRINT 'Đã thêm cột GiaTien vào bảng ChiTietDonThuoc thành công!';
END
ELSE
BEGIN
    PRINT 'Cột GiaTien đã tồn tại trong bảng ChiTietDonThuoc.';
END
GO

