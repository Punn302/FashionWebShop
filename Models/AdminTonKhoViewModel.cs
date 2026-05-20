using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace Web_Shop.Models
{
    public class AdminTonKhoViewModel
    {
        // Thông tin sản phẩm
        public int MaSP { get; set; }
        public string TenSP { get; set; }
        public string AnhDaiDien { get; set; }

        // Thông tin tồn kho chi tiết (Size & Màu)
        public string TenSize { get; set; }
        public string TenMau { get; set; }
        public string MaMauHex { get; set; }
        public int SoLuongTon { get; set; }
        public decimal GiaBan { get; set; }

        // Thông tin sản phẩm tổng (nếu cần)
        public string TenLoai { get; set; }
        public bool TrangThai { get; set; }
    }
}