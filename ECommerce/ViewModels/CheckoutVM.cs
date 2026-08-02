namespace ECommerce.ViewModels
{
    public class CheckoutVM
    {
        public bool GiongKhachHang { get; set; }
        public string? HoTen { get; set; }
        public string? DiaChi { get; set; }
        public string? DienThoai { get; set; }
        public string? GhiChu { get; set; }

        // Dữ liệu địa chỉ theo chuẩn GHN, dùng để tính phí ship
        public int ProvinceId { get; set; }
        public int DistrictId { get; set; }
        public string? WardCode { get; set; }
        public int PhiVanChuyen { get; set; }
    }
}
