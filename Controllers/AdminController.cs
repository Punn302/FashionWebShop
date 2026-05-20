using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using Web_Shop.Models;
using System.Data.Entity;
using System.IO;


namespace Web_Shop.Controllers
{
    public class AdminController : Controller
    {
        QL_ThoiTrangEntities data = new QL_ThoiTrangEntities();
        // GET: Admin
        public ActionResult Index()
        {
            if (Session["Admin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }

            var model = new DashboardViewModel
            {
                TotalProducts = data.tblSanPham.Count(),
                TotalOrders = data.tblHoaDon.Count(),
                TotalCustomers = data.tblKhachHang.Count(),
                Revenue = data.tblHoaDon
                    .Where(x => x.TinhTrang == 5)
                    .Where(x => x.DaThanhToan == true || (x.DaThanhToan == false && x.MaPTTT != 1))
                    .Sum(x => x.TongTien) ?? 0,
                DonHangTheoTrangThai = data.tblHoaDon
                    .GroupBy(x => x.tblTinhTrang.TinhTrangHoaDon)
                    .Select(g => new TrangThaiDonHangVM { TrangThai = g.Key, SoLuong = g.Count() })
                    .ToList(),
                TonKhoThap = data.tblSanPham
                    .Where(x => x.SoLuongTon <= 10 && x.TrangThai == true)
                    .OrderBy(x => x.SoLuongTon)
                    .Take(5)
                    .ToList()
            };

            return View(model);
        }
        public ActionResult SanPham(string searchString = "", int? categoryId = null, string status = "", int page = 1, int pageSize = 10)
        {
            if (Session["Admin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }

            var query = data.tblSanPham.Include(x => x.tblLoaiSP).AsQueryable();

            // Tìm kiếm theo tên
            if (!string.IsNullOrEmpty(searchString))
            {
                query = query.Where(x => x.TenSP.Contains(searchString));
            }

            // Lọc theo danh mục
            if (categoryId.HasValue)
            {
                query = query.Where(x => x.MaLoai == categoryId.Value);
            }

            // Lọc theo trạng thái
            if (!string.IsNullOrEmpty(status))
            {
                bool statusBool = bool.Parse(status);
                query = query.Where(x => x.TrangThai == statusBool);
            }

            // Phân trang
            int totalItems = query.Count();
            int totalPages = (int)Math.Ceiling((double)totalItems / pageSize);

            var sanPhamList = query
                .OrderBy(x => x.MaSP)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(x => new AdminSanPhamViewModel
                {
                    MaSP = x.MaSP,
                    TenSP = x.TenSP,
                    AnhDaiDien = x.AnhDaiDien,
                    TenLoai = x.tblLoaiSP.TenLoai,
                    GiaBan = x.GiaBan,
                    SoLuongTon = x.SoLuongTon,
                    TrangThai = x.TrangThai
                })
                .ToList();

            ViewBag.SearchString = searchString;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.TotalItems = totalItems;
            ViewBag.StartItem = (page - 1) * pageSize + 1;
            ViewBag.EndItem = Math.Min(page * pageSize, totalItems);
            ViewBag.Status = status;

            return View(sanPhamList);
        }
        // GET: Thêm sản phẩm
        public ActionResult ThemSanPham()
        {
            if (Session["Admin"] == null)
            {
                return RedirectToAction("Login", "User");
            }

            // Load dropdown data
            ViewBag.DanhMuc = data.tblLoaiSP.Where(x => x.TrangThai == true).ToList();
            ViewBag.ThuongHieu = data.tblThuongHieu.Where(x => x.TrangThai == true).ToList();
            ViewBag.KhuyenMai = data.tblKhuyenMai.Where(x => x.TrangThai == true).ToList();

            return View();
        }

        // POST: Thêm sản phẩm
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ThemSanPham(tblSanPham model,
                                       HttpPostedFileBase AnhDaiDienFile,
                                       HttpPostedFileBase HinhAnhFile1,
                                       HttpPostedFileBase HinhAnhFile2)
        {
            if (Session["Admin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }

            try
            {
                // Xử lý ảnh đại diện (lưu vào sanpham)
                if (AnhDaiDienFile != null && AnhDaiDienFile.ContentLength > 0)
                {
                    string fileName = SaveImage(AnhDaiDienFile, "sanpham");
                    model.AnhDaiDien = fileName;
                }

                model.NgayTao = DateTime.Now;
                model.TrangThai = model.TrangThai ?? true;

                // Lưu sản phẩm để lấy MaSP
                data.tblSanPham.Add(model);
                data.SaveChanges();

                // Lấy MaSP vừa tạo
                int maSP = model.MaSP;

                // Xử lý hình ảnh chi tiết 1 (lưu vào chitiet)
                if (HinhAnhFile1 != null && HinhAnhFile1.ContentLength > 0)
                {
                    string fileName = SaveImage(HinhAnhFile1, "chitiet");

                    var hinhAnh1 = new tblHinhAnh
                    {
                        MaSP = maSP,
                        TenHinh = fileName,
                        LaAnhChinh = true // Ảnh chính trong bảng chi tiết
                    };
                    data.tblHinhAnh.Add(hinhAnh1);
                }

                // Xử lý hình ảnh chi tiết 2 (lưu vào chitiet)
                if (HinhAnhFile2 != null && HinhAnhFile2.ContentLength > 0)
                {
                    string fileName = SaveImage(HinhAnhFile2, "chitiet");

                    var hinhAnh2 = new tblHinhAnh
                    {
                        MaSP = maSP,
                        TenHinh = fileName,
                        LaAnhChinh = false // Ảnh phụ trong bảng chi tiết
                    };
                    data.tblHinhAnh.Add(hinhAnh2);
                }

                data.SaveChanges();

                TempData["Success"] = "Thêm sản phẩm thành công!";
                return RedirectToAction("SanPham");
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi: " + ex.Message;

                // Reload dropdown data
                ViewBag.DanhMuc = data.tblLoaiSP.Where(x => x.TrangThai == true).ToList();
                ViewBag.ThuongHieu = data.tblThuongHieu.Where(x => x.TrangThai == true).ToList();
                ViewBag.KhuyenMai = data.tblKhuyenMai.Where(x => x.TrangThai == true).ToList();

                return View(model);
            }
        }

        // Hàm lưu hình ảnh với thư mục tùy chỉnh
        private string SaveImage(HttpPostedFileBase file, string folderName)
        {
            try
            {
                // Tạo tên file độc đáo
                string fileName = Path.GetFileNameWithoutExtension(file.FileName);
                string extension = Path.GetExtension(file.FileName);
                string newFileName = fileName + "_" + DateTime.Now.ToString("yyyyMMddHHmmssfff") + extension;

                // Xác định đường dẫn theo thư mục
                string basePath = "~/Content/Images/";
                string folderPath;

                if (folderName == "sanpham")
                {
                    folderPath = basePath + "SanPham/";
                }
                else // chitiet
                {
                    folderPath = basePath + "ChiTiet/";
                }

                // Đường dẫn lưu file
                string path = Path.Combine(Server.MapPath(folderPath), newFileName);

                // Tạo thư mục nếu chưa tồn tại
                string directory = Path.GetDirectoryName(path);
                if (!Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                // Lưu file
                file.SaveAs(path);

                return newFileName;
            }
            catch (Exception ex)
            {
                // Ghi log lỗi nếu cần
                System.Diagnostics.Debug.WriteLine("Lỗi lưu ảnh: " + ex.Message);
                throw;
            }
        }
        // GET: Sửa sản phẩm
        public ActionResult SuaSanPham(int id)
        {
            if (Session["Admin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }

            var sanPham = data.tblSanPham
                .Include(x => x.tblLoaiSP)
                .Include(x => x.tblThuongHieu)
                .Include(x => x.tblKhuyenMai)
                .FirstOrDefault(x => x.MaSP == id);

            if (sanPham == null)
            {
                return HttpNotFound();
            }

            // Load dropdown data
            ViewBag.DanhMuc = data.tblLoaiSP.Where(x => x.TrangThai == true).ToList();
            ViewBag.ThuongHieu = data.tblThuongHieu.Where(x => x.TrangThai == true).ToList();
            ViewBag.KhuyenMai = data.tblKhuyenMai.Where(x => x.TrangThai == true).ToList();

            return View(sanPham);
        }

        // POST: Cập nhật sản phẩm
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SuaSanPham(tblSanPham model)
        {
            if (Session["Admin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }

            try
            {
                var sanPham = data.tblSanPham.Find(model.MaSP);
                if (sanPham != null)
                {
                    sanPham.TenSP = model.TenSP;
                    sanPham.MaLoai = model.MaLoai;
                    sanPham.MaThuongHieu = model.MaThuongHieu;
                    sanPham.MaKM = model.MaKM;
                    sanPham.GiaBan = model.GiaBan;
                    sanPham.GiaGoc = model.GiaGoc;
                    sanPham.SoLuongTon = model.SoLuongTon;
                    sanPham.MoTaNgan = model.MoTaNgan;
                    sanPham.MoTaChiTiet = model.MoTaChiTiet;
                    sanPham.NamSX = model.NamSX;
                    sanPham.TrangThai = model.TrangThai;
                    sanPham.AnhDaiDien = model.AnhDaiDien;

                    data.SaveChanges();
                    TempData["Success"] = "Cập nhật sản phẩm thành công!";
                }
                return RedirectToAction("SanPham");
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi: " + ex.Message;
                return View(model);
            }
        }
        // GET: Hiển thị trang xác nhận xóa sản phẩm
        public ActionResult XoaSanPham(int id)
        {
            if (Session["Admin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }

            var sanPham = data.tblSanPham
                .Include(x => x.tblLoaiSP)
                .FirstOrDefault(x => x.MaSP == id);

            if (sanPham == null)
            {
                return HttpNotFound();
            }

            return View(sanPham);
        }

        // POST: Thực hiện xóa sản phẩm 
        [HttpPost]
        [ValidateAntiForgeryToken]
        [ActionName("XoaSanPham")] 
        public ActionResult XoaSanPhamConfirmed(int id)
        {
            if (Session["Admin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }

            try
            {
                var sanPham = data.tblSanPham.Find(id);
                if (sanPham != null)
                {
                    // Kiểm tra xem sản phẩm có trong đơn hàng nào không
                    var coTrongDonHang = data.tblChiTietHoaDon.Any(x => x.MaSP == id);
                    if (coTrongDonHang)
                    {
                        TempData["Error"] = "Không thể xóa vĩnh viễn sản phẩm này vì đã có trong đơn hàng! Vui lòng ẩn sản phẩm thay vì xóa.";
                        return RedirectToAction("SanPham");
                    }

                    // Kiểm tra xem sản phẩm có trong giỏ hàng của ai không
                    var coTrongGioHang = data.tblGioHang.Any(x => x.MaSP == id);
                    if (coTrongGioHang)
                    {
                        // Xóa tất cả các bản ghi trong giỏ hàng chứa sản phẩm này
                        var gioHangItems = data.tblGioHang.Where(x => x.MaSP == id).ToList();
                        foreach (var item in gioHangItems)
                        {
                            data.tblGioHang.Remove(item);
                        }
                    }

                    data.tblSanPham.Remove(sanPham);
                    data.SaveChanges();
                    TempData["Success"] = "Đã xóa sản phẩm vĩnh viễn thành công!";
                }
                return RedirectToAction("SanPham");
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi khi xóa sản phẩm: " + ex.Message;
                return RedirectToAction("SanPham");
            }
        }
        public ActionResult ThuongHieu()
        {
            if (Session["Admin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }

            var thuongHieuList = data.tblThuongHieu
                .OrderByDescending(x => x.NgayTao)
                .ToList();

            return View(thuongHieuList);
        }

        [HttpGet]
        public ActionResult ThemThuongHieu()
        {
            if (Session["Admin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ThemThuongHieu(tblThuongHieu thuongHieu)
        {
            if (Session["Admin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }

            try
            {
                if (ModelState.IsValid)
                {
                    thuongHieu.TrangThai = thuongHieu.TrangThai ?? true;
                    thuongHieu.NgayTao = DateTime.Now;
                    data.tblThuongHieu.Add(thuongHieu);
                    data.SaveChanges();

                    TempData["Success"] = "Thêm thương hiệu thành công!";
                    return RedirectToAction("ThuongHieu");
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi: " + ex.Message;
            }

            return View(thuongHieu);
        }

        [HttpGet]
        public ActionResult SuaThuongHieu(int id)
        {
            if (Session["Admin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }

            var thuongHieu = data.tblThuongHieu.Find(id);
            if (thuongHieu == null)
            {
                return HttpNotFound();
            }

            return View(thuongHieu);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SuaThuongHieu(tblThuongHieu thuongHieu)
        {
            if (Session["Admin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }

            try
            {
                var existing = data.tblThuongHieu.Find(thuongHieu.MaThuongHieu);
                if (existing != null)
                {
                    existing.TenThuongHieu = thuongHieu.TenThuongHieu;

                    existing.TrangThai = thuongHieu.TrangThai ?? true;

                    data.SaveChanges();
                    TempData["Success"] = "Cập nhật thương hiệu thành công!";
                    return RedirectToAction("ThuongHieu");
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi: " + ex.Message;
            }

            return View(thuongHieu);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult XoaThuongHieu(int id)
        {
            if (Session["Admin"] == null)
            {
                TempData["Error"] = "Vui lòng đăng nhập!";
                return RedirectToAction("ThuongHieu");
            }

            try
            {
                // Kiểm tra xem có sản phẩm nào đang sử dụng thương hiệu này không
                var sanPhamCount = data.tblSanPham.Count(x => x.MaThuongHieu == id);
                if (sanPhamCount > 0)
                {
                    TempData["Error"] = $"Không thể xóa thương hiệu vì có {sanPhamCount} sản phẩm đang sử dụng!";
                    return RedirectToAction("ThuongHieu");
                }

                var thuongHieu = data.tblThuongHieu.Find(id);
                if (thuongHieu != null)
                {
                    data.tblThuongHieu.Remove(thuongHieu);
                    data.SaveChanges();
                    TempData["Success"] = "Xóa thương hiệu thành công!";
                }
                else
                {
                    TempData["Error"] = "Không tìm thấy thương hiệu!";
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi: " + ex.Message;
            }

            return RedirectToAction("ThuongHieu");
        }


        public ActionResult DanhMuc()
        {
            if (Session["Admin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }

            var danhMucList = data.tblLoaiSP
                .OrderByDescending(x => x.NgayTao)
                .ToList();

            return View(danhMucList);
        }

        [HttpGet]
        public ActionResult ThemDanhMuc()
        {
            if (Session["Admin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ThemDanhMuc(tblLoaiSP danhMuc)
        {
            if (Session["Admin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }

            try
            {
                if (ModelState.IsValid)
                {
                    danhMuc.TrangThai = danhMuc.TrangThai ?? true;
                    danhMuc.NgayTao = DateTime.Now;
                    data.tblLoaiSP.Add(danhMuc);
                    data.SaveChanges();

                    TempData["Success"] = "Thêm danh mục thành công!";
                    return RedirectToAction("DanhMuc");
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi: " + ex.Message;
            }

            return View(danhMuc);
        }

        [HttpGet]
        public ActionResult SuaDanhMuc(int id)
        {
            if (Session["Admin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }

            var danhMuc = data.tblLoaiSP.Find(id);
            if (danhMuc == null)
            {
                return HttpNotFound();
            }

            return View(danhMuc);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SuaDanhMuc(tblLoaiSP danhMuc)
        {
            if (Session["Admin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }

            try
            {
                var existing = data.tblLoaiSP.Find(danhMuc.MaLoai);
                if (existing != null)
                {
                    existing.TenLoai = danhMuc.TenLoai;
                    existing.MoTa = danhMuc.MoTa;
                    existing.TrangThai = danhMuc.TrangThai ?? true;

                    data.SaveChanges();
                    TempData["Success"] = "Cập nhật danh mục thành công!";
                    return RedirectToAction("DanhMuc");
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi: " + ex.Message;
            }

            return View(danhMuc);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult XoaDanhMuc(int id)
        {
            if (Session["Admin"] == null)
            {
                TempData["Error"] = "Vui lòng đăng nhập!";
                return RedirectToAction("DanhMuc");
            }

            try
            {
                // Kiểm tra xem có sản phẩm nào đang sử dụng danh mục này không
                var sanPhamCount = data.tblSanPham.Count(x => x.MaLoai == id);
                if (sanPhamCount > 0)
                {
                    TempData["Error"] = $"Không thể xóa danh mục vì có {sanPhamCount} sản phẩm đang sử dụng!";
                    return RedirectToAction("DanhMuc");
                }

                var danhMuc = data.tblLoaiSP.Find(id);
                if (danhMuc != null)
                {
                    data.tblLoaiSP.Remove(danhMuc);
                    data.SaveChanges();
                    TempData["Success"] = "Xóa danh mục thành công!";
                }
                else
                {
                    TempData["Error"] = "Không tìm thấy danh mục!";
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi: " + ex.Message;
            }

            return RedirectToAction("DanhMuc");
        }
        // GET: Quản lý đơn hàng
        public ActionResult DonHang(string searchString = "", string status = "", int page = 1, int pageSize = 10)
        {
            if (Session["Admin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }

            var query = data.tblHoaDon
                .Include(x => x.tblKhachHang)
                .Include(x => x.tblTinhTrang)
                .Include(x => x.tblPhuongThucThanhToan)
                .AsQueryable();

            // Tìm kiếm theo mã đơn hoặc tên KH
            if (!string.IsNullOrEmpty(searchString))
            {
                if (int.TryParse(searchString, out int maHD))
                {
                    // Tìm theo mã đơn hàng
                    query = query.Where(x => x.MaHD == maHD);
                }
                else
                {
                    // Tìm theo tên khách hàng
                    query = query.Where(x => x.tblKhachHang.TenKH.Contains(searchString));
                }
            }

            // Lọc theo trạng thái
            if (!string.IsNullOrEmpty(status))
            {
                int statusId = int.Parse(status);
                query = query.Where(x => x.TinhTrang == statusId);
            }

            // Phân trang
            int totalItems = query.Count();
            int totalPages = (int)Math.Ceiling((double)totalItems / pageSize);

            var donHangList = query
                .OrderByDescending(x => x.NgayLap)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(x => new AdminDonHangViewModel
                {
                    MaHD = x.MaHD,
                    TenKH = x.tblKhachHang.TenKH,
                    NgayLap = x.NgayLap ?? DateTime.Now,
                    TongTien = x.TongTien ?? 0,
                    TinhTrang = x.tblTinhTrang.TinhTrangHoaDon,
                    TinhTrangId = x.TinhTrang ?? 0,
                    DaThanhToan = x.DaThanhToan ?? false,
                    MaPTTT = x.MaPTTT ?? 0,
                    TenPhuongThuc = x.tblPhuongThucThanhToan.TenPhuongThuc
                })
                .ToList();

            ViewBag.SearchString = searchString;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.TotalItems = totalItems;
            ViewBag.TinhTrangList = data.tblTinhTrang.ToList();
            ViewBag.Status = status;
            ViewBag.LyDoHuyList = data.tblLyDoHuy.Where(x => x.TrangThai == true).ToList();

            return View(donHangList);
        }

        // POST: Cập nhật trạng thái đơn hàng
        [HttpPost]
        public ActionResult CapNhatTrangThai(int maHD, int tinhTrangId)
        {
            if (Session["Admin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }

            try
            {
                var donHang = data.tblHoaDon.Find(maHD);
                if (donHang != null)
                {
                    donHang.TinhTrang = tinhTrangId;

                    // Tự động cập nhật thanh toán khi đơn hàng tiền mặt được giao thành công
                    if (donHang.MaPTTT == 1 && tinhTrangId == 5) // 5 = Đã giao hàng
                    {
                        donHang.DaThanhToan = true;
                    }

                    data.SaveChanges();
                    TempData["Success"] = "Cập nhật trạng thái thành công!";
                }
                return RedirectToAction("DonHang");
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi: " + ex.Message;
                return RedirectToAction("DonHang");
            }
        }

        // GET: Chi tiết đơn hàng
        public ActionResult ChiTietDonHang(int id)
        {
            if (Session["Admin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }

            var donHang = data.tblHoaDon
                .Include(x => x.tblKhachHang)
                .Include(x => x.tblTinhTrang)
                .Include(x => x.tblPhuongThucThanhToan)
                .Include(x => x.tblChiTietHoaDons.Select(ct => ct.tblSanPham))
                .Include(x => x.tblChiTietHoaDons.Select(ct => ct.tblSize))
                .Include(x => x.tblChiTietHoaDons.Select(ct => ct.tblMauSac))
                .FirstOrDefault(x => x.MaHD == id);

            if (donHang == null)
            {
                return HttpNotFound();
            }

            ViewBag.TinhTrangList = data.tblTinhTrang.ToList();
            return View(donHang);
        }
        [HttpPost]
        public ActionResult CapNhatThanhToan(int maHD, bool daThanhToan)
        {
            if (Session["Admin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }

            try
            {
                var donHang = data.tblHoaDon
                    .Include(x => x.tblPhuongThucThanhToan)
                    .FirstOrDefault(x => x.MaHD == maHD);

                if (donHang != null)
                {
                    string phuongThucTT = donHang.tblPhuongThucThanhToan?.TenPhuongThuc ?? "Tiền mặt";

                    // Kiểm tra điều kiện: Nếu là tiền mặt và muốn đánh dấu đã thanh toán
                    if (donHang.MaPTTT == 1 && daThanhToan == true)
                    {
                        // Kiểm tra nếu chưa giao hàng thì không cho phép đánh dấu đã thanh toán
                        // Giả sử TinhTrang = 5 là "Đã giao hàng"
                        if (donHang.TinhTrang != 5)
                        {
                            TempData["Error"] = $"Không thể xác nhận đã thanh toán! " +
                                               $"Đơn hàng {phuongThucTT} phải ở trạng thái 'Đã giao hàng' mới được xác nhận thanh toán.";
                            return RedirectToAction("DonHang");
                        }
                    }

                    donHang.DaThanhToan = daThanhToan;
                    data.SaveChanges();

                    string trangThaiText = daThanhToan ? "đã thanh toán" : "chưa thanh toán";
                    TempData["Success"] = $"Đã cập nhật đơn hàng #{maHD} thành {trangThaiText}!";
                }
                else
                {
                    TempData["Error"] = "Không tìm thấy đơn hàng!";
                }

                return RedirectToAction("DonHang");
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi khi cập nhật: " + ex.Message;
                return RedirectToAction("DonHang");
            }
        }

        [HttpPost]
        public ActionResult HuyDonHang(int maHD)
        {
            if (Session["Admin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }

            try
            {
                var donHang = data.tblHoaDon
                    .Include(x => x.tblTinhTrang)
                    .FirstOrDefault(x => x.MaHD == maHD);

                if (donHang == null)
                {
                    TempData["Error"] = "Không tìm thấy đơn hàng!";
                    return RedirectToAction("DonHang");
                }

                // Kiểm tra trạng thái có thể hủy không
                // Giả sử: 4=Hoàn thành, 5=Đã giao, 6=Đã hủy - không thể hủy
                var trangThaiKhongTheHuy = new List<int> { 4, 5, 6 };
                if (trangThaiKhongTheHuy.Contains(donHang.TinhTrang ?? 0))
                {
                    TempData["Error"] = $"Không thể hủy đơn hàng #{maHD} vì đang ở trạng thái: {donHang.tblTinhTrang?.TinhTrangHoaDon}";
                    return RedirectToAction("DonHang");
                }

                // Lấy thông tin admin từ session
                var adminSession = Session["Admin"] as tblNhanVien;

                // Cập nhật trạng thái hủy (mã 6 là "Đã hủy")
                donHang.TinhTrang = 6;
                donHang.NgayHuy = DateTime.Now;
                donHang.NguoiHuy = adminSession?.MaNV;

                // Thêm ghi chú hủy
                donHang.GhiChu += $" [Đã hủy bởi admin lúc {DateTime.Now:dd/MM/yyyy HH:mm}]";

                // Hoàn trả số lượng tồn kho
                var chiTietDonHang = data.tblChiTietHoaDon
                    .Where(x => x.MaHD == maHD)
                    .ToList();

                foreach (var item in chiTietDonHang)
                {
                    var tonKho = data.tblTonKho
                        .FirstOrDefault(x => x.MaSP == item.MaSP
                                          && x.MaSize == item.MaSize
                                          && x.MaMau == item.MaMau);

                    if (tonKho != null)
                    {
                        tonKho.SoLuongTon += item.SoLuong ?? 0;

                        // Cập nhật tổng tồn kho sản phẩm
                        var sanPham = data.tblSanPham.Find(item.MaSP);
                        if (sanPham != null)
                        {
                            sanPham.SoLuongTon += item.SoLuong ?? 0;
                        }
                    }
                }

                data.SaveChanges();

                TempData["Success"] = $"Đã hủy đơn hàng #{maHD} thành công!";
                return RedirectToAction("DonHang");
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi khi hủy đơn hàng: " + ex.Message;
                return RedirectToAction("DonHang");
            }
        }

        // Phương thức hoàn trả số lượng tồn kho
        private void HoanTraSoLuongTonKho(int maHD)
        {
            var chiTietDonHang = data.tblChiTietHoaDon
                .Where(x => x.MaHD == maHD)
                .ToList();

            foreach (var item in chiTietDonHang)
            {
                var tonKho = data.tblTonKho
                    .FirstOrDefault(x => x.MaSP == item.MaSP
                                      && x.MaSize == item.MaSize
                                      && x.MaMau == item.MaMau);

                if (tonKho != null)
                {
                    tonKho.SoLuongTon += item.SoLuong ?? 0;

                    // Cập nhật tổng tồn kho sản phẩm
                    var sanPham = data.tblSanPham.Find(item.MaSP);
                    if (sanPham != null)
                    {
                        sanPham.SoLuongTon += item.SoLuong ?? 0;
                    }
                }
            }
        }
        public ActionResult TaiKhoan(string searchString = "", string role = "", int page = 1, int pageSize = 10)
        {
            if (Session["Admin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }

            var query = data.tblKhachHang.AsQueryable();

            // Tìm kiếm theo tên hoặc email
            if (!string.IsNullOrEmpty(searchString))
            {
                query = query.Where(x => x.TenKH.Contains(searchString) || x.Email.Contains(searchString));
            }

            // Phân trang
            int totalItems = query.Count();
            int totalPages = (int)Math.Ceiling((double)totalItems / pageSize);

            var khachHangList = query
                .OrderBy(x => x.MaKH)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(x => new AdminTaiKhoanViewModel
                {
                    MaKH = x.MaKH,
                    TenKH = x.TenKH,
                    Email = x.Email,
                    DienThoai = x.DienThoai,
                    NgayTao = x.NgayTao ?? DateTime.Now,
                    TrangThai = x.TrangThai ?? true
                })
                .ToList();

            ViewBag.SearchString = searchString;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.TotalItems = totalItems;

            return View(khachHangList);
        }
        public ActionResult NhanVien(string searchString = "", int page = 1, int pageSize = 10)
        {
            if (Session["Admin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }

            var query = data.tblNhanVien
                .Include(x => x.tblVaiTro)
                .AsQueryable();

            if (!string.IsNullOrEmpty(searchString))
            {
                query = query.Where(x => x.TenNV.Contains(searchString) || x.Email.Contains(searchString));
            }

            int totalItems = query.Count();
            int totalPages = (int)Math.Ceiling((double)totalItems / pageSize);

            var nhanVienList = query
                .OrderBy(x => x.MaNV)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(x => new AdminNhanVienViewModel
                {
                    MaNV = x.MaNV,
                    TenNV = x.TenNV,
                    Email = x.Email,
                    DienThoai = x.DienThoai,
                    TenVaiTro = x.tblVaiTro.TenVaiTro,
                    NgayTao = x.NgayTao ?? DateTime.Now,
                    TrangThai = x.TrangThai ?? true
                })
                .ToList();

            ViewBag.SearchString = searchString;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.TotalItems = totalItems;

            return View(nhanVienList);
        }
        // GET: Thêm nhân viên
        [HttpGet]
        public ActionResult ThemNhanVien()
        {
            if (Session["Admin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }

            ViewBag.VaiTroList = data.tblVaiTro.ToList();
            return View();
        }

        // POST: Thêm nhân viên
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ThemNhanVien(NhanVienCRUDViewModel model)
        {
            if (Session["Admin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }

            try
            {
                // Kiểm tra email đã tồn tại chưa
                var emailExists = data.tblNhanVien.Any(x => x.Email == model.Email);
                if (emailExists)
                {
                    ModelState.AddModelError("Email", "Email đã được sử dụng");
                }

                if (ModelState.IsValid)
                {
                    var nhanVien = new tblNhanVien
                    {
                        TenNV = model.TenNV,
                        Email = model.Email,
                        DienThoai = model.DienThoai,
                        GioiTinh = model.GioiTinh,
                        NgaySinh = model.NgaySinh,
                        VaiTro = model.VaiTro,
                        MatKhau = HashPassword(model.MatKhau), // Hash mật khẩu
                        TrangThai = model.TrangThai,
                        NgayTao = DateTime.Now
                    };

                    data.tblNhanVien.Add(nhanVien);
                    data.SaveChanges();

                    TempData["Success"] = "Thêm nhân viên thành công!";
                    return RedirectToAction("NhanVien");
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi: " + ex.Message;
            }

            ViewBag.VaiTroList = data.tblVaiTro.ToList();
            return View(model);
        }

        // GET: Sửa nhân viên
        [HttpGet]
        public ActionResult SuaNhanVien(int id)
        {
            if (Session["Admin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }

            var nhanVien = data.tblNhanVien.Find(id);
            if (nhanVien == null)
            {
                return HttpNotFound();
            }

            var model = new NhanVienCRUDViewModel
            {
                MaNV = nhanVien.MaNV,
                TenNV = nhanVien.TenNV,
                Email = nhanVien.Email,
                DienThoai = nhanVien.DienThoai,
                GioiTinh = nhanVien.GioiTinh,
                NgaySinh = nhanVien.NgaySinh,
                VaiTro = nhanVien.VaiTro ?? 0,
                TrangThai = nhanVien.TrangThai ?? true
            };

            ViewBag.VaiTroList = data.tblVaiTro.ToList();
            return View(model);
        }

        // POST: Sửa nhân viên
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SuaNhanVien(NhanVienCRUDViewModel model)
        {
            if (Session["Admin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }

            try
            {
                // Kiểm tra email đã tồn tại cho người khác
                var emailExists = data.tblNhanVien.Any(x => x.Email == model.Email && x.MaNV != model.MaNV);
                if (emailExists)
                {
                    ModelState.AddModelError("Email", "Email đã được sử dụng bởi nhân viên khác");
                }

                if (ModelState.IsValid)
                {
                    var nhanVien = data.tblNhanVien.Find(model.MaNV);
                    if (nhanVien != null)
                    {
                        nhanVien.TenNV = model.TenNV;
                        nhanVien.Email = model.Email;
                        nhanVien.DienThoai = model.DienThoai;
                        nhanVien.GioiTinh = model.GioiTinh;
                        nhanVien.NgaySinh = model.NgaySinh;
                        nhanVien.VaiTro = model.VaiTro;
                        nhanVien.TrangThai = model.TrangThai;

                        // Chỉ cập nhật mật khẩu nếu có thay đổi
                        if (!string.IsNullOrEmpty(model.MatKhau) && model.MatKhau != "********")
                        {
                            nhanVien.MatKhau = HashPassword(model.MatKhau);
                        }

                        data.SaveChanges();
                        TempData["Success"] = "Cập nhật nhân viên thành công!";
                        return RedirectToAction("NhanVien");
                    }
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi: " + ex.Message;
            }

            ViewBag.VaiTroList = data.tblVaiTro.ToList();
            return View(model);
        }

        // Hàm hash mật khẩu 
        private string HashPassword(string password)
        {
            //  BCrypt
            

            
            using (var sha256 = System.Security.Cryptography.SHA256.Create())
            {
                var bytes = System.Text.Encoding.UTF8.GetBytes(password);
                var hash = sha256.ComputeHash(bytes);
                return Convert.ToBase64String(hash);
            }
        }
        public ActionResult XoaNhanVien(int id)
        {
            if (Session["Admin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }

            try
            {
                var nhanVien = data.tblNhanVien.Find(id);
                if (nhanVien != null)
                {
                    data.tblNhanVien.Remove(nhanVien);
                    data.SaveChanges();
                    TempData["Success"] = "Xóa nhân viên thành công!";
                }
                return RedirectToAction("NhanVien");
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi: " + ex.Message;
                return RedirectToAction("NhanVien");
            }
        }

        public ActionResult TonKho(string searchString = "", string stockStatus = "", int page = 1, int pageSize = 10)
        {
            if (Session["Admin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }

            var query = data.tblTonKho
                .Include(x => x.tblSanPham)
                .Include(x => x.tblSanPham.tblLoaiSP)  // Include thêm tblLoaiSP
                .Include(x => x.tblSize)
                .Include(x => x.tblMauSac)
                .AsQueryable();

            // Tìm kiếm theo tên sản phẩm
            if (!string.IsNullOrEmpty(searchString))
            {
                query = query.Where(x => x.tblSanPham.TenSP.Contains(searchString));
            }

            // Lọc theo trạng thái tồn kho
            if (!string.IsNullOrEmpty(stockStatus))
            {
                switch (stockStatus)
                {
                    case "instock":
                        query = query.Where(x => x.SoLuongTon > 10);
                        break;
                    case "lowstock":
                        query = query.Where(x => x.SoLuongTon > 0 && x.SoLuongTon <= 10);
                        break;
                    case "outofstock":
                        query = query.Where(x => x.SoLuongTon <= 0);
                        break;
                }
            }

            // Thống kê nhanh
            ViewBag.TotalItems = data.tblTonKho.Sum(x => x.SoLuongTon) ?? 0;
            ViewBag.InStock = data.tblTonKho.Count(x => x.SoLuongTon > 10);
            ViewBag.LowStock = data.tblTonKho.Count(x => x.SoLuongTon > 0 && x.SoLuongTon <= 10);
            ViewBag.OutOfStock = data.tblTonKho.Count(x => x.SoLuongTon <= 0);

            // Phân trang
            int totalItems = query.Count();
            int totalPages = (int)Math.Ceiling((double)totalItems / pageSize);

            var tonKhoList = query
                .OrderBy(x => x.tblSanPham.TenSP)
                .ThenBy(x => x.tblSize.TenSize)
                .ThenBy(x => x.tblMauSac.TenMau)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(x => new AdminTonKhoViewModel
                {
                    MaSP = x.MaSP,
                    TenSP = x.tblSanPham.TenSP,
                    AnhDaiDien = x.tblSanPham.AnhDaiDien,
                    TenLoai = x.tblSanPham.tblLoaiSP.TenLoai,
                    TenSize = x.tblSize.TenSize,
                    TenMau = x.tblMauSac.TenMau,
                    MaMauHex = x.tblMauSac.MaMauHex,
                    SoLuongTon = x.SoLuongTon ?? 0,
                    GiaBan = x.tblSanPham.GiaBan,
                    TrangThai = x.tblSanPham.TrangThai ?? true
                })
                .ToList();

            ViewBag.SearchString = searchString;
            ViewBag.StockStatus = stockStatus;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.TotalItemsCount = totalItems;
            ViewBag.StartItem = (page - 1) * pageSize + 1;
            ViewBag.EndItem = Math.Min(page * pageSize, totalItems);

            return View(tonKhoList);
        }


        public ActionResult Size()
        {
            if (Session["Admin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }

            var sizeList = data.tblSize
                .OrderBy(x => x.MaSize)
                .ToList();

            return View(sizeList);
        }

        [HttpGet]
        public ActionResult ThemSize()
        {
            if (Session["Admin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ThemSize(tblSize size)
        {
            if (Session["Admin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }

            try
            {
                if (ModelState.IsValid)
                {
                    // Kiểm tra size đã tồn tại
                    var existingSize = data.tblSize.FirstOrDefault(x => x.TenSize == size.TenSize);
                    if (existingSize != null)
                    {
                        ModelState.AddModelError("TenSize", "Size đã tồn tại");
                        return View(size);
                    }

                    data.tblSize.Add(size);
                    data.SaveChanges();

                    TempData["Success"] = "Thêm size thành công!";
                    return RedirectToAction("Size");
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi: " + ex.Message;
            }

            return View(size);
        }

        [HttpGet]
        public ActionResult SuaSize(int id)
        {
            if (Session["Admin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }

            var size = data.tblSize.Find(id);
            if (size == null)
            {
                return HttpNotFound();
            }

            return View(size);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SuaSize(tblSize size)
        {
            if (Session["Admin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }

            try
            {
                var existing = data.tblSize.Find(size.MaSize);
                if (existing != null)
                {
                    // Kiểm tra size trùng với size khác
                    var duplicate = data.tblSize.FirstOrDefault(x => x.TenSize == size.TenSize && x.MaSize != size.MaSize);
                    if (duplicate != null)
                    {
                        ModelState.AddModelError("TenSize", "Size đã tồn tại");
                        return View(size);
                    }

                    existing.TenSize = size.TenSize;
                    existing.MoTa = size.MoTa;

                    data.SaveChanges();
                    TempData["Success"] = "Cập nhật size thành công!";
                    return RedirectToAction("Size");
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi: " + ex.Message;
            }

            return View(size);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult XoaSize(int id)
        {
            if (Session["Admin"] == null)
            {
                TempData["Error"] = "Vui lòng đăng nhập!";
                return RedirectToAction("Size");
            }

            try
            {
                // Kiểm tra xem có sản phẩm nào đang sử dụng size này không
                var tonKhoCount = data.tblTonKho.Count(x => x.MaSize == id);
                if (tonKhoCount > 0)
                {
                    TempData["Error"] = $"Không thể xóa size vì có {tonKhoCount} sản phẩm đang sử dụng!";
                    return RedirectToAction("Size");
                }

                var size = data.tblSize.Find(id);
                if (size != null)
                {
                    data.tblSize.Remove(size);
                    data.SaveChanges();
                    TempData["Success"] = "Xóa size thành công!";
                }
                else
                {
                    TempData["Error"] = "Không tìm thấy size!";
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi: " + ex.Message;
            }

            return RedirectToAction("Size");
        }


        public ActionResult MauSac()
        {
            if (Session["Admin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }

            var mauSacList = data.tblMauSac
                .OrderBy(x => x.MaMau)
                .ToList();

            return View(mauSacList);
        }

        [HttpGet]
        public ActionResult ThemMauSac()
        {
            if (Session["Admin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ThemMauSac(tblMauSac mauSac)
        {
            if (Session["Admin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }

            try
            {
                if (ModelState.IsValid)
                {
                    // Kiểm tra màu đã tồn tại
                    var existingMau = data.tblMauSac.FirstOrDefault(x => x.TenMau == mauSac.TenMau);
                    if (existingMau != null)
                    {
                        ModelState.AddModelError("TenMau", "Màu đã tồn tại");
                        return View(mauSac);
                    }

                    data.tblMauSac.Add(mauSac);
                    data.SaveChanges();

                    TempData["Success"] = "Thêm màu thành công!";
                    return RedirectToAction("MauSac");
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi: " + ex.Message;
            }

            return View(mauSac);
        }

        [HttpGet]
        public ActionResult SuaMauSac(int id)
        {
            if (Session["Admin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }

            var mauSac = data.tblMauSac.Find(id);
            if (mauSac == null)
            {
                return HttpNotFound();
            }

            return View(mauSac);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SuaMauSac(tblMauSac mauSac)
        {
            if (Session["Admin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }

            try
            {
                var existing = data.tblMauSac.Find(mauSac.MaMau);
                if (existing != null)
                {
                    // Kiểm tra màu trùng với màu khác
                    var duplicate = data.tblMauSac.FirstOrDefault(x => x.TenMau == mauSac.TenMau && x.MaMau != mauSac.MaMau);
                    if (duplicate != null)
                    {
                        ModelState.AddModelError("TenMau", "Màu đã tồn tại");
                        return View(mauSac);
                    }

                    existing.TenMau = mauSac.TenMau;
                    existing.MaMauHex = mauSac.MaMauHex;

                    data.SaveChanges();
                    TempData["Success"] = "Cập nhật màu thành công!";
                    return RedirectToAction("MauSac");
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi: " + ex.Message;
            }

            return View(mauSac);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult XoaMauSac(int id)
        {
            if (Session["Admin"] == null)
            {
                TempData["Error"] = "Vui lòng đăng nhập!";
                return RedirectToAction("MauSac");
            }

            try
            {
                // Kiểm tra xem có sản phẩm nào đang sử dụng màu này không
                var tonKhoCount = data.tblTonKho.Count(x => x.MaMau == id);
                if (tonKhoCount > 0)
                {
                    TempData["Error"] = $"Không thể xóa màu vì có {tonKhoCount} sản phẩm đang sử dụng!";
                    return RedirectToAction("MauSac");
                }

                var mauSac = data.tblMauSac.Find(id);
                if (mauSac != null)
                {
                    data.tblMauSac.Remove(mauSac);
                    data.SaveChanges();
                    TempData["Success"] = "Xóa màu thành công!";
                }
                else
                {
                    TempData["Error"] = "Không tìm thấy màu!";
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi: " + ex.Message;
            }

            return RedirectToAction("MauSac");
        }
        // GET: Form cập nhật tồn kho
        [HttpGet]
        public ActionResult GetUpdateStockForm(int maSP, string tenSize, string tenMau, int soLuongHienTai)
        {
            if (Session["Admin"] == null)
            {
                return Content("<div class='p-4 text-center text-red-600'>Bạn cần đăng nhập!</div>");
            }

            ViewBag.MaSP = maSP;
            ViewBag.TenSize = tenSize;
            ViewBag.TenMau = tenMau;
            ViewBag.SoLuongHienTai = soLuongHienTai;

            return PartialView("_UpdateStockForm");
        }

        // POST: Cập nhật tồn kho
        [HttpPost]
        public ActionResult CapNhatTonKho(int maSP, string tenSize, string tenMau, int soLuongMoi)
        {
            if (Session["Admin"] == null)
            {
                return Json(new { success = false, message = "Bạn cần đăng nhập!" });
            }

            try
            {
                // Tìm tồn kho theo sản phẩm, size, màu
                var tonKho = data.tblTonKho
                    .Include(x => x.tblSize)
                    .Include(x => x.tblMauSac)
                    .FirstOrDefault(x => x.MaSP == maSP
                                      && x.tblSize.TenSize == tenSize
                                      && x.tblMauSac.TenMau == tenMau);

                if (tonKho != null)
                {
                    tonKho.SoLuongTon = soLuongMoi;

                    // Cập nhật tổng tồn kho sản phẩm
                    var sanPham = data.tblSanPham.Find(maSP);
                    if (sanPham != null)
                    {
                        var tongTonKho = data.tblTonKho
                            .Where(x => x.MaSP == maSP)
                            .Sum(x => x.SoLuongTon) ?? 0;
                        sanPham.SoLuongTon = tongTonKho;
                    }

                    data.SaveChanges();

                    return Json(new
                    {
                        success = true,
                        message = "Cập nhật tồn kho thành công!"
                    });
                }

                return Json(new { success = false, message = "Không tìm thấy tồn kho!" });
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = "Lỗi: " + ex.Message
                });
            }
        }
        
        public ActionResult QuanLyBaoCao()
        {
            if (Session["Admin"] == null) return RedirectToAction("Login", "Admin");

            var folderPath = Server.MapPath("~/Uploads/BaoCaoStaff/");
            List<FileInfo> files = new List<FileInfo>();

            if (Directory.Exists(folderPath))
            {
                files = Directory.GetFiles(folderPath, "*.txt")
                    .Select(f => new FileInfo(f))
                    .OrderByDescending(f => f.CreationTime)
                    .Take(50)
                    .ToList();
            }

            ViewBag.BaoCaoFiles = files;
            return View();
        }

        // Action Download
        public ActionResult DownloadBaoCao(string fileName)
        {
            if (Session["Admin"] == null) return RedirectToAction("Login", "Admin");

            var filePath = Server.MapPath($"~/Uploads/BaoCaoStaff/{fileName}");
            if (System.IO.File.Exists(filePath))
            {
                return File(filePath, "text/plain", fileName);
            }

            TempData["Error"] = "File không tồn tại!";
            return RedirectToAction("QuanLyBaoCao");
        }

        // Action Xem nội dung
        public ActionResult XemBaoCao(string fileName)
        {
            if (Session["Admin"] == null) return RedirectToAction("Login", "Admin");

            var filePath = Server.MapPath($"~/Uploads/BaoCaoStaff/{fileName}");
            if (System.IO.File.Exists(filePath))
            {
                ViewBag.FileName = fileName;
                ViewBag.Content = System.IO.File.ReadAllText(filePath);
                return View();
            }

            return HttpNotFound();
        }

        // Action Xóa
        public ActionResult XoaBaoCao(string fileName)
        {
            if (Session["Admin"] == null) return RedirectToAction("Login", "Admin");

            var filePath = Server.MapPath($"~/Uploads/BaoCaoStaff/{fileName}");
            if (System.IO.File.Exists(filePath))
            {
                System.IO.File.Delete(filePath);
                TempData["Success"] = "Đã xóa file!";
            }

            return RedirectToAction("QuanLyBaoCao");
        }
       
        public ActionResult KhuyenMai(string searchString = "", int page = 1, int pageSize = 10)
        {
            if (Session["Admin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }

            var query = data.tblKhuyenMai
                .AsQueryable();

            // Tìm kiếm theo tên khuyến mãi
            if (!string.IsNullOrEmpty(searchString))
            {
                query = query.Where(x => x.TenKM.Contains(searchString) || x.MoTa.Contains(searchString));
            }

            // Phân trang
            int totalItems = query.Count();
            int totalPages = (int)Math.Ceiling((double)totalItems / pageSize);

            var khuyenMaiList = query
                .OrderByDescending(x => x.NgayTao)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            ViewBag.SearchString = searchString;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.TotalItems = totalItems;
            ViewBag.StartItem = (page - 1) * pageSize + 1;
            ViewBag.EndItem = Math.Min(page * pageSize, totalItems);

            return View(khuyenMaiList);
        }

        [HttpGet]
        public ActionResult ThemKhuyenMai()
        {
            if (Session["Admin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }

            // Tạo một instance mới của tblKhuyenMai và truyền vào view
            var khuyenMai = new tblKhuyenMai
            {
                TrangThai = true, // Mặc định là bật
                NgayBatDau = DateTime.Now,
                NgayKetThuc = DateTime.Now.AddDays(7) // Mặc định 7 ngày
            };

            return View(khuyenMai);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ThemKhuyenMai(tblKhuyenMai khuyenMai)
        {
            if (Session["Admin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }

            try
            {
                if (ModelState.IsValid)
                {
                    // Kiểm tra ngày bắt đầu và kết thúc
                    if (khuyenMai.NgayBatDau >= khuyenMai.NgayKetThuc)
                    {
                        ModelState.AddModelError("", "Ngày kết thúc phải sau ngày bắt đầu");
                        return View(khuyenMai);
                    }

                    khuyenMai.NgayTao = DateTime.Now;
                    data.tblKhuyenMai.Add(khuyenMai);
                    data.SaveChanges();

                    TempData["Success"] = "Thêm khuyến mãi thành công!";
                    return RedirectToAction("KhuyenMai");
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi: " + ex.Message;
            }

            return View(khuyenMai);
        }

        [HttpGet]
        public ActionResult SuaKhuyenMai(int id)
        {
            if (Session["Admin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }

            var khuyenMai = data.tblKhuyenMai.Find(id);
            if (khuyenMai == null)
            {
                return HttpNotFound();
            }

            return View(khuyenMai);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SuaKhuyenMai(tblKhuyenMai khuyenMai)
        {
            if (Session["Admin"] == null)
            {
                return RedirectToAction("Login", "Admin");
            }

            try
            {
                var existing = data.tblKhuyenMai.Find(khuyenMai.MaKM);
                if (existing != null)
                {
                    // Kiểm tra ngày bắt đầu và kết thúc
                    if (khuyenMai.NgayBatDau >= khuyenMai.NgayKetThuc)
                    {
                        ModelState.AddModelError("", "Ngày kết thúc phải sau ngày bắt đầu");
                        return View(khuyenMai);
                    }

                    existing.TenKM = khuyenMai.TenKM;
                    existing.MoTa = khuyenMai.MoTa;
                    existing.PhanTramGiam = khuyenMai.PhanTramGiam;
                    existing.NgayBatDau = khuyenMai.NgayBatDau;
                    existing.NgayKetThuc = khuyenMai.NgayKetThuc;
                    existing.TrangThai = khuyenMai.TrangThai;

                    data.SaveChanges();
                    TempData["Success"] = "Cập nhật khuyến mãi thành công!";
                    return RedirectToAction("KhuyenMai");
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi: " + ex.Message;
            }

            return View(khuyenMai);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult XoaKhuyenMai(int id)
        {
            if (Session["Admin"] == null)
            {
                TempData["Error"] = "Vui lòng đăng nhập!";
                return RedirectToAction("KhuyenMai");
            }

            try
            {
                // Kiểm tra xem có sản phẩm nào đang sử dụng khuyến mãi này không
                var sanPhamCount = data.tblSanPham.Count(x => x.MaKM == id);
                if (sanPhamCount > 0)
                {
                    TempData["Error"] = $"Không thể xóa khuyến mãi vì có {sanPhamCount} sản phẩm đang sử dụng!";
                    return RedirectToAction("KhuyenMai");
                }

                var khuyenMai = data.tblKhuyenMai.Find(id);
                if (khuyenMai != null)
                {
                    data.tblKhuyenMai.Remove(khuyenMai);
                    data.SaveChanges();
                    TempData["Success"] = "Xóa khuyến mãi thành công!";
                }
                else
                {
                    TempData["Error"] = "Không tìm thấy khuyến mãi!";
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi: " + ex.Message;
            }

            return RedirectToAction("KhuyenMai");
        }



        [HttpPost]
        public ActionResult KiemTraTrangThaiKhuyenMai()
        {
            if (Session["Admin"] == null)
            {
                return Json(new { success = false, message = "Bạn cần đăng nhập!" });
            }

            try
            {
                var now = DateTime.Now;
                var khuyenMaiList = data.tblKhuyenMai
                    .Where(x => x.TrangThai == true)
                    .ToList();

                int updatedCount = 0;

                foreach (var km in khuyenMaiList)
                {
                    // Nếu khuyến mãi đã hết hạn, tự động tắt
                    if (km.NgayKetThuc < now)
                    {
                        km.TrangThai = false;
                        updatedCount++;
                    }
                    // Nếu khuyến mãi chưa đến ngày bắt đầu, tự động bật
                    else if (km.NgayBatDau > now && km.TrangThai == false)
                    {
                        km.TrangThai = true;
                        updatedCount++;
                    }
                }

                if (updatedCount > 0)
                {
                    data.SaveChanges();
                    return Json(new
                    {
                        success = true,
                        message = $"Đã cập nhật tự động {updatedCount} khuyến mãi!"
                    });
                }

                return Json(new { success = true, message = "Không có khuyến mãi nào cần cập nhật!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi: " + ex.Message });
            }
        }

        public ActionResult Logout()
        {
            Session.Clear();
            return RedirectToAction("Login", "User");
        }
    }
}