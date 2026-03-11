using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using EHealthCare.Models;

namespace EHealthCare.Controllers
{
    public class BacSiController : Controller
    {
        // GET: BacSi - Danh sách bệnh nhân đang chờ khám
        public ActionResult Index()
        {
            if (Session["UserType"] == null) return RedirectToAction("Login", "Account");
            if (Session["UserType"].ToString() != "BacSi") return RedirectToAction("Login", "Account");

            string maBS = Session["MaNV"] as string;
            if (string.IsNullOrEmpty(maBS))
            {
                return RedirectToAction("Login", "Account");
            }

            using (var db = new EHealthCareContext())
            {
                // Lấy danh sách bệnh nhân đang chờ khám (ChoKham) và đang khám (DangKham) của bác sĩ này
                var phieuKhams = db.PhieuKhams
                    .Where(pk => pk.MaNV_BS == maBS && (pk.TrangThai == "ChoKham" || pk.TrangThai == "DangKham"))
                    .OrderBy(pk => pk.NgayKham)
                    .ToList();

                // Load thông tin bệnh nhân và tính số thứ tự
                var danhSachCho = new List<PhieuKhamViewModel>();
                int soThuTu = 1;

                foreach (var pk in phieuKhams)
                {
                    // Load thông tin bệnh nhân nếu chưa có
                    if (pk.BenhNhan == null)
                    {
                        pk.BenhNhan = db.BenhNhans.FirstOrDefault(bn => bn.MaBN == pk.MaBN);
                    }

                    // Tính số thứ tự chỉ cho các phiếu đang chờ
                    if (pk.TrangThai == "ChoKham")
                    {
                        soThuTu = db.PhieuKhams.Count(p => p.MaNV_BS == maBS && 
                            p.TrangThai == "ChoKham" && 
                            p.NgayKham <= pk.NgayKham);
                    }

                    danhSachCho.Add(new PhieuKhamViewModel
                    {
                        MaPK = pk.MaPK,
                        MaBN = pk.MaBN,
                        HoTenBN = pk.BenhNhan != null ? pk.BenhNhan.HoTen : "N/A",
                        NgayKham = pk.NgayKham,
                        SoThuTu = pk.TrangThai == "ChoKham" ? soThuTu : 0,
                        TrangThai = pk.TrangThai
                    });
                }

                ViewBag.UserName = Session["UserName"];
                ViewBag.MaBS = maBS;

                return View(danhSachCho);
            }
        }

        // GET: BacSi/KhamBenh - Form điền phiếu khám
        public ActionResult KhamBenh(string maPK)
        {
            if (Session["UserType"] == null) return RedirectToAction("Login", "Account");
            if (Session["UserType"].ToString() != "BacSi") return RedirectToAction("Login", "Account");

            if (string.IsNullOrEmpty(maPK))
            {
                return RedirectToAction("Index");
            }

            using (var db = new EHealthCareContext())
            {
                var phieuKham = db.PhieuKhams
                    .FirstOrDefault(pk => pk.MaPK == maPK);

                if (phieuKham == null)
                {
                    return RedirectToAction("Index");
                }

                // Load thông tin bệnh nhân
                if (phieuKham.BenhNhan == null)
                {
                    phieuKham.BenhNhan = db.BenhNhans.FirstOrDefault(bn => bn.MaBN == phieuKham.MaBN);
                }

                // Cập nhật trạng thái thành "DangKham"
                phieuKham.TrangThai = "DangKham";
                db.SaveChanges();

                ViewBag.UserName = Session["UserName"];
                return View(phieuKham);
            }
        }

