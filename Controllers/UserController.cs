using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using Web_Shop.Models;
using System.Data.Entity; 

namespace Web_Shop.Controllers
{
    public class UserController : BaseController
    {
        QL_ThoiTrangEntities data = new QL_ThoiTrangEntities();

        // GET: User
        public ActionResult Login()
        {
            return View();
        }

        public ActionResult LoginSubmit(FormCollection collect)
        {
            var email = collect["Email"];
            var password = collect["MatKhau"];

            // KIỂM TRA ADMIN TRƯỚC (Nhân viên với VaiTro = 1)
            tblNhanVien admin = data.tblNhanVien.FirstOrDefault(x => x.Email == email && x.MatKhau == password && x.VaiTro == 1);
            if (admin != null)
            {
                Session["Admin"] = admin;
                return RedirectToAction("Index", "Admin"); // Chuyển đến trang admin
            }

            // KIỂM TRA KHÁCH HÀNG
            tblKhachHang kh = data.tblKhachHang.FirstOrDefault(x => x.Email == email && x.MatKhau == password);
            if (kh != null)
            {
                Session["User"] = kh;
                return RedirectToAction("Index", "Home"); // Chuyển đến trang chủ khách hàng
            }
            tblNhanVien staff = data.tblNhanVien.FirstOrDefault(x => x.Email == email && x.MatKhau == password && x.VaiTro != 1);
            if (staff != null)
            {
                Session["Staff"] = staff;
                return RedirectToAction("Index", "Staff");
            }
            ViewBag.Error = "Thông tin đăng nhập không chính xác";
            return View("Login");
        }

        public ActionResult Logout()
        {
            Session["User"] = null;
            Session["Admin"] = null; // Xóa cả session admin
            Session["Staff"] = null; // Xóa cả session nhân viên
            return RedirectToAction("Index", "Home");
        }

        public ActionResult Register()
        {
            return View();
        }

        [HttpPost]
        public ActionResult RegisterSubmit(FormCollection collect)
        {
            try
            {
                var tenKH = collect["TenKH"];
                var email = collect["Email"];
                var matKhau = collect["MatKhau"];
                var xacNhanMatKhau = collect["XacNhanMatKhau"];
                var gioiTinh = collect["GioiTinh"];
                var ngaySinh = collect["NgaySinh"];
                var dienThoai = collect["DienThoai"];
                var diaChi = collect["DiaChi"];

                // Kiểm tra mật khẩu xác nhận
                if (matKhau != xacNhanMatKhau)
                {
                    ViewBag.Error = "Mật khẩu xác nhận không khớp";
                    return View("Register");
                }

                // Kiểm tra email đã tồn tại chưa
                var existingUser = data.tblKhachHang.FirstOrDefault(x => x.Email == email);
                if (existingUser != null)
                {
                    ViewBag.Error = "Email đã được sử dụng";
                    return View("Register");
                }

                // Tạo user mới
                var newUser = new tblKhachHang
                {
                    TenKH = tenKH,
                    Email = email,
                    MatKhau = matKhau,
                    GioiTinh = gioiTinh,
                    DienThoai = dienThoai,
                    DiaChi = diaChi,
                    TrangThai = true,
                    NgayTao = DateTime.Now
                };

                // Xử lý ngày sinh nếu có
                if (!string.IsNullOrEmpty(ngaySinh))
                {
                    newUser.NgaySinh = DateTime.Parse(ngaySinh);
                }

                data.tblKhachHang.Add(newUser);
                data.SaveChanges();

                ViewBag.Success = "Đăng ký thành công! Vui lòng đăng nhập.";
                return View("Login");
            }
            catch (Exception ex)
            {
                ViewBag.Error = "Đã có lỗi xảy ra: " + ex.Message;
                return View("Register");
            }
        }
        public ActionResult DonHang()
        {
            if (Session["User"] == null)
            {
                return RedirectToAction("Login", "User");
            }

            var user = Session["User"] as tblKhachHang;
            var donHang = data.tblHoaDon
                .Where(x => x.MaKH == user.MaKH)
                .OrderByDescending(x => x.NgayLap)
                .Select(x => new DonHangViewModel
                {
                    MaHD = x.MaHD,
                    NgayLap = x.NgayLap ?? DateTime.Now,
                    TongTien = x.TongTien ?? 0,
                    TinhTrang = x.tblTinhTrang.TinhTrangHoaDon,
                    DaThanhToan = x.DaThanhToan ?? false,
                    SoLuongSanPham = x.tblChiTietHoaDons.Sum(ct => ct.SoLuong) ?? 0
                })
                .ToList();

            return View(donHang);
        }

