using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Data.Entity;
using System.IO;

namespace Web_Shop.Controllers
{
    public class HomeController : BaseController
    {
        QL_ThoiTrangEntities data = new QL_ThoiTrangEntities();
        public ActionResult _TrangChu()
        {
            return View();
        }

        public ActionResult Index(string keyword = "", int? loai = null, int? thuonghieu = null, int? price = null, string sort = "", int page = 1)
        {
            var ds = data.tblSanPham
                .Include("tblThuongHieu")
                .Include("tblLoaiSP")
                .Include("tblKhuyenMai")
                .AsQueryable();

            // Lọc theo từ khóa
            if (!string.IsNullOrEmpty(keyword))
            {
                ds = ds.Where(x => x.TenSP.Contains(keyword));
            }

            // Lọc theo danh mục
            if (loai.HasValue)
            {
                ds = ds.Where(x => x.MaLoai == loai.Value);
            }

            // Lọc theo thương hiệu
            if (thuonghieu.HasValue)
            {
                ds = ds.Where(x => x.MaThuongHieu == thuonghieu.Value);
            }

            // Lọc theo giá (dựa trên giá sau khuyến mãi)
            if (price.HasValue)
            {
                ds = ds.ToList().Where(x =>
                {
                    var giaSauKM = GetGiaSauKhuyenMai(x);
                    switch (price.Value)
                    {
                        case 0: return giaSauKM >= 0 && giaSauKM <= 60000;
                        case 1: return giaSauKM > 60000 && giaSauKM <= 120000;
                        case 2: return giaSauKM > 120000;
                        default: return true;
                    }
                }).AsQueryable();
            }

            // Sắp xếp (dựa trên giá sau khuyến mãi)
            switch (sort)
            {
                case "1": // Giá tăng dần
                    ds = ds.ToList().OrderBy(x => GetGiaSauKhuyenMai(x)).AsQueryable();
                    break;
                case "2": // Giá giảm dần
                    ds = ds.ToList().OrderByDescending(x => GetGiaSauKhuyenMai(x)).AsQueryable();
                    break;
                case "3": // Tên A-Z
                    ds = ds.OrderBy(x => x.TenSP);
                    break;
                default:
                    ds = ds.OrderBy(x => x.MaSP);
                    break;
            }

            // Phân trang
            int pageSize = 8;
            int totalItems = ds.Count();
            int totalPages = (int)Math.Ceiling((double)totalItems / pageSize);

            var pagedProducts = ds.Skip((page - 1) * pageSize).Take(pageSize).ToList();

            // Lấy thông tin đánh giá cho từng sản phẩm
            var productIds = pagedProducts.Select(p => p.MaSP).ToList();
            var danhGiaDict = data.tblDanhGia
                .Where(d => productIds.Contains(d.MaSP ?? 0) && d.TrangThai == true)
                .GroupBy(d => d.MaSP)
                .ToDictionary(
                    g => g.Key ?? 0,
                    g => new
                    {
                        DiemTrungBinh = g.Average(d => d.Diem) ?? 0,
                        SoLuong = g.Count()
                    }
                );

            // Truyền dữ liệu ra view
            ViewBag.Keyword = keyword;
            ViewBag.SelectedLoai = loai;
            ViewBag.SelectedThuongHieu = thuonghieu;
            ViewBag.SelectedPrice = price;
            ViewBag.SelectedSort = sort;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.TotalItems = totalItems;
            ViewBag.DanhGiaDict = danhGiaDict;

            return View(pagedProducts);
        }

        public ActionResult _DanhMuc()
        {
            return PartialView(data.tblLoaiSP.ToList());
        }

        public ActionResult TimTheoDanhMuc(int id, int page = 1)
        {
            // Điều hướng về Index với tham số loai
            return RedirectToAction("Index", new { loai = id, page = page });
        }

        public ActionResult _ThuongHieu()
        {
            return PartialView(data.tblThuongHieu.ToList());
        }

