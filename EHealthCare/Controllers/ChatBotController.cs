using System;
using System.Data.Entity;
using System.Linq;
using System.Text;
using System.Web.Mvc;
using EHealthCare.Models;

namespace EHealthCare.Controllers
{
    public class ChatBotController : Controller
    {
        [HttpGet]
        public ActionResult Index()
        {
            return View();
        }

        /// <summary>
        /// Cơ chế mới: nhận các câu hỏi dạng nút bấm (questionKey)
        /// và fallback cho text message nếu cần.
        /// </summary>
        [HttpPost]
        public JsonResult Ask(string message, string questionKey, string maKhoa, string maBS)
        {
            // 1. Ưu tiên xử lý theo questionKey (từ các ô vuông lựa chọn)
            if (!string.IsNullOrWhiteSpace(questionKey))
            {
                switch (questionKey)
                {
                    case "DoctorsToday":
                        return Json(new
                        {
                            success = true,
                            reply = GetDoctorsOnDutyToday()
                        }, JsonRequestBehavior.DenyGet);
                    case "TodayResults":
                        return Json(GetTodayResultsForCurrentPatient(), JsonRequestBehavior.DenyGet);
                    case "BookingSpecialties":
                        return Json(GetBookingSpecialties(), JsonRequestBehavior.DenyGet);
                    case "BookingDoctors":
                        return Json(GetBookingDoctors(maKhoa), JsonRequestBehavior.DenyGet);
                    case "BookingCapSo":
                        return Json(BookingCapSo(maBS), JsonRequestBehavior.DenyGet);
                    default:
                        return Json(new
                        {
                            success = false,
                            reply = "Loại câu hỏi chưa được hỗ trợ."
                        }, JsonRequestBehavior.DenyGet);
                }
            }

            // 2. Fallback: nếu sau này vẫn gửi message text tự do
            if (string.IsNullOrWhiteSpace(message))
            {
                return Json(new { success = false, reply = "Vui lòng chọn một câu hỏi có sẵn." }, JsonRequestBehavior.DenyGet);
            }

            string lower = message.ToLowerInvariant();
            string reply;

            if (lower.Contains("đăng nhập") || lower.Contains("dang nhap"))
            {
                reply = "Để đăng nhập, nhân viên dùng Mã nhân viên, bệnh nhân dùng Mã bảo hiểm hoặc Mã bệnh nhân, mật khẩu mặc định là 1.";
            }
            else if (lower.Contains("đăng ký") || lower.Contains("dang ky"))
            {
                reply = "Bạn có thể đăng ký tài khoản bệnh nhân tại mục Đăng ký bệnh nhân, sau đó đăng nhập bằng Mã bảo hiểm.";
            }
            else if (lower.Contains("giờ khám") || lower.Contains("thời gian khám") || lower.Contains("thoi gian kham"))
            {
                reply = "Giờ khám bệnh tùy thuộc vào lịch trực của bác sĩ. Bạn có thể đăng ký số để xem danh sách phòng khám phù hợp.";
            }
            else
            {
                reply = "Tôi đang trong phiên bản demo nên chỉ có thể trả lời một số câu hỏi cơ bản về đăng nhập/đăng ký. Bạn có thể liên hệ quầy hướng dẫn để được hỗ trợ chi tiết hơn.";
            }

            return Json(new { success = true, reply }, JsonRequestBehavior.DenyGet);
        }

        /// <summary>
        /// Lấy danh sách khoa và bác sĩ đang trực trong ngày hôm nay.
        /// </summary>
        private string GetDoctorsOnDutyToday()
        {
            var today = DateTime.Today;

            using (var db = new EHealthCareContext())
            {
                // Lọc lịch trực theo ngày hôm nay (bỏ phần giờ)
                var query = from lt in db.LichTrucs
                            join bs in db.BacSis on lt.MaNV equals bs.MaNV
                            join ck in db.ChuyenKhoas on bs.MaKhoa equals ck.MaKhoa
                            where DbFunctions.TruncateTime(lt.NgayTruc) == today
                            select new
                            {
                                BacSi = bs.HoTen,
                                Khoa = ck.TenKhoa,
                                lt.PhongKham
                            };

                var list = query
                    .ToList()
                    .GroupBy(x => x.Khoa)
                    .OrderBy(g => g.Key)
                    .ToList();

                if (!list.Any())
                {
                    return "Hôm nay chưa có dữ liệu lịch trực bác sĩ trong hệ thống.";
                }

                var sb = new StringBuilder();
                sb.AppendLine("Hôm nay các khoa sau đang có bác sĩ làm việc:");

                foreach (var group in list)
                {
                    sb.AppendLine("- Khoa " + group.Key + ":");
                    foreach (var item in group)
                    {
                        if (string.IsNullOrWhiteSpace(item.PhongKham))
                        {
                            sb.AppendLine("    • " + item.BacSi);
                        }
                        else
                        {
                            sb.AppendLine("    • " + item.BacSi + " (Phòng " + item.PhongKham + ")");
                        }
                    }
                }

                return sb.ToString();
            }
        }

        /// <summary>
        /// Lấy danh sách phiếu khám đã khám của bệnh nhân hiện tại trong ngày hôm nay.
        /// Trả về dữ liệu cấu trúc để chatbot hiển thị dạng các ô lựa chọn.
        /// </summary>
        private object GetTodayResultsForCurrentPatient()
        {
            var maBN = Session["MaBN"] as string;
            if (string.IsNullOrWhiteSpace(maBN))
            {
                return new
                {
                    success = false,
                    requiresLogin = true,
                    reply = "Bạn chưa đăng nhập bằng tài khoản bệnh nhân. Vui lòng đăng nhập để tra cứu kết quả khám."
                };
            }

