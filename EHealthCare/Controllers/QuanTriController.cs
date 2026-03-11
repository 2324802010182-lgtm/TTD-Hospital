using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.Core.Objects;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using EHealthCare.Models;

namespace EHealthCare.Controllers
{
    public class QuanTriController : Controller
    {
        // Kiểm tra quyền truy cập
        private bool CheckPermission()
        {
            if (Session["UserType"] == null) return false;
            return Session["UserType"].ToString() == "QuanTri";
        }

        // GET: QuanTri - Dashboard tổng quan
        public ActionResult Index()
        {
            if (!CheckPermission()) return RedirectToAction("Login", "Account");

            using (var db = new EHealthCareContext())
            {
                // Thống kê tổng quan
                var today = DateTime.Now.Date;
                var tomorrow = today.AddDays(1);
                
                // Truyền từng giá trị riêng qua ViewBag thay vì anonymous type
                ViewBag.TongNhanVien = db.NhanViens.Count();
                ViewBag.TongBacSi = db.BacSis.Count();
                ViewBag.TongBenhNhan = db.BenhNhans.Count();
                ViewBag.TongChuyenKhoa = db.ChuyenKhoas.Count();
                ViewBag.TongPhieuKham = db.PhieuKhams.Count();
                ViewBag.PhieuKhamHomNay = db.PhieuKhams.Count(pk => pk.NgayKham.HasValue && pk.NgayKham.Value >= today && pk.NgayKham.Value < tomorrow);
                ViewBag.PhieuKhamChoKham = db.PhieuKhams.Count(pk => pk.TrangThai == "ChoKham");
                ViewBag.PhieuKhamDaKham = db.PhieuKhams.Count(pk => pk.TrangThai == "DaKham");
                
                ViewBag.UserName = Session["UserName"];
                return View();
            }
        }

        // ========== QUẢN LÝ NHÂN VIÊN ==========

        // GET: QuanTri/QuanLyNhanVien
        public ActionResult QuanLyNhanVien()
        {
            if (!CheckPermission()) return RedirectToAction("Login", "Account");

            using (var db = new EHealthCareContext())
            {
                var nhanViens = db.NhanViens
                    .OrderBy(nv => nv.MaNV)
                    .ToList();

                ViewBag.UserName = Session["UserName"];
                return View(nhanViens);
            }
        }

        // GET: QuanTri/ThemNhanVien
        public ActionResult ThemNhanVien()
        {
            if (!CheckPermission()) return RedirectToAction("Login", "Account");

            ViewBag.UserName = Session["UserName"];
            return View();
        }

        // POST: QuanTri/ThemNhanVien
        [HttpPost]
        public ActionResult ThemNhanVien(NhanVien nhanVien)
        {
            if (!CheckPermission()) return RedirectToAction("Login", "Account");

            if (ModelState.IsValid)
            {
                using (var db = new EHealthCareContext())
                {
                    // Kiểm tra mã nhân viên đã tồn tại chưa
                    if (db.NhanViens.Any(nv => nv.MaNV == nhanVien.MaNV))
                    {
                        ViewBag.Error = "Mã nhân viên đã tồn tại!";
                        ViewBag.UserName = Session["UserName"];
                        return View(nhanVien);
                    }

                    nhanVien.MatKhau = "1"; // Mật khẩu mặc định
                    db.NhanViens.Add(nhanVien);
                    db.SaveChanges();

                    TempData["SuccessMessage"] = "Thêm nhân viên thành công!";
                    return RedirectToAction("QuanLyNhanVien");
                }
            }

            ViewBag.UserName = Session["UserName"];
            return View(nhanVien);
        }

