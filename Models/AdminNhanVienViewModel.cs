using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace Web_Shop.Models
{
    public class AdminNhanVienViewModel
    {
        public int MaNV { get; set; }
        public string TenNV { get; set; }
        public string Email { get; set; }
        public string DienThoai { get; set; }
        public string TenVaiTro { get; set; }
        public DateTime NgayTao { get; set; }
        public bool TrangThai { get; set; }
    }

    public class NhanVienCRUDViewModel
    {
        public int? MaNV { get; set; }

        public string TenNV { get; set; }
        public string Email { get; set; }
        public string DienThoai { get; set; }
        public string GioiTinh { get; set; }
        public DateTime? NgaySinh { get; set; }
        public int VaiTro { get; set; }
        public string MatKhau { get; set; }
        public string XacNhanMatKhau { get; set; }
        public bool TrangThai { get; set; } = true;
    }

}