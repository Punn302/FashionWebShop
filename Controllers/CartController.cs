using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Data.Entity;
using Web_Shop.Models;

namespace Web_Shop.Controllers
{
    public class CartController : BaseController
    {
        QL_ThoiTrangEntities data = new QL_ThoiTrangEntities();

        // GET: Cart
        public ActionResult Index()
        {
            if (Session["User"] == null)
            {
                return RedirectToAction("Login", "User");
            }

            var user = Session["User"] as tblKhachHang;
            var cartItems = data.tblGioHang
                .Where(x => x.MaKH == user.MaKH)
                .Select(x => new CartItemViewModel
                {
                    MaGioHang = x.MaGioHang,
                    MaSP = x.MaSP,
                    TenSP = x.tblSanPham.TenSP,
                    AnhDaiDien = x.tblSanPham.AnhDaiDien,
                    GiaBan = x.tblSanPham.GiaBan , // Cast decimal? to decimal
                    SoLuong = x.SoLuong,
                    TenSize = x.tblSize != null ? x.tblSize.TenSize : "Không size",
                    TenMau = x.tblMauSac != null ? x.tblMauSac.TenMau : "Không màu",
                    SoLuongTon = x.tblSanPham.SoLuongTon , // Cast int? to int
                    MaSize = x.MaSize, // Giữ nguyên là int?
                    MaMau = x.MaMau // Giữ nguyên là int?
                })
                .ToList();

            return View(cartItems);
        }
        public ActionResult AddToCart(int id, int? size = null, int? color = null, int quantity = 1)
        {
            if (Session["User"] == null)
            {
                TempData["Error"] = "Vui lòng đăng nhập để thêm sản phẩm vào giỏ hàng";
                return RedirectToAction("Login", "User");
            }

            var user = Session["User"] as tblKhachHang;
            var product = data.tblSanPham.Find(id);

            if (product == null)
            {
                TempData["Error"] = "Sản phẩm không tồn tại";
                return RedirectToAction("Index", "Home");
            }

            if (product.SoLuongTon < quantity)
            {
                TempData["Error"] = "Số lượng sản phẩm không đủ";
                return RedirectToAction("Detail", "Home", new { id = id });
            }

            try
            {
                // Kiểm tra xem sản phẩm đã có trong giỏ hàng chưa
                var existingCartItem = data.tblGioHang
                    .FirstOrDefault(x => x.MaKH == user.MaKH && x.MaSP == id && x.MaSize == size && x.MaMau == color);

                if (existingCartItem != null)
                {
                    // Cập nhật số lượng
                    existingCartItem.SoLuong += quantity;
                }
                else
                {
                    // Thêm mới vào giỏ hàng
                    var cartItem = new tblGioHang
                    {
                        MaKH = user.MaKH,
                        MaSP = id,
                        MaSize = size ?? 0,
                        MaMau = color ?? 0,
                        SoLuong = quantity,
                        NgayThem = DateTime.Now
                    };
                    data.tblGioHang.Add(cartItem);
                }

                data.SaveChanges();
                TempData["Success"] = "Đã thêm sản phẩm vào giỏ hàng";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Có lỗi xảy ra khi thêm vào giỏ hàng: " + ex.Message;
                return RedirectToAction("Detail", "Home", new { id = id });
            }
        }

        public ActionResult UpdateCart(int id, int quantity)
        {
            var cartItem = data.tblGioHang.Find(id);
            if (cartItem != null && quantity > 0)
            {
                cartItem.SoLuong = quantity;
                data.SaveChanges();
            }
            return RedirectToAction("Index");
        }

        public ActionResult RemoveFromCart(int id)
        {
            var cartItem = data.tblGioHang.Find(id);
            if (cartItem != null)
            {
                data.tblGioHang.Remove(cartItem);
                data.SaveChanges();
                TempData["Success"] = "Đã xóa sản phẩm khỏi giỏ hàng";
            }
            return RedirectToAction("Index");
        }

        public ActionResult ClearCart()
        {
            if (Session["User"] != null)
            {
                var user = Session["User"] as tblKhachHang;
                var cartItems = data.tblGioHang.Where(x => x.MaKH == user.MaKH).ToList();

                // Sửa lại: Xóa từng item
                foreach (var item in cartItems)
                {
                    data.tblGioHang.Remove(item);
                }

                data.SaveChanges();
                TempData["Success"] = "Đã xóa toàn bộ giỏ hàng";
            }
            return RedirectToAction("Index");
        }

        public ActionResult PhuongThucThanhToan()
        {
            var paymentMethods = data.tblPhuongThucThanhToan
                .Where(x => x.TrangThai == true)
                .ToList();

            return PartialView("PhuongThucThanhToan", paymentMethods);
        }

