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
    public class StaffController : Controller
    {
        QL_ThoiTrangEntities data = new QL_ThoiTrangEntities();
        // GET: Staff
        public ActionResult Index()
        {
            if (Session["Staff"] == null) return RedirectToAction("Login", "User");

            var today = DateTime.Today;

            // Thống kê đơn giản
            ViewBag.DonCanXuLy = data.tblHoaDon.Count(x => x.TinhTrang == 3 || x.TinhTrang == 4);
            ViewBag.DonDaGiaoHomNay = data.tblHoaDon.Count(x => x.TinhTrang == 5 && x.NgayLap >= today);
            ViewBag.HoTroChuaTraLoi = data.tblTinNhanHoTro
                .Where(x => x.NguoiGui == "KH")
                .GroupBy(x => x.tblKhachHang)
                .Count(g => g.All(x => x.NguoiGui == "KH"));
            ViewBag.SanPhamSapHet = data.tblSanPham.Count(x => x.SoLuongTon > 0 && x.SoLuongTon <= 10 && x.TrangThai == true);

            return View();
        }
        // Chỉ cho phép cập nhật trạng thái, không được hủy
        [HttpPost]
        public ActionResult CapNhatTrangThaiDonHang(int maHD, int tinhTrangId)
        {
            if (Session["Staff"] == null) return RedirectToAction("Login", "User");

            // Staff chỉ được cập nhật từ 3→4→5, không được hủy (6)
            if (tinhTrangId == 6)
            {
                TempData["Error"] = "Staff không được phép hủy đơn hàng!";
                return RedirectToAction("DonHang");
            }

            var donHang = data.tblHoaDon.Find(maHD);
            if (donHang != null)
            {
                donHang.TinhTrang = tinhTrangId;
                data.SaveChanges();
                TempData["Success"] = "Cập nhật trạng thái thành công!";
            }
            return RedirectToAction("DonHang");
        }
        // Đơn hàng (chỉ trạng thái 3,4,5)
        public ActionResult DonHang(string searchString = "", string status = "", int page = 1, int pageSize = 10)
        {
            if (Session["Staff"] == null) return RedirectToAction("Login", "User");

            var query = data.tblHoaDon
                .Include(x => x.tblKhachHang)
                .Include(x => x.tblTinhTrang)
                .Include(x => x.tblPhuongThucThanhToan)
                .Where(x => x.TinhTrang >= 3 && x.TinhTrang <= 5); // Chỉ trạng thái 3,4,5

            // Tìm kiếm
            if (!string.IsNullOrEmpty(searchString))
            {
                if (int.TryParse(searchString, out int maHD))
                {
                    query = query.Where(x => x.MaHD == maHD);
                }
                else
                {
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
            ViewBag.TinhTrangList = data.tblTinhTrang.Where(x => x.ID >= 3 && x.ID <= 5).ToList(); // Chỉ 3,4,5
            ViewBag.Status = status;

            return View(donHangList);
        }
        // Chỉ xem tồn kho tổng, không xem chi tiết size/màu
        public ActionResult TonKho(string searchString = "", string stockStatus = "", int page = 1, int pageSize = 10)
        {
            if (Session["Staff"] == null)
            {
                return RedirectToAction("Login", "User");
            }

            var query = data.tblTonKho
                .Include(x => x.tblSanPham)
                .Include(x => x.tblSanPham.tblLoaiSP)  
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
        // Xem chi tiết đơn hàng (nhưng không thể chỉnh sửa thông tin)
        public ActionResult ChiTietDonHang(int id)
        {
            if (Session["Staff"] == null) return RedirectToAction("Login", "User");

            var donHang = data.tblHoaDon
                .Include(x => x.tblKhachHang)
                .Include(x => x.tblTinhTrang)
                .Include(x => x.tblChiTietHoaDons)
                .Include(x => x.tblChiTietHoaDons.Select(ct => ct.tblSanPham))
                .Include(x => x.tblChiTietHoaDons.Select(ct => ct.tblSize))
                .Include(x => x.tblChiTietHoaDons.Select(ct => ct.tblMauSac))
                .Include(x => x.tblPhuongThucThanhToan)
                .FirstOrDefault(x => x.MaHD == id && x.TinhTrang >= 3 && x.TinhTrang <= 5); // Chỉ xem đơn đang xử lý

            if (donHang == null) return HttpNotFound();

            // Thêm dòng này để gán TinhTrangList
            ViewBag.TinhTrangList = data.tblTinhTrang
                .Where(x => x.ID >= 3 && x.ID <= 5) // Chỉ lấy trạng thái từ 3 đến 5
                .OrderBy(x => x.ID)
                .ToList();

            return View(donHang);
        }

        // Hỗ trợ

        public ActionResult HoTro(string searchString = "", string filterType = "", int page = 1, int pageSize = 20)
        {
            if (Session["Staff"] == null) return RedirectToAction("Login", "User");

            var query = data.tblTinNhanHoTro
                .Include(x => x.tblKhachHang)
                .Include(x => x.tblNhanVien)
                .AsQueryable();

            // Tìm kiếm
            if (!string.IsNullOrEmpty(searchString))
            {
                query = query.Where(x => x.tblKhachHang.TenKH.Contains(searchString));
            }

            // Lọc theo trạng thái phản hồi
            if (!string.IsNullOrEmpty(filterType))
            {
                if (filterType == "chuaPhanHoi")
                {
                    // Lấy các KH chỉ có tin nhắn từ KH (chưa có phản hồi từ NV)
                    var khachHangChuaPhanHoi = query
                        .GroupBy(x => x.MaKH)
                        .Where(g => g.All(x => x.NguoiGui == "KH"))
                        .Select(g => g.Key)
                        .ToList();

                    query = query.Where(x => khachHangChuaPhanHoi.Contains(x.MaKH));
                }
                else if (filterType == "daPhanHoi")
                {
                    // Lấy các KH có ít nhất 1 tin nhắn từ NV
                    var khachHangDaPhanHoi = query
                        .Where(x => x.NguoiGui == "NV")
                        .Select(x => x.MaKH)
                        .Distinct()
                        .ToList();

                    query = query.Where(x => khachHangDaPhanHoi.Contains(x.MaKH));
                }
            }

            var tinNhanList = query
                .OrderByDescending(x => x.NgayGui)
                .ToList();

            ViewBag.SearchString = searchString;
            ViewBag.FilterType = filterType;

            return View(tinNhanList);
        }

        // POST: Phản hồi tin nhắn
        [HttpPost]
        public ActionResult PhanHoi(int maKH, string noiDungPhanHoi)
        {
            if (Session["Staff"] == null) return RedirectToAction("Login", "User");

            try
            {
                var staff = Session["Staff"] as tblNhanVien;
                var tinNhan = new tblTinNhanHoTro
                {
                    MaKH = maKH,
                    MaNV = staff.MaNV,
                    NoiDung = noiDungPhanHoi,
                    NgayGui = DateTime.Now,
                    NguoiGui = "NV"
                };

                data.tblTinNhanHoTro.Add(tinNhan);
                data.SaveChanges();

                TempData["Success"] = "Phản hồi đã được gửi!";
                return RedirectToAction("HoTro", new { searchString = data.tblKhachHang.Find(maKH)?.TenKH });
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi: " + ex.Message;
                return RedirectToAction("HoTro");
            }
        }
        
        public ActionResult BaoCao()
        {
            if (Session["Staff"] == null) return RedirectToAction("Login", "User");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult TaoBaoCaoFile(FormCollection form)
        {
            if (Session["Staff"] == null) return RedirectToAction("Login", "User");

            try
            {
                var staff = Session["Staff"] as tblNhanVien;
                string tieuDe = form["TieuDe"];
                string loai = form["LoaiBaoCao"];
                string noiDung = form["NoiDung"];

                // 1. Tạo thư mục lưu báo cáo
                string folderPath = Server.MapPath("~/Uploads/BaoCaoStaff/");
                if (!Directory.Exists(folderPath))
                    Directory.CreateDirectory(folderPath);

                // 2. Tạo tên file
                string fileName = $"BC_{staff.MaNV}_{DateTime.Now:yyyyMMdd_HHmmss}.txt";
                string filePath = Path.Combine(folderPath, fileName);

                // 3. Nội dung file
                string content = $@"BÁO CÁO STAFF
=========================
THÔNG TIN NHÂN VIÊN:
- Mã NV: {staff.MaNV}
- Tên NV: {staff.TenNV}
- Ngày báo cáo: {DateTime.Now:dd/MM/yyyy HH:mm}

THÔNG TIN BÁO CÁO:
- Tiêu đề: {tieuDe}
- Loại báo cáo: {loai}

NỘI DUNG CHI TIẾT:
{noiDung}
=========================
";

                // 4. Lưu file
                System.IO.File.WriteAllText(filePath, content, System.Text.Encoding.UTF8);

                TempData["Success"] = $"Đã tạo báo cáo thành công! File: {fileName} và đã được gửi";
                return RedirectToAction("Index", "Staff");
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi: " + ex.Message;
                return View("BaoCao");
            }
        }

        // Tạo báo cáo TỒN KHO tự động
        public ActionResult TaoBaoCaoTonKho()
        {
            if (Session["Staff"] == null) return RedirectToAction("Login", "User");

            try
            {
                var staff = Session["Staff"] as tblNhanVien;

                // Lấy danh sách sản phẩm sắp hết
                var spSapHet = data.tblSanPham
                    .Where(x => x.SoLuongTon > 0 && x.SoLuongTon <= 10 && x.TrangThai == true)
                    .OrderBy(x => x.SoLuongTon)
                    .Take(20)
                    .ToList();

                // Tạo file
                string folderPath = Server.MapPath("~/Uploads/BaoCaoStaff/");
                if (!Directory.Exists(folderPath))
                    Directory.CreateDirectory(folderPath);

                string fileName = $"BC_TONKHO_{staff.MaNV}_{DateTime.Now:yyyyMMdd_HHmmss}.txt";
                string filePath = Path.Combine(folderPath, fileName);

                // Nội dung
                string content = $"BÁO CÁO TỒN KHO - {DateTime.Now:dd/MM/yyyy}\n";
                content += "=".PadRight(50, '=') + "\n\n";
                content += $"Nhân viên: {staff.TenNV} (Mã: {staff.MaNV})\n\n";

                content += "DANH SÁCH SẢN PHẨM SẮP HẾT HÀNG:\n";
                content += "-".PadRight(50, '-') + "\n";

                int stt = 1;
                foreach (var sp in spSapHet)
                {
                    content += $"{stt}. {sp.TenSP}\n";
                    content += $"   Số lượng tồn: {sp.SoLuongTon}\n";
                    content += $"   Giá bán: {string.Format("{0:N0}", sp.GiaBan)}₫\n";
                    content += $"   Mã SP: SP{sp.MaSP.ToString("D4")}\n\n";
                    stt++;
                }

                content += "ĐỀ XUẤT:\n";
                content += "- Kiểm tra và nhập thêm hàng cho các sản phẩm trên\n";
                content += "- Ưu tiên sản phẩm có số lượng tồn dưới 5\n\n";
                content += $"Người báo cáo: {staff.TenNV}\n";
                content += $"Thời gian: {DateTime.Now:dd/MM/yyyy HH:mm}";

                System.IO.File.WriteAllText(filePath, content, System.Text.Encoding.UTF8);

                TempData["Success"] = $"Đã tạo báo cáo tồn kho! File: {fileName} và đã được gửi ";
                return RedirectToAction("BaoCao");
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi: " + ex.Message;
                return RedirectToAction("BaoCao");
            }
        }

        // Tạo báo cáo ĐƠN HÀNG tự động
        public ActionResult TaoBaoCaoDonHang()
        {
            if (Session["Staff"] == null) return RedirectToAction("Login", "User");

            try
            {
                var staff = Session["Staff"] as tblNhanVien;
                var today = DateTime.Today;

                // Lấy đơn hàng hôm nay
                var donHangHomNay = data.tblHoaDon
                    .Include(x => x.tblKhachHang)
                    .Where(x => x.NgayLap >= today && x.NgayLap < today.AddDays(1))
                    .OrderByDescending(x => x.NgayLap)
                    .ToList();

                // Tạo file
                string folderPath = Server.MapPath("~/Uploads/BaoCaoStaff/");
                if (!Directory.Exists(folderPath))
                    Directory.CreateDirectory(folderPath);

                string fileName = $"BC_DONHANG_{staff.MaNV}_{DateTime.Now:yyyyMMdd_HHmmss}.txt";
                string filePath = Path.Combine(folderPath, fileName);

                // Nội dung
                string content = $"BÁO CÁO ĐƠN HÀNG - {DateTime.Now:dd/MM/yyyy}\n";
                content += "=".PadRight(50, '=') + "\n\n";
                content += $"Tổng số đơn hôm nay: {donHangHomNay.Count}\n\n";

                content += "CHI TIẾT ĐƠN HÀNG:\n";
                content += "-".PadRight(50, '-') + "\n";

                foreach (var dh in donHangHomNay.Take(20))
                {
                    content += $"Đơn #{dh.MaHD}: {dh.tblKhachHang?.TenKH}\n";
                    content += $"   Số tiền: {string.Format("{0:N0}", dh.TongTien)}₫\n";
                    content += $"   Trạng thái: {dh.tblTinhTrang?.TinhTrangHoaDon}\n";
                    content += $"   Thời gian: {dh.NgayLap?.ToString("HH:mm")}\n\n";
                }

                // Thống kê
                var daThanhToan = donHangHomNay.Count(x => x.DaThanhToan == true);
                var chuaThanhToan = donHangHomNay.Count(x => x.DaThanhToan != true);

                content += "THỐNG KÊ:\n";
                content += $"- Đã thanh toán: {daThanhToan} đơn\n";
                content += $"- Chưa thanh toán: {chuaThanhToan} đơn\n";
                content += $"- Tổng doanh thu: {string.Format("{0:N0}", donHangHomNay.Sum(x => x.TongTien))}₫\n\n";

                content += $"Người báo cáo: {staff.TenNV}\n";
                content += $"Thời gian: {DateTime.Now:dd/MM/yyyy HH:mm}";

                System.IO.File.WriteAllText(filePath, content, System.Text.Encoding.UTF8);

                TempData["Success"] = $"Đã tạo báo cáo đơn hàng! File: {fileName} và đã được gửi";
                return RedirectToAction("BaoCao");
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi: " + ex.Message;
                return RedirectToAction("BaoCao");
            }
        }
        public ActionResult Logout()
        {
            Session.Remove("Staff");
            return RedirectToAction("Login", "User");
        }
    }
}