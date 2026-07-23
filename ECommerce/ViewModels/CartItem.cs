namespace ECommerce.ViewModels
{
    public class CartItem
    {
        public int MaHh { get; set; }
        public string hinh { get; set; }
        public string TenHh { get; set; }
        public double DonGia { get; set; }
        public int SoLuong { get; set; }
        public double ThanhTien => DonGia * SoLuong;
    }
}