        public ActionResult Checkout()
        {
            if (Session["User"] == null)
            {
                return RedirectToAction("Login", "User");
            }

            var user = Session["User"] as tblKhachHang;
            var cartItems = data.tblGioHang
                .Where(x => x.MaKH == user.MaKH)
                .Select(x => new CartItemViewModel
                {
                    MaGioHang = x.MaGioHang,
                    MaSP = x.MaSP,
                    TenSP = x.tblSanPham.TenSP,
                    AnhDaiDien = x.tblSanPham.AnhDaiDien,
                    GiaBan = x.tblSanPham.GiaBan,
                    SoLuong = x.SoLuong,
                    TenSize = x.tblSize != null ? x.tblSize.TenSize : "Không size",
                    TenMau = x.tblMauSac != null ? x.tblMauSac.TenMau : "Không màu",
                    SoLuongTon = x.tblSanPham.SoLuongTon,
                    MaSize = x.MaSize,
                    MaMau = x.MaMau
                })
                .ToList();

            if (!cartItems.Any())
            {
                TempData["Error"] = "Giỏ hàng trống!";
                return RedirectToAction("Index");
            }

            ViewBag.PaymentMethods = new SelectList(data.tblPhuongThucThanhToan.Where(x => x.TrangThai == true).ToList(), "MaPTTT", "TenPhuongThuc");

            return View(cartItems);
        }

        [HttpPost]
        public ActionResult Checkout(FormCollection form)
        {
            if (Session["User"] == null)
            {
                return RedirectToAction("Login", "User");
            }

            try
            {
                var user = Session["User"] as tblKhachHang;
                var paymentMethodId = int.Parse(form["paymentMethod"]);
                var shippingAddress = form["shippingAddress"];
                var note = form["note"];

                // Lấy giỏ hàng
                var cartItems = data.tblGioHang.Where(x => x.MaKH == user.MaKH).ToList();

                if (!cartItems.Any())
                {
                    TempData["Error"] = "Giỏ hàng trống!";
                    return RedirectToAction("Index");
                }

                // Tính tổng tiền
                var totalAmount = cartItems.Sum(x => (x.tblSanPham.GiaBan) * (x.SoLuong ?? 0));
                var shippingFee = totalAmount >= 500000 ? 0 : 30000;
                var finalTotal = totalAmount + shippingFee;

                // Xác định trạng thái thanh toán theo điều kiện
                bool isPaid = false;

                // Nếu phương thức thanh toán KHÔNG phải tiền mặt (1) thì đánh dấu đã thanh toán
                // Các phương thức khác (2, 3, ...) là online, chuyển khoản, etc.
                if (paymentMethodId != 1) // 1 = tiền mặt
                {
                    isPaid = true;
                }

                // Tạo hóa đơn
                var order = new tblHoaDon
                {
                    MaKH = user.MaKH,
                    MaPTTT = paymentMethodId,
                    NgayLap = DateTime.Now,
                    TongTien = finalTotal,
                    TinhTrang = 1, // Chờ xác nhận
                    DiaChiGiaoHang = shippingAddress,
                    PhiVanChuyen = shippingFee,
                    GhiChu = note,
                    DaThanhToan = isPaid, // Áp dụng điều kiện thanh toán
                    NgayTao = DateTime.Now
                };

                data.tblHoaDon.Add(order);
                data.SaveChanges();

                // Thêm chi tiết hóa đơn 
                foreach (var cartItem in cartItems)
                {
                    var orderDetail = new tblChiTietHoaDon
                    {
                        MaHD = order.MaHD,
                        MaSP = cartItem.MaSP ?? 0,
                        MaSize = cartItem.MaSize,
                        MaMau = cartItem.MaMau,
                        SoLuong = cartItem.SoLuong ?? 0,
                        GiaBan = cartItem.tblSanPham.GiaBan
                    };
                    data.tblChiTietHoaDon.Add(orderDetail);

                    // Cập nhật số lượng tồn
                    var product = data.tblSanPham.Find(cartItem.MaSP);
                    if (product != null)
                    {
                        product.SoLuongTon -= (cartItem.SoLuong ?? 0);
                    }
                }

                // Xóa giỏ hàng 
                foreach (var item in cartItems)
                {
                    data.tblGioHang.Remove(item);
                }

                data.SaveChanges();

                TempData["Success"] = "Đặt hàng thành công! Mã đơn hàng: " + order.MaHD;
                return RedirectToAction("Index", "Home");
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Có lỗi xảy ra khi đặt hàng: " + ex.Message;
                return RedirectToAction("Checkout");
            }
        }
    }
}