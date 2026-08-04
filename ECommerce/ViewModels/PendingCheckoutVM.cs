namespace ECommerce.ViewModels
{
    public class PendingCheckoutVM
    {
        public string HoTen { get; set; }
            = string.Empty;

        public string DiaChi { get; set; }
            = string.Empty;

        public string DienThoai { get; set; }
            = string.Empty;

        public string? GhiChu { get; set; }

        public int ProvinceId { get; set; }

        public string ProvinceName { get; set; }
            = string.Empty;

        public int DistrictId { get; set; }

        public string DistrictName { get; set; }
            = string.Empty;

        public string WardCode { get; set; }
            = string.Empty;

        public string WardName { get; set; }
            = string.Empty;

        public int PhiVanChuyen { get; set; }

        public decimal TongTienHang { get; set; }

        public decimal TongThanhToan { get; set; }
    }
}