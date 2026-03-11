using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using EHealthCare.Models;

namespace EHealthCare.Controllers
{
    public class DangKyController : Controller
    {

        // 1. Trang chủ: Quét thẻ và Chọn Khoa
        // GET: /DangKy/Index
        public ActionResult Index()
        {
            // Lấy thông tin bệnh nhân từ Session (đã đăng nhập bằng mã bảo hiểm)
            string maBN = Session["MaBN"] as string;
            if (string.IsNullOrEmpty(maBN))
            {
                return RedirectToAction("Login", "Account");
            }

            using (var db = new EHealthCareContext())
            {
                // Lấy thông tin bệnh nhân từ database
                var benhNhan = db.BenhNhans.FirstOrDefault(bn => bn.MaBN == maBN);
                if (benhNhan == null)
                {
                    return RedirectToAction("Login", "Account");
                }

                // Logic UC2.1: Lời chào cá nhân hóa
                int namSinh = benhNhan.NgaySinh.HasValue ? benhNhan.NgaySinh.Value.Year : DateTime.Now.Year;
                int tuoi = DateTime.Now.Year - namSinh;

                string loiChao = "Xin chào ";
                if (benhNhan.GioiTinh == "Nam")
                    loiChao += (tuoi > 50) ? "Bác " : "Anh ";
                else
                    loiChao += (tuoi > 50) ? "Bác " : "Chị ";
                loiChao += benhNhan.HoTen;

                ViewBag.LoiChao = loiChao;
                
                // Lấy danh sách chuyên khoa từ database
                var dsChuyenKhoa = db.ChuyenKhoas.ToList();
                ViewBag.DSChuyenKhoa = dsChuyenKhoa;

                return View(benhNhan);
            }
        }

        // 2. Xử lý Chọn Khoa -> Hiển thị Bác sĩ
        // POST: /DangKy/ChonKhoa
        [HttpPost]
        public ActionResult ChonKhoa(string maKhoa, string maBN)
        {
            if (string.IsNullOrEmpty(maKhoa)) return RedirectToAction("Index");
            if (string.IsNullOrEmpty(maBN)) return RedirectToAction("Index");

            using (var db = new EHealthCareContext())
            {
                var khoaSelected = db.ChuyenKhoas.FirstOrDefault(k => k.MaKhoa == maKhoa);
                if (khoaSelected == null) return RedirectToAction("Index");

                // Lọc bác sĩ theo chuyên khoa và đang trực (UC2.2)
                // TODO: Cần thêm logic kiểm tra ca trực và ngày trực
                var listBacSi = db.BacSis
                    .Where(bs => bs.MaKhoa == maKhoa)
                    .Select(bs => new BacSiViewModel
                    {
                        MaNV = bs.MaNV,
                        HoTen = bs.HoTen,
                        TenKhoa = bs.ChuyenKhoa != null ? bs.ChuyenKhoa.TenKhoa : khoaSelected.TenKhoa,
                        SoNguoiCho = db.PhieuKhams.Count(pk => pk.MaNV_BS == bs.MaNV && pk.TrangThai == "ChoKham")
                    })
                    .ToList();

                ViewBag.Khoa = khoaSelected;
                ViewBag.MaBN = maBN;

                return View("ChonBacSi", listBacSi);
            }
        }

