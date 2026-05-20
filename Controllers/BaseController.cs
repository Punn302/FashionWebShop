using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace Web_Shop.Controllers
{
    public class BaseController : Controller
    {
        // GET: Base
        protected QL_ThoiTrangEntities data = new QL_ThoiTrangEntities();

        protected override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            // Luôn khởi tạo ViewBag.LoaiSP và ViewBag.ThuongHieu cho tất cả action
            ViewBag.LoaiSP = new SelectList(data.tblLoaiSP.ToList(), "MaLoai", "TenLoai");
            ViewBag.ThuongHieu = new SelectList(data.tblThuongHieu.ToList(), "MaThuongHieu", "TenThuongHieu");
            //  tính số lượng giỏ hàng
            if (Session["User"] != null)
            {
                var user = Session["User"] as tblKhachHang;
                ViewBag.CartCount = data.tblGioHang
                    .Where(x => x.MaKH == user.MaKH)
                    .Sum(x => x.SoLuong) ?? 0;
            }
            else
            {
                ViewBag.CartCount = 0;
            }

            base.OnActionExecuting(filterContext);
        }
    }
}