        // GET: QuanTri/SuaNhanVien
        public ActionResult SuaNhanVien(string maNV)
        {
            if (!CheckPermission()) return RedirectToAction("Login", "Account");

            if (string.IsNullOrEmpty(maNV))
            {
                return RedirectToAction("QuanLyNhanVien");
            }

            using (var db = new EHealthCareContext())
            {
                var nhanVien = db.NhanViens.FirstOrDefault(nv => nv.MaNV == maNV);
                if (nhanVien == null)
                {
                    TempData["ErrorMessage"] = "Không tìm thấy nhân viên!";
                    return RedirectToAction("QuanLyNhanVien");
                }

                ViewBag.UserName = Session["UserName"];
                return View(nhanVien);
            }
        }

        // POST: QuanTri/SuaNhanVien
        [HttpPost]
        public ActionResult SuaNhanVien(NhanVien nhanVien)
        {
            if (!CheckPermission()) return RedirectToAction("Login", "Account");

            if (ModelState.IsValid)
            {
                using (var db = new EHealthCareContext())
                {
                    var nv = db.NhanViens.FirstOrDefault(n => n.MaNV == nhanVien.MaNV);
                    if (nv == null)
                    {
                        TempData["ErrorMessage"] = "Không tìm thấy nhân viên!";
                        return RedirectToAction("QuanLyNhanVien");
                    }

                    nv.HoTen = nhanVien.HoTen;
                    nv.NgaySinh = nhanVien.NgaySinh;
                    nv.SDT = nhanVien.SDT;
                    nv.DiaChi = nhanVien.DiaChi;
                    nv.ViTri = nhanVien.ViTri;
                    // Không cập nhật mật khẩu ở đây

                    db.SaveChanges();
                    TempData["SuccessMessage"] = "Cập nhật nhân viên thành công!";
                    return RedirectToAction("QuanLyNhanVien");
                }
            }

            ViewBag.UserName = Session["UserName"];
            return View(nhanVien);
        }

        // POST: QuanTri/XoaNhanVien
        [HttpPost]
        public ActionResult XoaNhanVien(string maNV)
        {
            if (!CheckPermission()) return RedirectToAction("Login", "Account");

            if (string.IsNullOrEmpty(maNV))
            {
                TempData["ErrorMessage"] = "Mã nhân viên không hợp lệ!";
                return RedirectToAction("QuanLyNhanVien");
            }

            using (var db = new EHealthCareContext())
            {
                var nhanVien = db.NhanViens.FirstOrDefault(nv => nv.MaNV == maNV);
                if (nhanVien == null)
                {
                    TempData["ErrorMessage"] = "Không tìm thấy nhân viên!";
                    return RedirectToAction("QuanLyNhanVien");
                }

                // Kiểm tra xem có phải bác sĩ không (có thể có phiếu khám)
                var bacSi = db.BacSis.FirstOrDefault(bs => bs.MaNV == maNV);
                if (bacSi != null && db.PhieuKhams.Any(pk => pk.MaNV_BS == maNV))
                {
                    TempData["ErrorMessage"] = "Không thể xóa bác sĩ đã có phiếu khám!";
                    return RedirectToAction("QuanLyNhanVien");
                }

                db.NhanViens.Remove(nhanVien);
                db.SaveChanges();

                TempData["SuccessMessage"] = "Xóa nhân viên thành công!";
                return RedirectToAction("QuanLyNhanVien");
            }
        }

        // ========== QUẢN LÝ CHUYÊN KHOA ==========

        // GET: QuanTri/QuanLyChuyenKhoa
        public ActionResult QuanLyChuyenKhoa()
        {
            if (!CheckPermission()) return RedirectToAction("Login", "Account");

            using (var db = new EHealthCareContext())
            {
                var chuyenKhoas = db.ChuyenKhoas
                    .OrderBy(ck => ck.MaKhoa)
                    .ToList();

                ViewBag.UserName = Session["UserName"];
                return View(chuyenKhoas);
            }
        }

        // GET: QuanTri/ThemChuyenKhoa
        public ActionResult ThemChuyenKhoa()
        {
            if (!CheckPermission()) return RedirectToAction("Login", "Account");

            ViewBag.UserName = Session["UserName"];
            return View();
        }