        public ActionResult ChiTietDonHang(int id)
        {
            if (Session["User"] == null)
            {
                return RedirectToAction("Login", "User");
            }

            var user = Session["User"] as tblKhachHang;

            // Sử dụng Include để load related data
            var donHang = data.tblHoaDon
                .Include(x => x.tblTinhTrang)
                .Include(x => x.tblPhuongThucThanhToan)
                .Include(x => x.tblChiTietHoaDons.Select(ct => ct.tblSanPham))
                .Include(x => x.tblChiTietHoaDons.Select(ct => ct.tblSize))
                .Include(x => x.tblChiTietHoaDons.Select(ct => ct.tblMauSac))
                .FirstOrDefault(x => x.MaHD == id && x.MaKH == user.MaKH);

            if (donHang == null)
            {
                return HttpNotFound();
            }

            // Tạo view model thủ công
            var viewModel = new ChiTietDonHangViewModel
            {
                MaHD = donHang.MaHD,
                NgayLap = donHang.NgayLap ?? DateTime.Now,
                TongTien = donHang.TongTien ?? 0,
                TinhTrang = donHang.tblTinhTrang?.TinhTrangHoaDon ?? "Không xác định",
                DaThanhToan = donHang.DaThanhToan ?? false,
                DiaChiGiaoHang = donHang.DiaChiGiaoHang,
                PhiVanChuyen = donHang.PhiVanChuyen ?? 0,
                GhiChu = donHang.GhiChu,
                TenPhuongThucTT = donHang.tblPhuongThucThanhToan?.TenPhuongThuc ?? "Không xác định",
                ChiTiet = donHang.tblChiTietHoaDons.Select(ct => new ChiTietDonHangItemViewModel
                {
                    TenSP = ct.tblSanPham?.TenSP ?? "Sản phẩm không tồn tại",
                    AnhDaiDien = ct.tblSanPham?.AnhDaiDien ?? "",
                    GiaBan = ct.GiaBan ?? 0,
                    SoLuong = ct.SoLuong ?? 0,
                    TenSize = ct.tblSize?.TenSize ?? "Không size",
                    TenMau = ct.tblMauSac?.TenMau ?? "Không màu",
                    ThanhTien = (ct.GiaBan ?? 0) * (ct.SoLuong ?? 0)
                }).ToList()
            };

            return View(viewModel);
        }

        public ActionResult TaiKhoan()
        {
            if (Session["User"] == null)
            {
                return RedirectToAction("Login", "User");
            }

            var user = Session["User"] as tblKhachHang;
            return View(user);
        }

        [HttpPost]
        public ActionResult CapNhatTaiKhoan(FormCollection form)
        {
            if (Session["User"] == null)
            {
                return RedirectToAction("Login", "User");
            }

            try
            {
                var user = Session["User"] as tblKhachHang;
                var userInDb = data.tblKhachHang.Find(user.MaKH);

                userInDb.TenKH = form["TenKH"];
                userInDb.Email = form["Email"];
                userInDb.DienThoai = form["DienThoai"];
                userInDb.DiaChi = form["DiaChi"];
                userInDb.GioiTinh = form["GioiTinh"];

                if (!string.IsNullOrEmpty(form["NgaySinh"]))
                {
                    userInDb.NgaySinh = DateTime.Parse(form["NgaySinh"]);
                }

                data.SaveChanges();

                // Cập nhật lại session
                Session["User"] = userInDb;

                TempData["Success"] = "Cập nhật thông tin thành công!";
                return RedirectToAction("TaiKhoan");
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Có lỗi xảy ra: " + ex.Message;
                return RedirectToAction("TaiKhoan");
            }
        }
        // GET: Đổi mật khẩu
        public ActionResult DoiMatKhau()
        {
            if (Session["User"] == null)
            {
                return RedirectToAction("Login", "User");
            }
            return View();
        }

        // POST: Xử lý đổi mật khẩu
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DoiMatKhau(DoiMatKhauViewModel model)
        {
            if (Session["User"] == null)
            {
                return RedirectToAction("Login", "User");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                var user = Session["User"] as tblKhachHang;
                var userInDb = data.tblKhachHang.Find(user.MaKH);

                // Kiểm tra mật khẩu hiện tại
                if (userInDb.MatKhau != model.MatKhauHienTai)
                {
                    ModelState.AddModelError("MatKhauHienTai", "Mật khẩu hiện tại không chính xác");
                    return View(model);
                }

                // Cập nhật mật khẩu mới
                userInDb.MatKhau = model.MatKhauMoi;
                data.SaveChanges();

                // Cập nhật lại session
                Session["User"] = userInDb;

                TempData["Success"] = "Đổi mật khẩu thành công!";
                return RedirectToAction("TaiKhoan");
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Có lỗi xảy ra: " + ex.Message;
                return View(model);
            }
        }
    }
}