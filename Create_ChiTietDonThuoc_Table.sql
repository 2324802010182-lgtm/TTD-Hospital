-- Script tạo bảng ChiTietDonThuoc
-- Copy và chạy toàn bộ script này trong SQL Server Management Studio

USE EHealthCare;
GO

-- Kiểm tra và xóa bảng nếu đã tồn tại (nếu cần)
-- DROP TABLE IF EXISTS [dbo].[ChiTietDonThuoc];
-- GO

-- Tạo bảng ChiTietDonThuoc
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'ChiTietDonThuoc' AND schema_id = SCHEMA_ID('dbo'))
BEGIN
    CREATE TABLE [dbo].[ChiTietDonThuoc](
        [MaCTDT] [nvarchar](50) NOT NULL,
        [MaDT] [nvarchar](20) NOT NULL,
        [TenThuoc] [nvarchar](100) NULL,
        [LieuLuongSang] [nvarchar](50) NULL,
        [LieuLuongTrua] [nvarchar](50) NULL,
        [LieuLuongChieu] [nvarchar](50) NULL,
        [LieuLuongToi] [nvarchar](50) NULL,
        [UongTruocSauAn] [nvarchar](10) NULL,
        CONSTRAINT [PK_ChiTietDonThuoc] PRIMARY KEY CLUSTERED ([MaCTDT] ASC)
    ) ON [PRIMARY];
    
    PRINT 'Đã tạo bảng ChiTietDonThuoc thành công!';
END
ELSE
BEGIN
    PRINT 'Bảng ChiTietDonThuoc đã tồn tại.';
END
GO

-- Thêm foreign key đến DonThuoc (tham chiếu đến MaDon - tên cột thực tế trong database)
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_ChiTietDonThuoc_DonThuoc')
BEGIN
    ALTER TABLE [dbo].[ChiTietDonThuoc]
    ADD CONSTRAINT [FK_ChiTietDonThuoc_DonThuoc] 
    FOREIGN KEY([MaDT]) REFERENCES [dbo].[DonThuoc] ([MaDon]);
    
    PRINT 'Đã thêm foreign key FK_ChiTietDonThuoc_DonThuoc thành công!';
END
ELSE
BEGIN
    PRINT 'Foreign key FK_ChiTietDonThuoc_DonThuoc đã tồn tại.';
END
GO

PRINT 'Hoàn tất! Bảng ChiTietDonThuoc đã sẵn sàng sử dụng.';
GO