        // POST: QuanTri/ThemChuyenKhoa
        [HttpPost]
        public ActionResult ThemChuyenKhoa(ChuyenKhoa chuyenKhoa)
        {
            if (!CheckPermission()) return RedirectToAction("Login", "Account");

            if (ModelState.IsValid)
            {
                using (var db = new EHealthCareContext())
                {
                    if (db.ChuyenKhoas.Any(ck => ck.MaKhoa == chuyenKhoa.MaKhoa))
                    {
                        ViewBag.Error = "Mã chuyên khoa đã tồn tại!";
                        ViewBag.UserName = Session["UserName"];
                        return View(chuyenKhoa);
                    }

                    db.ChuyenKhoas.Add(chuyenKhoa);
                    db.SaveChanges();

                    TempData["SuccessMessage"] = "Thêm chuyên khoa thành công!";
                    return RedirectToAction("QuanLyChuyenKhoa");
                }
            }

            ViewBag.UserName = Session["UserName"];
            return View(chuyenKhoa);
        }

        // GET: QuanTri/SuaChuyenKhoa
        public ActionResult SuaChuyenKhoa(string maKhoa)
        {
            if (!CheckPermission()) return RedirectToAction("Login", "Account");

            if (string.IsNullOrEmpty(maKhoa))
            {
                return RedirectToAction("QuanLyChuyenKhoa");
            }

            using (var db = new EHealthCareContext())
            {
                var chuyenKhoa = db.ChuyenKhoas.FirstOrDefault(ck => ck.MaKhoa == maKhoa);
                if (chuyenKhoa == null)
                {
                    TempData["ErrorMessage"] = "Không tìm thấy chuyên khoa!";
                    return RedirectToAction("QuanLyChuyenKhoa");
                }

                ViewBag.UserName = Session["UserName"];
                return View(chuyenKhoa);
            }
        }

        // POST: QuanTri/SuaChuyenKhoa
        [HttpPost]
        public ActionResult SuaChuyenKhoa(ChuyenKhoa chuyenKhoa)
        {
            if (!CheckPermission()) return RedirectToAction("Login", "Account");

            if (ModelState.IsValid)
            {
                using (var db = new EHealthCareContext())
                {
                    var ck = db.ChuyenKhoas.FirstOrDefault(c => c.MaKhoa == chuyenKhoa.MaKhoa);
                    if (ck == null)
                    {
                        TempData["ErrorMessage"] = "Không tìm thấy chuyên khoa!";
                        return RedirectToAction("QuanLyChuyenKhoa");
                    }

                    ck.TenKhoa = chuyenKhoa.TenKhoa;
                    ck.TienKham = chuyenKhoa.TienKham;

                    db.SaveChanges();
                    TempData["SuccessMessage"] = "Cập nhật chuyên khoa thành công!";
                    return RedirectToAction("QuanLyChuyenKhoa");
                }
            }

            ViewBag.UserName = Session["UserName"];
            return View(chuyenKhoa);
        }

        // POST: QuanTri/XoaChuyenKhoa
        [HttpPost]
        public ActionResult XoaChuyenKhoa(string maKhoa)
        {
            if (!CheckPermission()) return RedirectToAction("Login", "Account");

            if (string.IsNullOrEmpty(maKhoa))
            {
                TempData["ErrorMessage"] = "Mã chuyên khoa không hợp lệ!";
                return RedirectToAction("QuanLyChuyenKhoa");
            }

            using (var db = new EHealthCareContext())
            {
                var chuyenKhoa = db.ChuyenKhoas.FirstOrDefault(ck => ck.MaKhoa == maKhoa);
                if (chuyenKhoa == null)
                {
                    TempData["ErrorMessage"] = "Không tìm thấy chuyên khoa!";
                    return RedirectToAction("QuanLyChuyenKhoa");
                }

                // Kiểm tra xem có bác sĩ nào đang sử dụng chuyên khoa này không
                if (db.BacSis.Any(bs => bs.MaKhoa == maKhoa))
                {
                    TempData["ErrorMessage"] = "Không thể xóa chuyên khoa đang có bác sĩ!";
                    return RedirectToAction("QuanLyChuyenKhoa");
                }

                db.ChuyenKhoas.Remove(chuyenKhoa);
                db.SaveChanges();

                TempData["SuccessMessage"] = "Xóa chuyên khoa thành công!";
                return RedirectToAction("QuanLyChuyenKhoa");
            }
        }