        public ActionResult TimTheoThuongHieu(int id, int page = 1)
        {
            // Điều hướng về Index với tham số thuonghieu
            return RedirectToAction("Index", new { thuonghieu = id, page = page });
        }
        public ActionResult Detail(int id)
        {
            tblSanPham sanpham = data.tblSanPham
                .Include("tblHinhAnhs")
                .Include("tblThuongHieu")
                .Include("tblLoaiSP")
                .Include("tblTonKhoes.tblSize")
                .Include("tblTonKhoes.tblMauSac")
                .Include("tblKhuyenMai")
                .FirstOrDefault(x => x.MaSP == id);

            if (sanpham == null)
            {
                return HttpNotFound();
            }

            // Tính giá với khuyến mãi
            var giaInfo = GetGiaVoiKhuyenMai(sanpham);
            ViewBag.GiaHienThi = giaInfo.GiaHienThi;
            ViewBag.GiaGoc = giaInfo.GiaGoc;
            ViewBag.PhanTramGiam = giaInfo.PhanTramGiam;
            ViewBag.CoKhuyenMai = giaInfo.CoKhuyenMai;

            // Lấy đánh giá của sản phẩm - QUAN TRỌNG: Thêm Include
            var danhGiaList = data.tblDanhGia
                .Include(x => x.tblKhachHang) // Thêm dòng này
                .Where(x => x.MaSP == id && x.TrangThai == true)
                .OrderByDescending(x => x.NgayDanhGia)
                .Take(10)
                .ToList();

            // Tính điểm trung bình
            ViewBag.DiemTrungBinh = danhGiaList.Any()
                ? danhGiaList.Average(x => x.Diem) ?? 0
                : 0;
            ViewBag.SoLuongDanhGia = danhGiaList.Count;
            ViewBag.DanhGiaList = danhGiaList;

            // Phân bố sao
            var phanBoSao = new Dictionary<int, int>
    {
        {5, 0}, {4, 0}, {3, 0}, {2, 0}, {1, 0}
    };
            foreach (var dg in danhGiaList)
            {
                if (dg.Diem.HasValue && phanBoSao.ContainsKey(dg.Diem.Value))
                {
                    phanBoSao[dg.Diem.Value]++;
                }
            }
            ViewBag.PhanBoSao = phanBoSao;

            List<tblSanPham> ds = data.tblSanPham
                .Where(x => x.MaLoai == sanpham.MaLoai && x.MaSP != sanpham.MaSP)
                .Take(4)
                .ToList();

            ViewBag.SPLienQuan = ds;
            return View(sanpham);
        }

        // Hàm helper duy nhất xử lý giá với khuyến mãi
        private (decimal GiaHienThi, decimal GiaGoc, decimal? PhanTramGiam, bool CoKhuyenMai) GetGiaVoiKhuyenMai(tblSanPham sanPham)
        {
            // Giá gốc (nếu null thì dùng giá bán)
            decimal giaGoc = sanPham.GiaGoc ?? sanPham.GiaBan;
            decimal giaHienThi = sanPham.GiaBan;
            decimal? phanTramGiam = null;
            bool coKhuyenMai = false;

            DateTime now = DateTime.Now;

            // Kiểm tra khuyến mãi hợp lệ
            if (sanPham.tblKhuyenMai != null &&
                sanPham.tblKhuyenMai.TrangThai == true &&
                sanPham.tblKhuyenMai.NgayBatDau <= now &&
                sanPham.tblKhuyenMai.NgayKetThuc >= now &&
                sanPham.tblKhuyenMai.PhanTramGiam.HasValue &&
                sanPham.tblKhuyenMai.PhanTramGiam.Value > 0)
            {
                coKhuyenMai = true;
                phanTramGiam = sanPham.tblKhuyenMai.PhanTramGiam.Value;
                giaHienThi = giaGoc * (1 - phanTramGiam.Value / 100);
            }

            return (giaHienThi, giaGoc, phanTramGiam, coKhuyenMai);
        }