        // 3. Xử lý Cấp số
        // POST: /DangKy/CapSo
        [HttpPost]
        public ActionResult CapSo(string maBS, string maBN)
        {
            if (string.IsNullOrEmpty(maBS) || string.IsNullOrEmpty(maBN))
                return RedirectToAction("Index");

            using (var db = new EHealthCareContext())
            {
                var bacSi = db.BacSis
                    .Include(bs => bs.ChuyenKhoa)
                    .FirstOrDefault(b => b.MaNV == maBS);
                if (bacSi == null) return RedirectToAction("Index");

                // Tính số thứ tự: số người đang chờ (ChoKham) + số người đang khám (DangKham) + 1
                int soNguoiCho = db.PhieuKhams.Count(pk => pk.MaNV_BS == maBS && (pk.TrangThai == "ChoKham" || pk.TrangThai == "DangKham"));
                int soThuTu = soNguoiCho + 1;

                // Tạo mã phiếu khám an toàn
                string maPK = "PK" + DateTime.Now.ToString("yyyyMMddHHmmss");
                if (!string.IsNullOrEmpty(maBN) && maBN.Length >= 3)
                {
                    maPK += maBN.Substring(maBN.Length - 3);
                }
                else
                {
                    maPK += maBN ?? "000";
                }

                // Tạo phiếu khám và lưu vào database
                var phieuKham = new PhieuKham
                {
                    MaPK = maPK,
                    MaBN = maBN,
                    MaNV_BS = maBS,
                    NgayKham = DateTime.Now,
                    TrangThai = "ChoKham"
                };

                db.PhieuKhams.Add(phieuKham);
                db.SaveChanges();

                // Load thông tin bác sĩ vào phiếu khám để hiển thị
                phieuKham.BacSi = bacSi;

                ViewBag.SoThuTu = soThuTu;
                ViewBag.TenKhoa = bacSi.ChuyenKhoa?.TenKhoa ?? "N/A";

                return View("KetQua", phieuKham);
            }
        }

