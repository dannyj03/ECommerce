using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace ECommerce.Services
{
    public class GhnService : IGhnService
    {
        private readonly HttpClient _http;
        private readonly GhnOptions _options;

        public GhnService(HttpClient http, IOptions<GhnOptions> options)
        {
            _http = http;
            _options = options.Value;
        }

        private void SetHeaders(HttpRequestMessage req, bool needShopId = false)
        {
            req.Headers.Add("Token", _options.Token);
            if (needShopId) req.Headers.Add("ShopId", _options.ShopId);
        }

        public async Task<List<GhnProvince>> GetProvincesAsync()
        {
            var req = new HttpRequestMessage(HttpMethod.Get, $"{_options.BaseUrl}/master-data/province");
            SetHeaders(req);
            var res = await _http.SendAsync(req);
            var json = await res.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            var data = doc.RootElement.GetProperty("data").GetRawText();
            return JsonSerializer.Deserialize<List<GhnProvince>>(data, JsonOpts()) ?? new();
        }

        public async Task<List<GhnDistrict>> GetDistrictsAsync(int provinceId)
        {
            var req = new HttpRequestMessage(HttpMethod.Post, $"{_options.BaseUrl}/master-data/district");
            SetHeaders(req);
            req.Content = new StringContent(JsonSerializer.Serialize(new { province_id = provinceId }), Encoding.UTF8, "application/json");
            var res = await _http.SendAsync(req);
            var json = await res.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            var data = doc.RootElement.GetProperty("data").GetRawText();
            return JsonSerializer.Deserialize<List<GhnDistrict>>(data, JsonOpts()) ?? new();
        }

        public async Task<List<GhnWard>> GetWardsAsync(int districtId)
        {
            var req = new HttpRequestMessage(HttpMethod.Post, $"{_options.BaseUrl}/master-data/ward?district_id={districtId}");
            SetHeaders(req);
            req.Content = new StringContent(JsonSerializer.Serialize(new { district_id = districtId }), Encoding.UTF8, "application/json");
            var res = await _http.SendAsync(req);
            var json = await res.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            var data = doc.RootElement.GetProperty("data").GetRawText();
            return JsonSerializer.Deserialize<List<GhnWard>>(data, JsonOpts()) ?? new();
        }

        public async Task<int> CalculateFeeAsync(int toDistrictId, string toWardCode, int weightGram)
        {
            var body = new
            {
                from_district_id = _options.FromDistrictId,
                from_ward_code = _options.FromWardCode,
                to_district_id = toDistrictId,
                to_ward_code = toWardCode,
                height = 15,
                length = 20,
                width = 20,
                weight = weightGram,
                service_type_id = 2, // 2 = hàng nhẹ (chuẩn), phù hợp với shop bán lẻ thông thường
                insurance_value = 0,
                coupon = (string?)null
            };

            var req = new HttpRequestMessage(HttpMethod.Post, $"{_options.BaseUrl}/v2/shipping-order/fee");
            SetHeaders(req, needShopId: true);
            req.Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");

            var res = await _http.SendAsync(req);
            var json = await res.Content.ReadAsStringAsync();

            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.GetProperty("code").GetInt32() != 200)
                throw new Exception($"GHN lỗi: {doc.RootElement.GetProperty("message").GetString()}");

            return doc.RootElement.GetProperty("data").GetProperty("total").GetInt32();
        }

        private static JsonSerializerOptions JsonOpts() =>
            new() { PropertyNameCaseInsensitive = true };
    }
}