        // POST: BacSi/LuuPhieuKham - Lưu phiếu khám và đơn thuốc
        [HttpPost]
        public ActionResult LuuPhieuKham(string maPK, string chuanDoan, string[] tenThuoc, 
            string[] lieuLuongSang, string[] lieuLuongTrua, string[] lieuLuongChieu, 
            string[] lieuLuongToi, string[] uongTruocSauAn)
        {
            if (Session["UserType"] == null) return RedirectToAction("Login", "Account");
            if (Session["UserType"].ToString() != "BacSi") return RedirectToAction("Login", "Account");

            if (string.IsNullOrEmpty(maPK))
            {
                return RedirectToAction("Index");
            }

            using (var db = new EHealthCareContext())
            {
                var phieuKham = db.PhieuKhams.FirstOrDefault(pk => pk.MaPK == maPK);
                if (phieuKham == null)
                {
                    return RedirectToAction("Index");
                }

                // Cập nhật chuẩn đoán
                phieuKham.ChuanDoan = chuanDoan;
                phieuKham.TrangThai = "DaKham";
                db.SaveChanges();

                // Tạo đơn thuốc nếu có
                if (tenThuoc != null && tenThuoc.Length > 0 && !string.IsNullOrEmpty(tenThuoc[0]))
                {
                    var donThuoc = new DonThuoc
                    {
                        MaDT = "DT" + DateTime.Now.ToString("yyyyMMddHHmmss") + maPK.Substring(Math.Max(0, maPK.Length - 3)),
                        MaPK = maPK,
                        NgayLap = DateTime.Now
                    };

                    db.DonThuocs.Add(donThuoc);
                    db.SaveChanges();

                    // Thêm chi tiết đơn thuốc
                    for (int i = 0; i < tenThuoc.Length; i++)
                    {
                        if (!string.IsNullOrEmpty(tenThuoc[i]))
                        {
                            var ticksStr = DateTime.Now.Ticks.ToString();
                            var chiTiet = new ChiTietDonThuoc
                            {
                                MaCTDT = "CT" + (ticksStr.Length > 10 ? ticksStr.Substring(ticksStr.Length - 10) : ticksStr) + i,
                                MaDT = donThuoc.MaDT,
                                TenThuoc = tenThuoc[i],
                                LieuLuongSang = (lieuLuongSang != null && i < lieuLuongSang.Length) ? lieuLuongSang[i] : "",
                                LieuLuongTrua = (lieuLuongTrua != null && i < lieuLuongTrua.Length) ? lieuLuongTrua[i] : "",
                                LieuLuongChieu = (lieuLuongChieu != null && i < lieuLuongChieu.Length) ? lieuLuongChieu[i] : "",
                                LieuLuongToi = (lieuLuongToi != null && i < lieuLuongToi.Length) ? lieuLuongToi[i] : "",
                                UongTruocSauAn = (uongTruocSauAn != null && i < uongTruocSauAn.Length) ? uongTruocSauAn[i] : "Sau"
                            };

                            db.ChiTietDonThuocs.Add(chiTiet);
                        }
                    }

                    db.SaveChanges();
                }

                TempData["SuccessMessage"] = "Đã lưu phiếu khám thành công!";
                return RedirectToAction("Index");
            }
        }

        // GET: BacSi/QuayLai - Quay lại và đặt lại trạng thái về ChoKham
        public ActionResult QuayLai(string maPK)
        {
            if (Session["UserType"] == null) return RedirectToAction("Login", "Account");
            if (Session["UserType"].ToString() != "BacSi") return RedirectToAction("Login", "Account");

            if (!string.IsNullOrEmpty(maPK))
            {
                using (var db = new EHealthCareContext())
                {
                    var phieuKham = db.PhieuKhams.FirstOrDefault(pk => pk.MaPK == maPK);
                    if (phieuKham != null && phieuKham.TrangThai == "DangKham")
                    {
                        // Đặt lại trạng thái về "ChoKham" nếu chưa lưu
                        phieuKham.TrangThai = "ChoKham";
                        db.SaveChanges();
                    }
                }
            }

            return RedirectToAction("Index");
        }

        // POST: BacSi/ChuyenSoTiepTheo - Chuyển số thứ tự tiếp theo
        [HttpPost]
        public ActionResult ChuyenSoTiepTheo()
        {
            if (Session["UserType"] == null) return RedirectToAction("Login", "Account");
            if (Session["UserType"].ToString() != "BacSi") return RedirectToAction("Login", "Account");

            string maBS = Session["MaNV"] as string;
            if (string.IsNullOrEmpty(maBS))
            {
                return RedirectToAction("Login", "Account");
            }

            using (var db = new EHealthCareContext())
            {
                // Tìm bệnh nhân đầu tiên đang chờ
                var phieuKhamTiepTheo = db.PhieuKhams
                    .Where(pk => pk.MaNV_BS == maBS && pk.TrangThai == "ChoKham")
                    .OrderBy(pk => pk.NgayKham)
                    .FirstOrDefault();

                if (phieuKhamTiepTheo != null)
                {
                    // Chuyển sang trạng thái "DangKham"
                    phieuKhamTiepTheo.TrangThai = "DangKham";
                    db.SaveChanges();

                    return RedirectToAction("KhamBenh", new { maPK = phieuKhamTiepTheo.MaPK });
                }

                TempData["InfoMessage"] = "Không còn bệnh nhân nào đang chờ.";
                return RedirectToAction("Index");
            }
        }
    }

    // ViewModel cho danh sách phiếu khám
    public class PhieuKhamViewModel
    {
        public string MaPK { get; set; }
        public string MaBN { get; set; }
        public string HoTenBN { get; set; }
        public DateTime? NgayKham { get; set; }
        public int SoThuTu { get; set; }
        public string TrangThai { get; set; }
    }
}
