using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using EHealthCare.Models;

namespace EHealthCare.Controllers
{
    public class ThuNganController : Controller
    {
        // GET: ThuNgan - Danh sách phiếu khám chưa thanh toán và đã thanh toán
        public ActionResult Index(string maPKTimKiem)
        {
            if (Session["UserType"] == null) return RedirectToAction("Login", "Account");
            if (Session["UserType"].ToString() != "ThuNgan") return RedirectToAction("Login", "Account");

            using (var db = new EHealthCareContext())
            {
                // Lấy danh sách mã phiếu khám đã thanh toán (có GiaoDich)
                var maPKDaThanhToan = db.GiaoDichs
                    .Select(gd => gd.MaPK)
                    .ToList();

                // Lấy tất cả phiếu khám đã khám
                var query = db.PhieuKhams
                    .Where(pk => pk.TrangThai == "DaKham" || pk.TrangThai == "DaThanhToan")
                    .AsQueryable();

                // Nếu có tìm kiếm theo mã phiếu
                if (!string.IsNullOrEmpty(maPKTimKiem))
                {
                    query = query.Where(pk => pk.MaPK.Contains(maPKTimKiem));
                }

                var allPhieuKhams = query
                    .OrderByDescending(pk => pk.NgayKham)
                    .ToList();

                // Load thông tin bệnh nhân và bác sĩ
                foreach (var pk in allPhieuKhams)
                {
                    if (pk.BenhNhan == null && !string.IsNullOrEmpty(pk.MaBN))
                    {
                        pk.BenhNhan = db.BenhNhans.FirstOrDefault(bn => bn.MaBN == pk.MaBN);
                    }
                    if (pk.BacSi == null && !string.IsNullOrEmpty(pk.MaNV_BS))
                    {
                        pk.BacSi = db.BacSis.FirstOrDefault(bs => bs.MaNV == pk.MaNV_BS);
                    }
                    if (pk.BacSi != null && pk.BacSi.ChuyenKhoa == null && !string.IsNullOrEmpty(pk.BacSi.MaKhoa))
                    {
                        pk.BacSi.ChuyenKhoa = db.ChuyenKhoas.FirstOrDefault(ck => ck.MaKhoa == pk.BacSi.MaKhoa);
                    }
                }

                // Chia thành 2 danh sách: chưa thanh toán và đã thanh toán
                var phieuKhamChuaThanhToan = allPhieuKhams
                    .Where(pk => !maPKDaThanhToan.Contains(pk.MaPK))
                    .ToList();

                var phieuKhamDaThanhToan = allPhieuKhams
                    .Where(pk => maPKDaThanhToan.Contains(pk.MaPK))
                    .ToList();

                // Truyền dữ liệu qua ViewBag
                ViewBag.PhieuKhamChuaThanhToan = phieuKhamChuaThanhToan;
                ViewBag.PhieuKhamDaThanhToan = phieuKhamDaThanhToan;
                ViewBag.MaPKTimKiem = maPKTimKiem;
                ViewBag.UserName = Session["UserName"];
                
                // Trả về view với model null (không dùng nữa)
                return View();
            }
        }

        // GET: ThuNgan/ChiTietPhieuKham
        public ActionResult ChiTietPhieuKham(string maPK)
        {
            if (Session["UserType"] == null) return RedirectToAction("Login", "Account");
            if (Session["UserType"].ToString() != "ThuNgan") return RedirectToAction("Login", "Account");

            if (string.IsNullOrEmpty(maPK))
            {
                TempData["ErrorMessage"] = "Mã phiếu khám không hợp lệ!";
                return RedirectToAction("Index");
            }

            using (var db = new EHealthCareContext())
            {
                // Lấy phiếu khám
                var phieuKham = db.PhieuKhams.FirstOrDefault(pk => pk.MaPK == maPK);
                if (phieuKham == null)
                {
                    TempData["ErrorMessage"] = "Không tìm thấy phiếu khám!";
                    return RedirectToAction("Index");
                }

                // Load thông tin bác sĩ và chuyên khoa
                if (phieuKham.BacSi == null && !string.IsNullOrEmpty(phieuKham.MaNV_BS))
                {
                    phieuKham.BacSi = db.BacSis.FirstOrDefault(bs => bs.MaNV == phieuKham.MaNV_BS);
                }
                if (phieuKham.BacSi != null && phieuKham.BacSi.ChuyenKhoa == null && !string.IsNullOrEmpty(phieuKham.BacSi.MaKhoa))
                {
                    phieuKham.BacSi.ChuyenKhoa = db.ChuyenKhoas.FirstOrDefault(ck => ck.MaKhoa == phieuKham.BacSi.MaKhoa);
                }

                // Load thông tin bệnh nhân
                if (phieuKham.BenhNhan == null && !string.IsNullOrEmpty(phieuKham.MaBN))
                {
                    phieuKham.BenhNhan = db.BenhNhans.FirstOrDefault(bn => bn.MaBN == phieuKham.MaBN);
                }

                // Load bảo hiểm của bệnh nhân
                BaoHiem baoHiem = null;
                if (!string.IsNullOrEmpty(phieuKham.MaBN))
                {
                    baoHiem = db.BaoHiems
                        .Where(bh => bh.MaBN == phieuKham.MaBN)
                        .FirstOrDefault();
                }
                ViewBag.BaoHiem = baoHiem;

                // Load đơn thuốc nếu có
                var donThuoc = db.DonThuocs.FirstOrDefault(dt => dt.MaPK == maPK);
                if (donThuoc != null)
                {
                    // Load chi tiết đơn thuốc
                    var chiTietList = db.ChiTietDonThuocs
                        .Where(ct => ct.MaDT == donThuoc.MaDT)
                        .ToList();
                    donThuoc.ChiTietDonThuocs = chiTietList;
                }

                // Kiểm tra đã thanh toán chưa
                var giaoDich = db.GiaoDichs.FirstOrDefault(gd => gd.MaPK == maPK);
                ViewBag.GiaoDich = giaoDich;
                ViewBag.DonThuoc = donThuoc;
                ViewBag.UserName = Session["UserName"];

                return View(phieuKham);
            }
        }

