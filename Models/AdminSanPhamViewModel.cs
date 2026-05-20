using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace Web_Shop.Models
{
    public class AdminSanPhamViewModel
    {
        public int MaSP { get; set; }
        public string TenSP { get; set; }
        public string AnhDaiDien { get; set; }
        public string TenLoai { get; set; }
        public decimal? GiaBan { get; set; }
        public int? SoLuongTon { get; set; }
        public bool? TrangThai { get; set; }
    }
}