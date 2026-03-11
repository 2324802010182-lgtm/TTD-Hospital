using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using EHealthCare.Models;

namespace EHealthCare.Controllers
{
    public class PhatThuocController : Controller
    {
        // GET: PhatThuoc/Test - Trang test (no authentication)
        public ActionResult Test()
        {
            return Content("PhatThuoc Controller is working! If you see this, the controller is OK.");
        }

        // GET: PhatThuoc/TestView - Test with simple view
        public ActionResult TestView()
        {
            ViewBag.Message = "This is a test view";
            return Content("<h1>PhatThuoc TestView Working!</h1><p>Controller can return content.</p>", "text/html");
        }

        // GET: PhatThuoc - Danh sách đơn thuốc cần phát và đã phát
        public ActionResult Index(string maPKTimKiem, string maPKLichSu)
        {
            if (Session["UserType"] == null) return RedirectToAction("Login", "Account");
            if (Session["UserType"].ToString() != "PhatThuoc") return RedirectToAction("Login", "Account");

            try
            {
                using (var db = new EHealthCareContext())
                {
                    // Lấy tất cả đơn thuốc từ các phiếu khám đã thanh toán
                    var danhSachDonThuoc = db.DonThuocs
                        .Where(dt => dt.PhieuKham.TrangThai == "DaThanhToan")
                        .OrderByDescending(dt => dt.NgayLap)
                        .ToList();

                    // Load thông tin phiếu khám và bệnh nhân
                    foreach (var dt in danhSachDonThuoc)
                    {
                        if (dt.PhieuKham == null)
                        {
                            dt.PhieuKham = db.PhieuKhams.FirstOrDefault(pk => pk.MaPK == dt.MaPK);
                        }
                        if (dt.PhieuKham != null && dt.PhieuKham.BenhNhan == null)
                        {
                            dt.PhieuKham.BenhNhan = db.BenhNhans.FirstOrDefault(bn => bn.MaBN == dt.PhieuKham.MaBN);
                        }
                        if (dt.PhieuKham != null && dt.PhieuKham.BacSi == null)
                        {
                            dt.PhieuKham.BacSi = db.BacSis.FirstOrDefault(bs => bs.MaNV == dt.PhieuKham.MaNV_BS);
                        }
                        // Load chi tiết đơn thuốc để đếm số lượng thuốc
                        if (dt.ChiTietDonThuocs == null || !dt.ChiTietDonThuocs.Any())
                        {
                            dt.ChiTietDonThuocs = db.ChiTietDonThuocs.Where(ct => ct.MaDT == dt.MaDT).ToList();
                        }
                    }

                    // Chia thành 2 danh sách: chưa phát và đã phát
                    var donThuocChuaPhat = danhSachDonThuoc
                        .Where(dt => string.IsNullOrEmpty(dt.MaNV_PhatThuoc))
                        .ToList();

                    var donThuocDaPhat = danhSachDonThuoc
                        .Where(dt => !string.IsNullOrEmpty(dt.MaNV_PhatThuoc))
                        .ToList();

                    // Tìm kiếm cho phần chưa phát
                    if (!string.IsNullOrEmpty(maPKTimKiem))
                    {
                        donThuocChuaPhat = donThuocChuaPhat
                            .Where(dt => dt.MaPK.Contains(maPKTimKiem))
                            .ToList();
                    }

                    // Tìm kiếm cho phần đã phát (lịch sử)
                    if (!string.IsNullOrEmpty(maPKLichSu))
                    {
                        donThuocDaPhat = donThuocDaPhat
                            .Where(dt => dt.MaPK.Contains(maPKLichSu))
                            .ToList();
                    }

                    // Truyền dữ liệu qua ViewBag
                    ViewBag.DonThuocChuaPhat = donThuocChuaPhat;
                    ViewBag.DonThuocDaPhat = donThuocDaPhat;
                    ViewBag.MaPKTimKiem = maPKTimKiem;
                    ViewBag.MaPKLichSu = maPKLichSu;
                    ViewBag.UserName = Session["UserName"];
                    ViewBag.MaNV = Session["MaNV"];

                    return View();
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Lỗi: " + ex.Message;
                ViewBag.UserName = Session["UserName"];
                ViewBag.DonThuocChuaPhat = new List<DonThuoc>();
                ViewBag.DonThuocDaPhat = new List<DonThuoc>();
                return View();
            }
        }

        // POST: PhatThuoc/XacNhanPhatThuoc
        [HttpPost]
        public ActionResult XacNhanPhatThuoc(string maDT)
        {
            if (Session["UserType"] == null) return RedirectToAction("Login", "Account");
            if (Session["UserType"].ToString() != "PhatThuoc") return RedirectToAction("Login", "Account");

            if (string.IsNullOrEmpty(maDT))
            {
                TempData["ErrorMessage"] = "Mã đơn thuốc không hợp lệ!";
                return RedirectToAction("Index");
            }

            using (var db = new EHealthCareContext())
            {
                // Tìm đơn thuốc
                var donThuoc = db.DonThuocs.FirstOrDefault(dt => dt.MaDT == maDT);
                if (donThuoc == null)
                {
                    TempData["ErrorMessage"] = "Không tìm thấy đơn thuốc!";
                    return RedirectToAction("Index");
                }

                // Kiểm tra đã phát chưa
                if (!string.IsNullOrEmpty(donThuoc.MaNV_PhatThuoc))
                {
                    TempData["ErrorMessage"] = "Đơn thuốc này đã được phát rồi!";
                    return RedirectToAction("Index");
                }

                // Cập nhật thông tin phát thuốc
                donThuoc.MaNV_PhatThuoc = Session["MaNV"] as string;
                donThuoc.NgayPhatThuoc = DateTime.Now;

                db.SaveChanges();

                TempData["SuccessMessage"] = $"Đã xác nhận phát thuốc cho đơn {maDT}!";
                return RedirectToAction("Index");
            }
        }

        // GET: PhatThuoc/ChiTietPhieuKham
        public ActionResult ChiTietPhieuKham(string maPK)
        {
            if (Session["UserType"] == null) return RedirectToAction("Login", "Account");
            if (Session["UserType"].ToString() != "PhatThuoc") return RedirectToAction("Login", "Account");

            if (string.IsNullOrEmpty(maPK))
            {
                return RedirectToAction("Index");
            }

            using (var db = new EHealthCareContext())
            {
                // Lấy thông tin phiếu khám
                var phieuKham = db.PhieuKhams.FirstOrDefault(pk => pk.MaPK == maPK);
                if (phieuKham == null)
                {
                    TempData["ErrorMessage"] = "Không tìm thấy phiếu khám!";
                    return RedirectToAction("Index");
                }

                // Load thông tin bệnh nhân
                if (phieuKham.BenhNhan == null)
                {
                    phieuKham.BenhNhan = db.BenhNhans.FirstOrDefault(bn => bn.MaBN == phieuKham.MaBN);
                }

                // Load thông tin bác sĩ
                if (phieuKham.BacSi == null)
                {
                    phieuKham.BacSi = db.BacSis.FirstOrDefault(bs => bs.MaNV == phieuKham.MaNV_BS);
                }

                // Load chuyên khoa
                if (phieuKham.BacSi != null && phieuKham.BacSi.ChuyenKhoa == null)
                {
                    phieuKham.BacSi.ChuyenKhoa = db.ChuyenKhoas.FirstOrDefault(ck => ck.MaKhoa == phieuKham.BacSi.MaKhoa);
                }

                // Load đơn thuốc
                var donThuoc = db.DonThuocs.FirstOrDefault(dt => dt.MaPK == maPK);
                if (donThuoc != null)
                {
                    // Load chi tiết đơn thuốc
                    donThuoc.ChiTietDonThuocs = db.ChiTietDonThuocs
                        .Where(ct => ct.MaDT == donThuoc.MaDT)
                        .ToList();
                    
                    // Load thông tin nhân viên phát thuốc (nếu đã phát)
                    if (!string.IsNullOrEmpty(donThuoc.MaNV_PhatThuoc))
                    {
                        donThuoc.NhanVienPhatThuoc = db.NhanViens.FirstOrDefault(nv => nv.MaNV == donThuoc.MaNV_PhatThuoc);
                    }
                }

                ViewBag.DonThuoc = donThuoc;
                ViewBag.UserName = Session["UserName"];

                return View(phieuKham);
            }
        }
    }
}