        // Hàm helper cho trang Index 
        private decimal GetGiaSauKhuyenMai(tblSanPham sanPham)
        {
            var giaInfo = GetGiaVoiKhuyenMai(sanPham);
            return giaInfo.GiaHienThi;
        }
        // AJAX: Lấy số lượng tồn theo size và màu
        [HttpGet]       
        public ActionResult GetSoLuongTon(int maSP, int? maSize, int? maMau)
        {
            try
            {
                int soLuong = 0;

                if (maSize.HasValue && maMau.HasValue)
                {
                    // Lấy theo cả size và màu
                    var tonKho = data.tblTonKho
                        .FirstOrDefault(x => x.MaSP == maSP &&
                                           x.MaSize == maSize &&
                                           x.MaMau == maMau);

                    soLuong = tonKho?.SoLuongTon ?? 0;
                }
                else if (maSize.HasValue)
                {
                    // Lấy tổng theo size
                    var tongSize = data.tblTonKho
                        .Where(x => x.MaSP == maSP && x.MaSize == maSize)
                        .Sum(x => x.SoLuongTon);

                    soLuong = tongSize ?? 0;
                }
                else if (maMau.HasValue)
                {
                    // Lấy tổng theo màu
                    var tongMau = data.tblTonKho
                        .Where(x => x.MaSP == maSP && x.MaMau == maMau)
                        .Sum(x => x.SoLuongTon);

                    soLuong = tongMau ?? 0;
                }
                else
                {
                    // Lấy tổng từ bảng sản phẩm
                    var sanPham = data.tblSanPham
                        .Where(x => x.MaSP == maSP)
                        .Select(x => new { x.SoLuongTon })
                        .FirstOrDefault();

                    if (sanPham != null)
                    {
                        soLuong = sanPham.SoLuongTon;
                    }
                }

                return Json(new
                {
                    success = true,
                    soLuong = soLuong,
                    message = ""
                }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    soLuong = 0,
                    message = ex.Message
                }, JsonRequestBehavior.AllowGet);
            }
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SubmitReview(int MaSP, int Diem, string NoiDung, HttpPostedFileBase HinhAnhFile)
        {
            if (Session["User"] == null)
            {
                return Json(new { success = false, message = "Vui lòng đăng nhập để đánh giá!" });
            }

            try
            {
                var user = Session["User"] as tblKhachHang;

                var danhGia = new tblDanhGia
                {
                    MaSP = MaSP,
                    MaKH = user.MaKH,
                    Diem = Diem,
                    NoiDung = NoiDung,
                    NgayDanhGia = DateTime.Now,
                    TrangThai = true // Mặc định duyệt luôn, hoặc để false chờ duyệt
                };

                // Xử lý upload hình ảnh
                if (HinhAnhFile != null && HinhAnhFile.ContentLength > 0)
                {
                    string fileName = $"review_{MaSP}_{user.MaKH}_{DateTime.Now:yyyyMMddHHmmss}{Path.GetExtension(HinhAnhFile.FileName)}";
                    string path = Path.Combine(Server.MapPath("~/Content/Images/Reviews/"), fileName);
                    HinhAnhFile.SaveAs(path);
                    danhGia.HinhAnh = fileName;
                }

                data.tblDanhGia.Add(danhGia);
                data.SaveChanges();

                return Json(new { success = true, message = "Cảm ơn bạn đã đánh giá sản phẩm!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi: " + ex.Message });
            }
        }
        // GET: Hỗ trợ khách hàng
        public ActionResult HoTro()
        {
            if (Session["User"] == null)
            {
                return RedirectToAction("Login", "User");
            }

            var user = Session["User"] as tblKhachHang;
            var tinNhan = data.tblTinNhanHoTro
                .Where(x => x.MaKH == user.MaKH)
                .OrderBy(x => x.NgayGui)
                .ToList();

            return View(tinNhan);
        }

        // POST: Gửi tin nhắn hỗ trợ
        [HttpPost]
        public ActionResult GuiTinNhanHoTro(string noiDung)
        {
            if (Session["User"] == null)
            {
                return RedirectToAction("Login", "User");
            }

            try
            {
                var user = Session["User"] as tblKhachHang;
                var tinNhan = new tblTinNhanHoTro
                {
                    MaKH = user.MaKH,
                    MaNV = null, // Chưa có NV phản hồi
                    NoiDung = noiDung,
                    NgayGui = DateTime.Now,
                    NguoiGui = "KH"
                };

                data.tblTinNhanHoTro.Add(tinNhan);
                data.SaveChanges();

                TempData["Success"] = "Tin nhắn đã được gửi thành công!";
                return RedirectToAction("HoTro");
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi: " + ex.Message;
                return RedirectToAction("HoTro");
            }
        }

        public ActionResult About()
        {
            ViewBag.Message = "Your application description page.";

            return View();
        }

        public ActionResult Contact()
        {
            ViewBag.Message = "Your contact page.";

            return View();
        }
    }
}