            var today = DateTime.Today;

            using (var db = new EHealthCareContext())
            {
                var phieuList = db.PhieuKhams
                    .Include(pk => pk.BacSi.ChuyenKhoa)
                    .Where(pk =>
                        pk.MaBN == maBN &&
                        DbFunctions.TruncateTime(pk.NgayKham) == today &&
                        (pk.TrangThai == "DaKham" || pk.TrangThai == "DaThanhToan"))
                    .OrderBy(pk => pk.NgayKham)
                    .ToList()
                    .Select(pk => new
                    {
                        maPK = pk.MaPK,
                        ngayKham = pk.NgayKham,
                        trangThai = pk.TrangThai,
                        chuanDoan = pk.ChuanDoan,
                        bacSi = pk.BacSi != null ? pk.BacSi.HoTen : null,
                        khoa = pk.BacSi != null && pk.BacSi.ChuyenKhoa != null ? pk.BacSi.ChuyenKhoa.TenKhoa : null
                    })
                    .ToList();

                if (!phieuList.Any())
                {
                    return new
                    {
                        success = true,
                        hasData = false,
                        items = phieuList,
                        reply = "Hôm nay bạn chưa có phiếu khám đã khám trong hệ thống."
                    };
                }

                return new
                {
                    success = true,
                    hasData = true,
                    items = phieuList,
                    reply = string.Format("Hôm nay bạn có {0} phiếu khám đã khám. Vui lòng chọn phiếu cần xem.", phieuList.Count)
                };
            }
        }

        private object GetBookingSpecialties()
        {
            var maBN = Session["MaBN"] as string;
            if (string.IsNullOrWhiteSpace(maBN))
            {
                return new
                {
                    success = false,
                    requiresLogin = true,
                    reply = "Bạn chưa đăng nhập bằng tài khoản bệnh nhân. Vui lòng đăng nhập để đặt lịch khám."
                };
            }

            using (var db = new EHealthCareContext())
            {
                var items = db.ChuyenKhoas
                    .OrderBy(k => k.TenKhoa)
                    .Select(k => new
                    {
                        maKhoa = k.MaKhoa,
                        tenKhoa = k.TenKhoa
                    })
                    .ToList();

                return new
                {
                    success = true,
                    hasData = items.Any(),
                    items,
                    reply = items.Any() ? "Bạn muốn khám tại chuyên khoa nào?" : "Hiện chưa có danh sách chuyên khoa trong hệ thống."
                };
            }
        }

        private object GetBookingDoctors(string maKhoa)
        {
            if (string.IsNullOrWhiteSpace(maKhoa))
            {
                return new
                {
                    success = false,
                    hasData = false,
                    items = new object[0],
                    reply = "Chưa chọn chuyên khoa."
                };
            }

            var today = DateTime.Today;

            using (var db = new EHealthCareContext())
            {
                var query = from lt in db.LichTrucs
                            join bs in db.BacSis on lt.MaNV equals bs.MaNV
                            join ck in db.ChuyenKhoas on bs.MaKhoa equals ck.MaKhoa
                            where DbFunctions.TruncateTime(lt.NgayTruc) == today
                                  && bs.MaKhoa == maKhoa
                            select new
                            {
                                maNV = bs.MaNV,
                                hoTen = bs.HoTen,
                                tenKhoa = ck.TenKhoa,
                                phongKham = lt.PhongKham
                            };

                var list = query
                    .ToList()
                    .Select(x => new
                    {
                        x.maNV,
                        x.hoTen,
                        x.tenKhoa,
                        x.phongKham,
                        soNguoiCho = db.PhieuKhams.Count(pk => pk.MaNV_BS == x.maNV && pk.TrangThai == "ChoKham")
                    })
                    .OrderBy(x => x.hoTen)
                    .ToList();

                return new
                {
                    success = true,
                    hasData = list.Any(),
                    items = list,
                    reply = list.Any() ? "Vui lòng chọn bác sĩ bạn muốn khám:" : "Hôm nay chưa có bác sĩ trực cho chuyên khoa này."
                };
            }
        }

        private object BookingCapSo(string maBS)
        {
            var maBN = Session["MaBN"] as string;
            if (string.IsNullOrWhiteSpace(maBN))
            {
                return new
                {
                    success = false,
                    requiresLogin = true,
                    reply = "Bạn chưa đăng nhập bằng tài khoản bệnh nhân. Vui lòng đăng nhập để được cấp số."
                };
            }

            if (string.IsNullOrWhiteSpace(maBS))
            {
                return new { success = false, reply = "Không xác định bác sĩ." };
            }

            using (var db = new EHealthCareContext())
            {
                var bacSi = db.BacSis.Include(bs => bs.ChuyenKhoa).FirstOrDefault(b => b.MaNV == maBS);
                if (bacSi == null)
                {
                    return new { success = false, reply = "Không tìm thấy bác sĩ." };
                }

                int soNguoiCho = db.PhieuKhams.Count(pk => pk.MaNV_BS == maBS && (pk.TrangThai == "ChoKham" || pk.TrangThai == "DangKham"));
                int soThuTu = soNguoiCho + 1;

                string maPK = "PK" + DateTime.Now.ToString("yyyyMMddHHmmss");
                maPK += (maBN.Length >= 3 ? maBN.Substring(maBN.Length - 3) : (maBN ?? "000"));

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

                return new
                {
                    success = true,
                    maPK,
                    soThuTu,
                    tenKhoa = bacSi.ChuyenKhoa != null ? bacSi.ChuyenKhoa.TenKhoa : null,
                    bacSi = bacSi.HoTen
                };
            }
        }
    }
}
