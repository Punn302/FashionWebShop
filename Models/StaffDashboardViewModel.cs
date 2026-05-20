using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace Web_Shop.Models
{
    public class StaffDashboardViewModel
    {
        public int DonCanXuLy { get; set; }
        public int DonDaGiaoHomNay { get; set; }
        public int HoTroChuaTraLoi { get; set; }
        public int SanPhamSapHet { get; set; }
        public List<DonHangGanDayVM> DonHangGanDay { get; set; }
        public List<HoTroMoiNhatVM> HoTroMoiNhat { get; set; }
    }

    public class DonHangGanDayVM
    {
        public int MaHD { get; set; }
        public string TenKH { get; set; }
        public string TinhTrang { get; set; }
        public int TinhTrangId { get; set; }
        public DateTime NgayLap { get; set; }
    }

    public class HoTroMoiNhatVM
    {
        public string TenKH { get; set; }
        public string NoiDung { get; set; }
        public string ThoiGian { get; set; }
        public bool ChuaPhanHoi { get; set; }
    }
}