using System.ComponentModel.DataAnnotations;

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

        [Range(1, int.MaxValue,
           ErrorMessage = "Vui lòng chọn tỉnh/thành.")]
        public int ProvinceId { get; set; }

        [Range(1, int.MaxValue,
            ErrorMessage = "Vui lòng chọn quận/huyện.")]
        public int DistrictId { get; set; }

        [Required(
            ErrorMessage = "Vui lòng chọn phường/xã.")]
        public string WardCode { get; set; } =
            string.Empty;
        public string? ProvinceName { get; set; }
        public string? DistrictName { get; set; }
        public string? WardName { get; set; }
        public int PhiVanChuyen { get; set; }
    }
}
