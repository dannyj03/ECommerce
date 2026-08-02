namespace ECommerce.Services
{
    public class GhnOptions
    {
        public string BaseUrl { get; set; } = null!;
        public string Token { get; set; } = null!;
        public string ShopId { get; set; } = null!;
        public int FromDistrictId { get; set; }
        public string FromWardCode { get; set; } = null!;
    }

    public class GhnProvince { public int ProvinceID { get; set; } public string ProvinceName { get; set; } = null!; }
    public class GhnDistrict { public int DistrictID { get; set; } public int ProvinceID { get; set; } public string DistrictName { get; set; } = null!; }
    public class GhnWard { public string WardCode { get; set; } = null!; public int DistrictID { get; set; } public string WardName { get; set; } = null!; }

    public interface IGhnService
    {
        Task<List<GhnProvince>> GetProvincesAsync();
        Task<List<GhnDistrict>> GetDistrictsAsync(int provinceId);
        Task<List<GhnWard>> GetWardsAsync(int districtId);
        Task<int> CalculateFeeAsync(int toDistrictId, string toWardCode, int weightGram);
    }
}