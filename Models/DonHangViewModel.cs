using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace Web_Shop.Models
{
    public class DonHangViewModel
    {
        public int MaHD { get; set; }
        public DateTime NgayLap { get; set; }
        public decimal TongTien { get; set; }
        public string TinhTrang { get; set; }
        public bool DaThanhToan { get; set; }
        public int SoLuongSanPham { get; set; }
    }

    public class ChiTietDonHangViewModel
    {
        public int MaHD { get; set; }
        public DateTime NgayLap { get; set; }
        public decimal TongTien { get; set; }
        public string TinhTrang { get; set; }
        public bool DaThanhToan { get; set; }
        public string DiaChiGiaoHang { get; set; }
        public decimal PhiVanChuyen { get; set; }
        public string GhiChu { get; set; }
        public string TenPhuongThucTT { get; set; }
        public List<ChiTietDonHangItemViewModel> ChiTiet { get; set; }
    }

    public class ChiTietDonHangItemViewModel
    {
        public string TenSP { get; set; }
        public string AnhDaiDien { get; set; }
        public decimal GiaBan { get; set; }
        public int SoLuong { get; set; }
        public string TenSize { get; set; }
        public string TenMau { get; set; }
        public decimal ThanhTien { get; set; }
    }
}