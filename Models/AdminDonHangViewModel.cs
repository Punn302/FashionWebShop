using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace Web_Shop.Models
{
    public class AdminDonHangViewModel
    {
        public int MaHD { get; set; }
        public string TenKH { get; set; }
        public DateTime NgayLap { get; set; }
        public decimal TongTien { get; set; }
        public string TinhTrang { get; set; }
        public int TinhTrangId { get; set; }
        public bool DaThanhToan { get; set; }
        public int MaPTTT { get; set; }
        public string TenPhuongThuc { get; set; }
    }
}