        // POST: ThuNgan/CapNhatGiaThuoc
        [HttpPost]
        public ActionResult CapNhatGiaThuoc(string maPK, string[] maCTDT, decimal?[] giaTien)
        {
            if (Session["UserType"] == null) return RedirectToAction("Login", "Account");
            if (Session["UserType"].ToString() != "ThuNgan") return RedirectToAction("Login", "Account");

            if (string.IsNullOrEmpty(maPK))
            {
                TempData["ErrorMessage"] = "Mã phiếu khám không hợp lệ!";
                return RedirectToAction("Index");
            }

            using (var db = new EHealthCareContext())
            {
                // Kiểm tra phiếu khám
                var phieuKham = db.PhieuKhams.FirstOrDefault(pk => pk.MaPK == maPK);
                if (phieuKham == null)
                {
                    TempData["ErrorMessage"] = "Không tìm thấy phiếu khám!";
                    return RedirectToAction("Index");
                }

                // Kiểm tra đã thanh toán chưa
                var daThanhToan = db.GiaoDichs.Any(gd => gd.MaPK == maPK);
                if (daThanhToan)
                {
                    TempData["ErrorMessage"] = "Phiếu khám này đã được thanh toán, không thể chỉnh sửa!";
                    return RedirectToAction("ChiTietPhieuKham", new { maPK = maPK });
                }

                // Cập nhật giá thuốc
                if (maCTDT != null && giaTien != null && maCTDT.Length == giaTien.Length)
                {
                    int soLuongCapNhat = 0;
                    for (int i = 0; i < maCTDT.Length; i++)
                    {
                        // Lấy giá trị ra biến trước khi dùng trong LINQ (tránh lỗi ArrayIndex)
                        string maCTDTValue = maCTDT[i];
                        decimal? giaTienValue = giaTien[i];
                        
                        if (!string.IsNullOrEmpty(maCTDTValue))
                        {
                            var chiTiet = db.ChiTietDonThuocs.FirstOrDefault(ct => ct.MaCTDT == maCTDTValue);
                            if (chiTiet != null)
                            {
                                // Chỉ cập nhật nếu giá trị hợp lệ (>= 0)
                                if (giaTienValue.HasValue && giaTienValue.Value >= 0)
                                {
                                    chiTiet.GiaTien = giaTienValue;
                                    soLuongCapNhat++;
                                }
                            }
                        }
                    }
                    if (soLuongCapNhat > 0)
                    {
                        db.SaveChanges();
                        TempData["SuccessMessage"] = $"Đã cập nhật giá cho {soLuongCapNhat} loại thuốc thành công!";
                    }
                    else
                    {
                        TempData["ErrorMessage"] = "Không có giá thuốc nào được cập nhật. Vui lòng kiểm tra lại giá trị nhập vào.";
                    }
                }
                else
                {
                    TempData["ErrorMessage"] = "Dữ liệu không hợp lệ. Vui lòng thử lại.";
                }

                return RedirectToAction("ChiTietPhieuKham", new { maPK = maPK });
            }
        }