        // ========== QUẢN LÝ CA TRỰC ==========

        // GET: QuanTri/QuanLyCaTruc
        public ActionResult QuanLyCaTruc(DateTime? tuNgay, DateTime? denNgay, string maCa, string maNV)
        {
            if (!CheckPermission()) return RedirectToAction("Login", "Account");

            using (var db = new EHealthCareContext())
            {
                // Lấy danh sách lịch trực với thông tin bác sĩ và ca trực
                var query = db.LichTrucs.AsQueryable();

                // Lọc theo ngày bắt đầu
                if (tuNgay.HasValue)
                {
                    var tuNgayStart = tuNgay.Value.Date;
                    query = query.Where(lt => lt.NgayTruc >= tuNgayStart);
                }

                // Lọc theo ngày kết thúc
                if (denNgay.HasValue)
                {
                    var denNgayEnd = denNgay.Value.Date.AddDays(1);
                    query = query.Where(lt => lt.NgayTruc < denNgayEnd);
                }

                // Lọc theo ca trực
                if (!string.IsNullOrEmpty(maCa))
                {
                    query = query.Where(lt => lt.MaCa == maCa);
                }

                // Lọc theo bác sĩ
                if (!string.IsNullOrEmpty(maNV))
                {
                    query = query.Where(lt => lt.MaNV == maNV);
                }

                var lichTrucs = query
                    .OrderByDescending(lt => lt.NgayTruc)
                    .ThenBy(lt => lt.MaCa)
                    .ToList();

                // Load thông tin bác sĩ và ca trực
                foreach (var lt in lichTrucs)
                {
                    if (lt.BacSi == null)
                    {
                        lt.BacSi = db.BacSis.FirstOrDefault(bs => bs.MaNV == lt.MaNV);
                    }
                    if (lt.CaTruc == null)
                    {
                        lt.CaTruc = db.CaTrucs.FirstOrDefault(ca => ca.MaCa == lt.MaCa);
                    }
                }

                // Lấy danh sách ca trực và bác sĩ cho dropdown filter
                ViewBag.CaTrucs = db.CaTrucs.OrderBy(ca => ca.MaCa).ToList();
                ViewBag.BacSis = db.BacSis.OrderBy(bs => bs.HoTen).ToList();
                
                // Giữ lại giá trị filter để hiển thị lại
                ViewBag.TuNgay = tuNgay;
                ViewBag.DenNgay = denNgay;
                ViewBag.MaCaSelected = maCa;
                ViewBag.MaNVSelected = maNV;
                
                ViewBag.UserName = Session["UserName"];
                return View(lichTrucs);
            }
        }

        // GET: QuanTri/ThemLichTruc
        public ActionResult ThemLichTruc()
        {
            if (!CheckPermission()) return RedirectToAction("Login", "Account");

            using (var db = new EHealthCareContext())
            {
                // Lấy danh sách bác sĩ và ca trực
                ViewBag.BacSis = db.BacSis
                    .OrderBy(bs => bs.HoTen)
                    .ToList();
                ViewBag.CaTrucs = db.CaTrucs
                    .OrderBy(ca => ca.MaCa)
                    .ToList();

                ViewBag.UserName = Session["UserName"];
                return View();
            }
        }

