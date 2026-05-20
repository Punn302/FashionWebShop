using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace Web_Shop.Models
{
    
    public class DashboardViewModel
    {
        public int TotalProducts { get; set; }
        public int TotalOrders { get; set; }
        public int TotalCustomers { get; set; }
        public decimal Revenue { get; set; }
        public List<TrangThaiDonHangVM> DonHangTheoTrangThai { get; set; }
        public List<tblSanPham> TonKhoThap { get; set; }
    }

    public class TrangThaiDonHangVM
    {
        public string TrangThai { get; set; }
        public int SoLuong { get; set; }
    }
}