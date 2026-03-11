using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Data.Entity;

namespace EHealthCare.Models
{
    // 1. DBCONTEXT
    public class EHealthCareContext : DbContext
    {
        public EHealthCareContext() : base("name=EHealthCareContext") 
        {
            // Tắt lazy loading để tránh lỗi ObjectDisposedException
            this.Configuration.LazyLoadingEnabled = false;
            this.Configuration.ProxyCreationEnabled = false;
        }

        public DbSet<NhanVien> NhanViens { get; set; }
        public DbSet<BacSi> BacSis { get; set; }
        public DbSet<BenhNhan> BenhNhans { get; set; }
        public DbSet<ChuyenKhoa> ChuyenKhoas { get; set; }
        public DbSet<PhieuKham> PhieuKhams { get; set; }
        public DbSet<BaoHiem> BaoHiems { get; set; }
        public DbSet<DonThuoc> DonThuocs { get; set; }
        public DbSet<ChiTietDonThuoc> ChiTietDonThuocs { get; set; }
        public DbSet<CaTruc> CaTrucs { get; set; }
        public DbSet<LichTruc> LichTrucs { get; set; }
        public DbSet<GiaoDich> GiaoDichs { get; set; }

    }

    // 2. MODEL CLASSES

    [Table("NhanVien")]
    public class NhanVien
    {
        [Key]
        public string MaNV { get; set; }
        public string HoTen { get; set; }
        public DateTime? NgaySinh { get; set; }
        public string SDT { get; set; }
        public string DiaChi { get; set; }
        public string ViTri { get; set; }
        public string MatKhau { get; set; }
    }

    [Table("BacSi")]
    public class BacSi : NhanVien
    {
        public string MaKhoa { get; set; }

        [ForeignKey("MaKhoa")]
        public virtual ChuyenKhoa ChuyenKhoa { get; set; }

        public virtual ICollection<PhieuKham> PhieuKhams { get; set; }
    }

    [Table("BenhNhan")]
    public class BenhNhan
    {
        [Key]
        public string MaBN { get; set; }
        public string HoTen { get; set; }
        public DateTime? NgaySinh { get; set; }
        public string GioiTinh { get; set; }
        public string SDT { get; set; }
        public bool? KiemTraTheBH { get; set; }

        // Quan hệ 1-nhiều: Một bệnh nhân có thể có nhiều bảo hiểm
        public virtual ICollection<BaoHiem> BaoHiems { get; set; }
    }

    // Bổ sung Class BaoHiem bị thiếu
    [Table("BaoHiem")]
    public class BaoHiem
    {
        [Key]
        public string MaBH { get; set; }
        public string MaBN { get; set; }
        public string LoaiBH { get; set; }
        public decimal? PhiHangThang { get; set; }
        public double? TyLeChiTra { get; set; }
        public decimal? GioiHanChiTra { get; set; }

        [ForeignKey("MaBN")]
        public virtual BenhNhan BenhNhan { get; set; }
    }

    [Table("ChuyenKhoa")]
    public class ChuyenKhoa
    {
        [Key]
        public string MaKhoa { get; set; }
        public string TenKhoa { get; set; }
        public decimal TienKham { get; set; }

        public virtual ICollection<BacSi> BacSis { get; set; }
    }

    [Table("PhieuKham")]
    public class PhieuKham
    {
        [Key]
        public string MaPK { get; set; }
        public string MaBN { get; set; }
        public string MaNV_BS { get; set; }
        public DateTime? NgayKham { get; set; }
        public string TrangThai { get; set; } // ChoKham, DangKham, DaKham
        public string ChuanDoan { get; set; } // Chuẩn đoán bệnh

        [ForeignKey("MaBN")]
        public virtual BenhNhan BenhNhan { get; set; }

        [ForeignKey("MaNV_BS")]
        public virtual BacSi BacSi { get; set; }

        // Quan hệ 1-nhiều với Đơn thuốc (về mặt database, nhưng logic là 1-1)
        public virtual ICollection<DonThuoc> DonThuocs { get; set; }
    }

    // Đơn thuốc
    [Table("DonThuoc")]
    public class DonThuoc
    {
        [Key]
        [Column("MaDon")]
        public string MaDT { get; set; }
        public string MaPK { get; set; } // Foreign Key đến Phiếu khám
        [Column("NgayKe")]
        public DateTime? NgayLap { get; set; }
        
        // Thông tin phát thuốc
        [MaxLength(10)]
        public string MaNV_PhatThuoc { get; set; } // Mã nhân viên phát thuốc
        public DateTime? NgayPhatThuoc { get; set; } // Ngày phát thuốc

        [ForeignKey("MaPK")]
        public virtual PhieuKham PhieuKham { get; set; }

        [ForeignKey("MaNV_PhatThuoc")]
        public virtual NhanVien NhanVienPhatThuoc { get; set; }

        // Quan hệ 1-N với Chi tiết đơn thuốc
        public virtual ICollection<ChiTietDonThuoc> ChiTietDonThuocs { get; set; }
    }

    // Chi tiết đơn thuốc
    [Table("ChiTietDonThuoc")]
    public class ChiTietDonThuoc
    {
        [Key]
        public string MaCTDT { get; set; }
        public string MaDT { get; set; } // Foreign Key đến Đơn thuốc (sẽ map đến MaDon trong DonThuoc)
        public string TenThuoc { get; set; }
        public string LieuLuongSang { get; set; } // Liều lượng buổi sáng
        public string LieuLuongTrua { get; set; } // Liều lượng buổi trưa
        public string LieuLuongChieu { get; set; } // Liều lượng buổi chiều
        public string LieuLuongToi { get; set; } // Liều lượng buổi tối
        public string UongTruocSauAn { get; set; } // "Truoc" hoặc "Sau"
        public decimal? GiaTien { get; set; } // Giá tiền của thuốc

        [ForeignKey("MaDT")]
        public virtual DonThuoc DonThuoc { get; set; }
    }

    // Ca trực
    [Table("CaTruc")]
    public class CaTruc
    {
        [Key]
        public string MaCa { get; set; }
        public string TenCa { get; set; }
        public TimeSpan? ThoiGianBatDau { get; set; }
        public TimeSpan? ThoiGianKetThuc { get; set; }

        public virtual ICollection<LichTruc> LichTrucs { get; set; }
    }

    // Lịch trực
    [Table("LichTruc")]
    public class LichTruc
    {
        [Key, Column(Order = 0)]
        public string MaNV { get; set; }
        [Key, Column(Order = 1)]
        public string MaCa { get; set; }
        [Key, Column(Order = 2)]
        public DateTime NgayTruc { get; set; }
        public string PhongKham { get; set; }

        [ForeignKey("MaNV")]
        public virtual BacSi BacSi { get; set; }

        [ForeignKey("MaCa")]
        public virtual CaTruc CaTruc { get; set; }
    }

    // Giao dịch (Thanh toán)
    [Table("GiaoDich")]
    public class GiaoDich
    {
        [Key]
        public string MaGD { get; set; }
        public string MaPK { get; set; }
        public DateTime? NgayGD { get; set; }
        public decimal? TongChiPhi { get; set; }
        public decimal? TienBHChiTra { get; set; }
        public decimal? TienBNPhaiDong { get; set; }
        public string PhuongThucTT { get; set; }

        [ForeignKey("MaPK")]
        public virtual PhieuKham PhieuKham { get; set; }
    }

    public class BacSiViewModel
    {
        public string MaNV { get; set; }
        public string HoTen { get; set; }
        public string TenKhoa { get; set; }
        public int SoNguoiCho { get; set; }
    }
}