        // POST: ThuNgan/XacNhanThanhToan
        [HttpPost]
        public ActionResult XacNhanThanhToan(string maPK)
        {
            if (Session["UserType"] == null) return RedirectToAction("Login", "Account");
            if (Session["UserType"].ToString() != "ThuNgan") return RedirectToAction("Login", "Account");

            if (string.IsNullOrEmpty(maPK))
            {
                TempData["ErrorMessage"] = "Mã phiếu khám không hợp lệ!";
                return RedirectToAction("Index");
            }

            using (var db = new EHealthCareContext())
            {
                // Kiểm tra phiếu khám có tồn tại và đã khám chưa
                var phieuKham = db.PhieuKhams.FirstOrDefault(pk => pk.MaPK == maPK && pk.TrangThai == "DaKham");
                if (phieuKham == null)
                {
                    TempData["ErrorMessage"] = "Không tìm thấy phiếu khám hoặc phiếu khám chưa được khám!";
                    return RedirectToAction("Index");
                }

                // Kiểm tra đã thanh toán chưa
                var daThanhToan = db.GiaoDichs.Any(gd => gd.MaPK == maPK);
                if (daThanhToan)
                {
                    TempData["ErrorMessage"] = "Phiếu khám này đã được thanh toán!";
                    return RedirectToAction("Index");
                }

                // Load thông tin bác sĩ và chuyên khoa để lấy tiền khám
                if (phieuKham.BacSi == null && !string.IsNullOrEmpty(phieuKham.MaNV_BS))
                {
                    phieuKham.BacSi = db.BacSis.FirstOrDefault(bs => bs.MaNV == phieuKham.MaNV_BS);
                }
                if (phieuKham.BacSi != null && phieuKham.BacSi.ChuyenKhoa == null && !string.IsNullOrEmpty(phieuKham.BacSi.MaKhoa))
                {
                    phieuKham.BacSi.ChuyenKhoa = db.ChuyenKhoas.FirstOrDefault(ck => ck.MaKhoa == phieuKham.BacSi.MaKhoa);
                }

                // Tính tiền khám
                decimal tienKham = phieuKham.BacSi?.ChuyenKhoa?.TienKham ?? 0;

                // Tính tổng tiền thuốc
                decimal tongTienThuoc = 0;
                var donThuoc = db.DonThuocs.FirstOrDefault(dt => dt.MaPK == maPK);
                if (donThuoc != null)
                {
                    var chiTietList = db.ChiTietDonThuocs
                        .Where(ct => ct.MaDT == donThuoc.MaDT)
                        .ToList();
                    tongTienThuoc = chiTietList.Sum(ct => ct.GiaTien ?? 0);
                }

                // Tổng chi phí
                decimal tongChiPhi = tienKham + tongTienThuoc;

                // Tính tiền bảo hiểm chi trả
                decimal tienBHChiTra = 0;
                BaoHiem baoHiem = null;
                if (!string.IsNullOrEmpty(phieuKham.MaBN))
                {
                    baoHiem = db.BaoHiems.FirstOrDefault(bh => bh.MaBN == phieuKham.MaBN);
                }
                if (baoHiem != null && baoHiem.TyLeChiTra.HasValue && baoHiem.GioiHanChiTra.HasValue)
                {
                    // Tính theo tỷ lệ chi trả
                    // TyLeChiTra được lưu dạng thập phân (0.5 = 50%, 0.8 = 80%)
                    decimal tienBHTheoTyLe = tongChiPhi * (decimal)baoHiem.TyLeChiTra.Value;
                    // Lấy giá trị nhỏ hơn giữa tiền theo tỷ lệ và giới hạn
                    tienBHChiTra = Math.Min(tienBHTheoTyLe, baoHiem.GioiHanChiTra.Value);
                }

                // Tiền bệnh nhân phải đóng (đảm bảo không âm)
                decimal tienBNPhaiDong = Math.Max(0, tongChiPhi - tienBHChiTra);

                // Tạo giao dịch thanh toán
                var maGD = "GD" + DateTime.Now.ToString("yyyyMMddHHmmss");
                var giaoDich = new GiaoDich
                {
                    MaGD = maGD,
                    MaPK = maPK,
                    NgayGD = DateTime.Now,
                    TongChiPhi = tongChiPhi,
                    TienBHChiTra = tienBHChiTra,
                    TienBNPhaiDong = tienBNPhaiDong,
                    PhuongThucTT = "TienMat" // Mặc định tiền mặt
                };

                db.GiaoDichs.Add(giaoDich);
                
                // Cập nhật trạng thái phiếu khám thành "DaThanhToan"
                phieuKham.TrangThai = "DaThanhToan";
                
                db.SaveChanges();

                TempData["SuccessMessage"] = $"Đã xác nhận thanh toán cho phiếu khám {maPK}! Tổng tiền: {tienBNPhaiDong:N0} VNĐ";
                return RedirectToAction("Index");
            }
        }
    }
}