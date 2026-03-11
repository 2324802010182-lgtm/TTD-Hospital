using System;
using System.Linq;
using System.Web.Mvc;
using EHealthCare.Models;

namespace EHealthCare.Controllers
{
    public class AccountController : Controller
    {
        // GET: Account/Login
        [HttpGet]
        public ActionResult Login()
        {
            return View();
        }

        // POST: Account/Login
        [HttpPost]
        public ActionResult Login(string username, string password)
        {
            if (string.IsNullOrEmpty(username))
            {
                ViewBag.Error = "Vui lòng nhập tên đăng nhập";
                return View();
            }

            // Mật khẩu mặc định là "1" cho TẤT CẢ tài khoản
            string defaultPassword = "1";
            if (string.IsNullOrEmpty(password))
            {
                password = defaultPassword;
            }

            using (var db = new EHealthCareContext())
            {
                // 1. Tìm nhân viên (Bác sĩ, Thu ngân, Quản trị) theo mã nhân viên
                var nhanVien = db.NhanViens.FirstOrDefault(nv => nv.MaNV == username);
                
                if (nhanVien != null)
                {
                    // TẤT CẢ tài khoản đều chấp nhận mật khẩu "1"
                    // Bỏ qua mật khẩu trong database, luôn chấp nhận mật khẩu "1"
                    if (password != defaultPassword)
                    {
                        ViewBag.Error = "Mật khẩu không đúng. Mật khẩu mặc định là: 1";
                        return View();
                    }

                    // Lưu thông tin vào Session
                    Session["UserName"] = nhanVien.HoTen;
                    Session["UserType"] = nhanVien.ViTri;
                    Session["MaNV"] = nhanVien.MaNV;

                    // Chuyển hướng theo vai trò
                    switch (nhanVien.ViTri)
                    {
                        case "BacSi":
                            return RedirectToAction("Index", "BacSi");
                        case "ThuNgan":
                            return RedirectToAction("Index", "ThuNgan");
                        case "PhatThuoc":
                            return RedirectToAction("Index", "PhatThuoc");
                        case "QuanTri":
                            return RedirectToAction("Index", "QuanTri");
                        default:
                            ViewBag.Error = "Vai trò không hợp lệ";
                            return View();
                    }
                }

                // 2. Tìm bệnh nhân theo mã bảo hiểm (MaBH trong bảng BaoHiem)
                var baoHiem = db.BaoHiems.FirstOrDefault(bh => bh.MaBH == username);
                if (baoHiem != null)
                {
                    // Lấy thông tin bệnh nhân từ mã bảo hiểm
                    var benhNhan = db.BenhNhans.FirstOrDefault(bn => bn.MaBN == baoHiem.MaBN);
                    if (benhNhan != null)
                    {
                        // TẤT CẢ tài khoản đều chấp nhận mật khẩu "1"
                        if (password != defaultPassword)
                        {
                            ViewBag.Error = "Mật khẩu không đúng. Mật khẩu mặc định là: 1";
                            return View();
                        }

                        Session["UserName"] = benhNhan.HoTen;
                        Session["UserType"] = "BenhNhan";
                        Session["MaBN"] = benhNhan.MaBN;
                        Session["MaBH"] = baoHiem.MaBH;
                        return RedirectToAction("Index", "DangKy");
                    }
                }

                // 3. Cho phép bệnh nhân đăng nhập trực tiếp bằng Mã bệnh nhân (MaBN)
                var benhNhanLoginByMaBN = db.BenhNhans.FirstOrDefault(bn => bn.MaBN == username);
                if (benhNhanLoginByMaBN != null)
                {
                    if (password != defaultPassword)
                    {
                        ViewBag.Error = "Mật khẩu không đúng. Mật khẩu mặc định là: 1";
                        return View();
                    }

                    Session["UserName"] = benhNhanLoginByMaBN.HoTen;
                    Session["UserType"] = "BenhNhan";
                    Session["MaBN"] = benhNhanLoginByMaBN.MaBN;
                    // Không có mã bảo hiểm, nên không set Session[\"MaBH\"]
                    return RedirectToAction("Index", "DangKy");
                }

                ViewBag.Error = "Tên đăng nhập không tồn tại";
                return View();
            }
        }

        // GET: Account/RegisterBenhNhan
        [HttpGet]
        public ActionResult RegisterBenhNhan()
        {
            return View();
        }

        // POST: Account/RegisterBenhNhan
        [HttpPost]
        public ActionResult RegisterBenhNhan(string maBN, string hoTen, DateTime? ngaySinh, string gioiTinh, string sdt, string maBH, string loaiBH)
        {
            if (string.IsNullOrWhiteSpace(maBN) || string.IsNullOrWhiteSpace(hoTen) || string.IsNullOrWhiteSpace(maBH))
            {
                ViewBag.Error = "Vui lòng nhập đầy đủ Mã BN, Họ tên và Mã bảo hiểm.";
                return View();
            }

            using (var db = new EHealthCareContext())
            {
                if (db.BenhNhans.Any(bn => bn.MaBN == maBN))
                {
                    ViewBag.Error = "Mã bệnh nhân đã tồn tại.";
                    return View();
                }

                if (db.BaoHiems.Any(bh => bh.MaBH == maBH))
                {
                    ViewBag.Error = "Mã bảo hiểm đã tồn tại.";
                    return View();
                }

                var benhNhan = new BenhNhan
                {
                    MaBN = maBN,
                    HoTen = hoTen,
                    NgaySinh = ngaySinh,
                    GioiTinh = gioiTinh,
                    SDT = sdt,
                    KiemTraTheBH = true
                };

                var baoHiem = new BaoHiem
                {
                    MaBH = maBH,
                    MaBN = maBN,
                    LoaiBH = loaiBH,
                    PhiHangThang = null,
                    TyLeChiTra = null,
                    GioiHanChiTra = null
                };

                db.BenhNhans.Add(benhNhan);
                db.BaoHiems.Add(baoHiem);
                db.SaveChanges();
            }

            TempData["Success"] = "Đăng ký thành công. Vui lòng đăng nhập bằng Mã bảo hiểm và mật khẩu mặc định 1.";
            return RedirectToAction("Login");
        }

        // GET: Account/Logout
        public ActionResult Logout()
        {
            Session.Clear();
            return RedirectToAction("Login");
        }
    }
}
