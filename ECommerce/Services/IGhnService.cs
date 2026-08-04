namespace ECommerce.Services
{
    public class GhnOptions
    {
        public string BaseUrl { get; set; } = string.Empty;
        public string Token { get; set; } = string.Empty;

        public int ShopId { get; set; }

        public int FromDistrictId { get; set; }

        public string FromWardCode { get; set; } = string.Empty;
    }

    public class GhnProvince
    {
        public int ProvinceID { get; set; }
        public string ProvinceName { get; set; } = string.Empty;
    }

    public class GhnDistrict
    {
        public int DistrictID { get; set; }
        public int ProvinceID { get; set; }
        public string DistrictName { get; set; } = string.Empty;
    }

    public class GhnWard
    {
        public string WardCode { get; set; } = string.Empty;
        public int DistrictID { get; set; }
        public string WardName { get; set; } = string.Empty;
    }

    public interface IGhnService
    {
        Task<List<GhnProvince>> GetProvincesAsync();

        Task<List<GhnDistrict>> GetDistrictsAsync(int provinceId);

        Task<List<GhnWard>> GetWardsAsync(int districtId);

        Task<int> CalculateFeeAsync(
            int toDistrictId,
            string toWardCode,
            int weightGram);
    }
}