        // POST: QuanTri/ThemLichTruc
        [HttpPost]
        public ActionResult ThemLichTruc(string maNV, string maCa, DateTime ngayTruc, string phongKham)
        {
            if (!CheckPermission()) return RedirectToAction("Login", "Account");

            if (string.IsNullOrEmpty(maNV) || string.IsNullOrEmpty(maCa))
            {
                ViewBag.Error = "Vui lòng chọn bác sĩ và ca trực!";
                using (var db = new EHealthCareContext())
                {
                    ViewBag.BacSis = db.BacSis.OrderBy(bs => bs.HoTen).ToList();
                    ViewBag.CaTrucs = db.CaTrucs.OrderBy(ca => ca.MaCa).ToList();
                }
                ViewBag.UserName = Session["UserName"];
                return View();
            }

            using (var db = new EHealthCareContext())
            {
                // Kiểm tra xem đã có lịch trực này chưa
                var ngayTrucStart = ngayTruc.Date;
                var ngayTrucEnd = ngayTrucStart.AddDays(1);
                var existing = db.LichTrucs.FirstOrDefault(lt => 
                    lt.MaNV == maNV && lt.MaCa == maCa && 
                    lt.NgayTruc >= ngayTrucStart && lt.NgayTruc < ngayTrucEnd);
                
                if (existing != null)
                {
                    ViewBag.Error = "Bác sĩ đã có lịch trực cho ca này trong ngày này!";
                    ViewBag.BacSis = db.BacSis.OrderBy(bs => bs.HoTen).ToList();
                    ViewBag.CaTrucs = db.CaTrucs.OrderBy(ca => ca.MaCa).ToList();
                    ViewBag.UserName = Session["UserName"];
                    return View();
                }

                var lichTruc = new LichTruc
                {
                    MaNV = maNV,
                    MaCa = maCa,
                    NgayTruc = ngayTruc.Date,
                    PhongKham = phongKham
                };

                db.LichTrucs.Add(lichTruc);
                db.SaveChanges();

                TempData["SuccessMessage"] = "Thêm lịch trực thành công!";
                return RedirectToAction("QuanLyCaTruc");
            }
        }

        // GET: QuanTri/SuaLichTruc
        public ActionResult SuaLichTruc(string maNV, string maCa, DateTime ngayTruc)
        {
            if (!CheckPermission()) return RedirectToAction("Login", "Account");

            if (string.IsNullOrEmpty(maNV) || string.IsNullOrEmpty(maCa))
            {
                return RedirectToAction("QuanLyCaTruc");
            }

            using (var db = new EHealthCareContext())
            {
                var ngayTrucStart = ngayTruc.Date;
                var ngayTrucEnd = ngayTrucStart.AddDays(1);
                var lichTruc = db.LichTrucs.FirstOrDefault(lt => 
                    lt.MaNV == maNV && lt.MaCa == maCa && 
                    lt.NgayTruc >= ngayTrucStart && lt.NgayTruc < ngayTrucEnd);
                
                if (lichTruc == null)
                {
                    TempData["ErrorMessage"] = "Không tìm thấy lịch trực!";
                    return RedirectToAction("QuanLyCaTruc");
                }

                // Load thông tin bác sĩ và ca trực
                if (lichTruc.BacSi == null)
                {
                    lichTruc.BacSi = db.BacSis.FirstOrDefault(bs => bs.MaNV == lichTruc.MaNV);
                }
                if (lichTruc.CaTruc == null)
                {
                    lichTruc.CaTruc = db.CaTrucs.FirstOrDefault(ca => ca.MaCa == lichTruc.MaCa);
                }

                ViewBag.BacSis = db.BacSis.OrderBy(bs => bs.HoTen).ToList();
                ViewBag.CaTrucs = db.CaTrucs.OrderBy(ca => ca.MaCa).ToList();
                ViewBag.UserName = Session["UserName"];
                return View(lichTruc);
            }
        }

