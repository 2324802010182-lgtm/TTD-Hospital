-- Script để cập nhật bảng DonThuoc và ChiTietDonThuoc cho phù hợp với model
-- Chạy script này trong SQL Server Management Studio

USE EHealthCare;
GO

-- Tạo bảng ChiTietDonThuoc nếu chưa tồn tại
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'ChiTietDonThuoc')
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
    
    -- Thêm foreign key đến DonThuoc (tham chiếu đến MaDon - tên cột thực tế trong database)
    -- Lưu ý: MaDT trong ChiTietDonThuoc sẽ tham chiếu đến MaDon trong DonThuoc
    ALTER TABLE [dbo].[ChiTietDonThuoc]
    ADD CONSTRAINT [FK_ChiTietDonThuoc_DonThuoc] 
    FOREIGN KEY([MaDT]) REFERENCES [dbo].[DonThuoc] ([MaDon]);
END
ELSE
BEGIN
    -- Nếu bảng đã tồn tại, kiểm tra và thêm foreign key nếu chưa có
    IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_ChiTietDonThuoc_DonThuoc')
    BEGIN
        ALTER TABLE [dbo].[ChiTietDonThuoc]
        ADD CONSTRAINT [FK_ChiTietDonThuoc_DonThuoc] 
        FOREIGN KEY([MaDT]) REFERENCES [dbo].[DonThuoc] ([MaDon]);
    END
END
GO

PRINT 'Đã cập nhật bảng ChiTietDonThuoc thành công!';
GO

