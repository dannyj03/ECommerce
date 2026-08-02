namespace ECommerce.ViewModels
{
    public class ThongKeVM
    {
        public List<DoanhThuThang> DoanhThuTheoThang { get; set; }
        public List<TopSanPham> TopSanPham { get; set; }
        public List<DonTheoTrangThai> DonHangTheoTrangThai { get; set; }
    }
    public class DoanhThuThang { public int Nam { get; set; } public int Thang { get; set; } public double DoanhThu { get; set; } }
    public class TopSanPham { public string TenHH { get; set; } public int SoLuongBan { get; set; } }
    public class DonTheoTrangThai { public int TrangThai { get; set; } public int SoLuong { get; set; } }
}