        // POST: QuanTri/SuaLichTruc
        [HttpPost]
        public ActionResult SuaLichTruc(string maNV, string maCa, DateTime ngayTruc, string phongKham, string maCaMoi, DateTime ngayTrucMoi)
        {
            if (!CheckPermission()) return RedirectToAction("Login", "Account");

            if (string.IsNullOrEmpty(maNV) || string.IsNullOrEmpty(maCa))
            {
                return RedirectToAction("QuanLyCaTruc");
            }

            using (var db = new EHealthCareContext())
            {
                var ngayTrucStart = ngayTruc.Date;
                var ngayTrucEnd = ngayTrucStart.AddDays(1);
                var lichTruc = db.LichTrucs.FirstOrDefault(lt => 
                    lt.MaNV == maNV && lt.MaCa == maCa && 
                    lt.NgayTruc >= ngayTrucStart && lt.NgayTruc < ngayTrucEnd);
                
                if (lichTruc == null)
                {
                    TempData["ErrorMessage"] = "Không tìm thấy lịch trực!";
                    return RedirectToAction("QuanLyCaTruc");
                }

                // Nếu thay đổi ca hoặc ngày, kiểm tra xung đột
                var ngayTrucMoiStart = ngayTrucMoi.Date;
                var ngayTrucMoiEnd = ngayTrucMoiStart.AddDays(1);
                if ((maCaMoi != maCa || ngayTrucMoiStart != ngayTrucStart) && !string.IsNullOrEmpty(maCaMoi))
                {
                    var existing = db.LichTrucs.FirstOrDefault(lt => 
                        lt.MaNV == maNV && lt.MaCa == maCaMoi && 
                        lt.NgayTruc >= ngayTrucMoiStart && lt.NgayTruc < ngayTrucMoiEnd &&
                        !(lt.MaNV == maNV && lt.MaCa == maCa && lt.NgayTruc >= ngayTrucStart && lt.NgayTruc < ngayTrucEnd));
                    
                    if (existing != null)
                    {
                        TempData["ErrorMessage"] = "Bác sĩ đã có lịch trực cho ca này trong ngày này!";
                        return RedirectToAction("SuaLichTruc", new { maNV, maCa, ngayTruc });
                    }

                    // Xóa lịch cũ và tạo lịch mới
                    db.LichTrucs.Remove(lichTruc);
                    var lichTrucMoi = new LichTruc
                    {
                        MaNV = maNV,
                        MaCa = maCaMoi,
                        NgayTruc = ngayTrucMoi.Date,
                        PhongKham = phongKham
                    };
                    db.LichTrucs.Add(lichTrucMoi);
                }
                else
                {
                    // Chỉ cập nhật phòng khám
                    lichTruc.PhongKham = phongKham;
                }

                db.SaveChanges();
                TempData["SuccessMessage"] = "Cập nhật lịch trực thành công!";
                return RedirectToAction("QuanLyCaTruc");
            }
        }

        // POST: QuanTri/XoaLichTruc
        [HttpPost]
        public ActionResult XoaLichTruc(string maNV, string maCa, DateTime ngayTruc)
        {
            if (!CheckPermission()) return RedirectToAction("Login", "Account");

            if (string.IsNullOrEmpty(maNV) || string.IsNullOrEmpty(maCa))
            {
                TempData["ErrorMessage"] = "Thông tin không hợp lệ!";
                return RedirectToAction("QuanLyCaTruc");
            }

            using (var db = new EHealthCareContext())
            {
                var ngayTrucStart = ngayTruc.Date;
                var ngayTrucEnd = ngayTrucStart.AddDays(1);
                var lichTruc = db.LichTrucs.FirstOrDefault(lt => 
                    lt.MaNV == maNV && lt.MaCa == maCa && 
                    lt.NgayTruc >= ngayTrucStart && lt.NgayTruc < ngayTrucEnd);
                
                if (lichTruc == null)
                {
                    TempData["ErrorMessage"] = "Không tìm thấy lịch trực!";
                    return RedirectToAction("QuanLyCaTruc");
                }

                db.LichTrucs.Remove(lichTruc);
                db.SaveChanges();

                TempData["SuccessMessage"] = "Xóa lịch trực thành công!";
                return RedirectToAction("QuanLyCaTruc");
            }
        }
    }
}