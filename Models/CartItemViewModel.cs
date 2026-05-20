using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace Web_Shop.Models
{
    public class CartItemViewModel
    {
        public int MaGioHang { get; set; }
        public int? MaSP { get; set; } // Sửa thành nullable
        public string TenSP { get; set; }
        public string AnhDaiDien { get; set; }
        public decimal? GiaBan { get; set; } // Sửa thành nullable
        public int? SoLuong { get; set; } // Sửa thành nullable
        public string TenSize { get; set; }
        public string TenMau { get; set; }
        public int? SoLuongTon { get; set; } // Sửa thành nullable
        public int? MaSize { get; set; }
        public int? MaMau { get; set; }

        public decimal ThanhTien => (GiaBan ?? 0) * (SoLuong ?? 0);
    }
}