        // 4. Danh sách phiếu khám của bệnh nhân
        // GET: /DangKy/DanhSachPhieuKham
        public ActionResult DanhSachPhieuKham()
        {
            string maBN = Session["MaBN"] as string;
            if (string.IsNullOrEmpty(maBN))
            {
                return RedirectToAction("Login", "Account");
            }

            using (var db = new EHealthCareContext())
            {
                // Lấy danh sách mã phiếu đã thanh toán
                var maPKDaThanhToan = db.GiaoDichs
                    .Select(gd => gd.MaPK)
                    .ToList();

                // Lấy tất cả phiếu khám đã khám (DaKham) và đã thanh toán (DaThanhToan) của bệnh nhân
                var allPhieuKhams = db.PhieuKhams
                    .Where(pk => pk.MaBN == maBN && (pk.TrangThai == "DaKham" || pk.TrangThai == "DaThanhToan"))
                    .OrderByDescending(pk => pk.NgayKham)
                    .ToList();

                // Load thông tin bác sĩ và chuyên khoa
                foreach (var pk in allPhieuKhams)
                {
                    if (pk.BacSi == null)
                    {
                        pk.BacSi = db.BacSis.FirstOrDefault(bs => bs.MaNV == pk.MaNV_BS);
                    }
                    if (pk.BacSi != null && pk.BacSi.ChuyenKhoa == null)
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
                ViewBag.UserName = Session["UserName"];
                
                return View();
            }
        }

        // 5. Chi tiết phiếu khám
        // GET: /DangKy/ChiTietPhieuKham
        public ActionResult ChiTietPhieuKham(string maPK)
        {
            string maBN = Session["MaBN"] as string;
            if (string.IsNullOrEmpty(maBN))
            {
                return RedirectToAction("Login", "Account");
            }

            if (string.IsNullOrEmpty(maPK))
            {
                return RedirectToAction("DanhSachPhieuKham");
            }

            using (var db = new EHealthCareContext())
            {
                // Lấy phiếu khám và kiểm tra quyền (chỉ bệnh nhân sở hữu mới xem được)
                var phieuKham = db.PhieuKhams
                    .FirstOrDefault(pk => pk.MaPK == maPK && pk.MaBN == maBN && pk.TrangThai == "DaKham");

                if (phieuKham == null)
                {
                    TempData["ErrorMessage"] = "Không tìm thấy phiếu khám hoặc bạn không có quyền xem.";
                    return RedirectToAction("DanhSachPhieuKham");
                }

                // Load thông tin bác sĩ
                if (phieuKham.BacSi == null)
                {
                    phieuKham.BacSi = db.BacSis.FirstOrDefault(bs => bs.MaNV == phieuKham.MaNV_BS);
                }
                if (phieuKham.BacSi != null && phieuKham.BacSi.ChuyenKhoa == null)
                {
                    phieuKham.BacSi.ChuyenKhoa = db.ChuyenKhoas.FirstOrDefault(ck => ck.MaKhoa == phieuKham.BacSi.MaKhoa);
                }

                // Load thông tin bệnh nhân
                if (phieuKham.BenhNhan == null)
                {
                    phieuKham.BenhNhan = db.BenhNhans.FirstOrDefault(bn => bn.MaBN == phieuKham.MaBN);
                }

                // Load đơn thuốc nếu có
                var donThuoc = db.DonThuocs.FirstOrDefault(dt => dt.MaPK == maPK);
                if (donThuoc != null)
                {
                    // Load chi tiết đơn thuốc và materialize ngay lập tức
                    var chiTietList = db.ChiTietDonThuocs
                        .Where(ct => ct.MaDT == donThuoc.MaDT)
                        .ToList();
                    
                    // Gán vào collection để tránh lazy loading sau khi dispose
                    donThuoc.ChiTietDonThuocs = chiTietList;
                }

                // Kiểm tra trạng thái thanh toán
                var daThanhToan = db.GiaoDichs.Any(gd => gd.MaPK == maPK);
                ViewBag.DaThanhToan = daThanhToan;

                ViewBag.DonThuoc = donThuoc;
                ViewBag.UserName = Session["UserName"];

                return View(phieuKham);
            }
        }

        // 6. API kiểm tra trạng thái phiếu khám (dùng cho thông báo)
        // GET: /DangKy/KiemTraTrangThai
        public JsonResult KiemTraTrangThai(string maPK)
        {
            if (string.IsNullOrEmpty(maPK))
            {
                return Json(new { success = false, message = "Mã phiếu không hợp lệ" }, JsonRequestBehavior.AllowGet);
            }

            string maBN = Session["MaBN"] as string;
            if (string.IsNullOrEmpty(maBN))
            {
                return Json(new { success = false, message = "Chưa đăng nhập" }, JsonRequestBehavior.AllowGet);
            }

            using (var db = new EHealthCareContext())
            {
                var phieuKham = db.PhieuKhams.FirstOrDefault(pk => pk.MaPK == maPK && pk.MaBN == maBN);
                
                if (phieuKham == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy phiếu khám" }, JsonRequestBehavior.AllowGet);
                }

                // Kiểm tra nếu đến lượt (trạng thái DangKham)
                if (phieuKham.TrangThai == "DangKham")
                {
                    // Load thông tin bác sĩ
                    if (phieuKham.BacSi == null)
                    {
                        phieuKham.BacSi = db.BacSis.FirstOrDefault(bs => bs.MaNV == phieuKham.MaNV_BS);
                    }

                    return Json(new 
                    { 
                        success = true, 
                        denLuot = true,
                        message = "Đã đến lượt của bạn! Vui lòng vào phòng khám.",
                        bacSi = phieuKham.BacSi?.HoTen ?? "Bác sĩ"
                    }, JsonRequestBehavior.AllowGet);
                }

                // Tính số người đang chờ trước
                int soNguoiCho = db.PhieuKhams.Count(pk => 
                    pk.MaNV_BS == phieuKham.MaNV_BS && 
                    pk.TrangThai == "ChoKham" && 
                    pk.NgayKham < phieuKham.NgayKham);

                return Json(new 
                { 
                    success = true, 
                    denLuot = false,
                    soNguoiCho = soNguoiCho,
                    trangThai = phieuKham.TrangThai
                }, JsonRequestBehavior.AllowGet);
            }
        }
    }
}