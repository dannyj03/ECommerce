using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace ECommerce.Services
{
    public class GhnService : IGhnService
    {
        private readonly HttpClient _http;
        private readonly GhnOptions _options;

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public GhnService(
            HttpClient http,
            IOptions<GhnOptions> options)
        {
            _http = http;
            _options = options.Value;
        }

        private void SetHeaders(
            HttpRequestMessage request,
            bool needShopId = false)
        {
            request.Headers.TryAddWithoutValidation(
                "Token",
                _options.Token.Trim());

            if (needShopId)
            {
                request.Headers.TryAddWithoutValidation(
                    "ShopId",
                    _options.ShopId.ToString());
            }
        }

        private async Task<JsonElement> SendAsync(
            HttpMethod method,
            string endpoint,
            object? body = null,
            bool needShopId = false)
        {
            using var request = new HttpRequestMessage(method, endpoint);

            SetHeaders(request, needShopId);

            if (body != null)
            {
                var jsonBody = JsonSerializer.Serialize(body);

                request.Content = new StringContent(
                    jsonBody,
                    Encoding.UTF8,
                    "application/json");
            }

            using var response = await _http.SendAsync(request);

            var responseJson =
                await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                throw new Exception(
                    $"Không gọi được GHN. HTTP {(int)response.StatusCode}: " +
                    responseJson);
            }

            using var document =
                JsonDocument.Parse(responseJson);

            var root = document.RootElement;

            var code = root.TryGetProperty("code", out var codeElement)
                ? codeElement.GetInt32()
                : 0;

            var message =
                root.TryGetProperty("message", out var messageElement)
                    ? messageElement.GetString()
                    : "Không xác định";

            if (code != 200)
            {
                throw new Exception(
                    $"GHN trả về lỗi {code}: {message}");
            }

            if (!root.TryGetProperty("data", out var dataElement) ||
                dataElement.ValueKind == JsonValueKind.Null)
            {
                throw new Exception(
                    "GHN không trả về dữ liệu.");
            }

            return dataElement.Clone();
        }

        public async Task<List<GhnProvince>> GetProvincesAsync()
        {
            var data = await SendAsync(
                HttpMethod.Get,
                "master-data/province");

            return JsonSerializer.Deserialize<List<GhnProvince>>(
                       data.GetRawText(),
                       JsonOptions)
                   ?? new List<GhnProvince>();
        }

        public async Task<List<GhnDistrict>> GetDistrictsAsync(
            int provinceId)
        {
            if (provinceId <= 0)
            {
                throw new ArgumentException(
                    "ProvinceId không hợp lệ.");
            }

            var body = new
            {
                province_id = provinceId
            };

            var data = await SendAsync(
                HttpMethod.Post,
                "master-data/district",
                body);

            return JsonSerializer.Deserialize<List<GhnDistrict>>(
                       data.GetRawText(),
                       JsonOptions)
                   ?? new List<GhnDistrict>();
        }

        public async Task<List<GhnWard>> GetWardsAsync(
            int districtId)
        {
            if (districtId <= 0)
            {
                throw new ArgumentException(
                    "DistrictId không hợp lệ.");
            }

            var body = new
            {
                district_id = districtId
            };

            var data = await SendAsync(
                HttpMethod.Post,
                "master-data/ward",
                body);

            return JsonSerializer.Deserialize<List<GhnWard>>(
                       data.GetRawText(),
                       JsonOptions)
                   ?? new List<GhnWard>();
        }

        public async Task<int> CalculateFeeAsync(
            int toDistrictId,
            string toWardCode,
            int weightGram)
        {
            if (toDistrictId <= 0)
            {
                throw new ArgumentException(
                    "Quận/huyện nhận hàng không hợp lệ.");
            }

            if (string.IsNullOrWhiteSpace(toWardCode))
            {
                throw new ArgumentException(
                    "Phường/xã nhận hàng không hợp lệ.");
            }

            if (weightGram <= 0)
            {
                throw new ArgumentException(
                    "Khối lượng đơn hàng không hợp lệ.");
            }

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

                service_type_id = 2,
                insurance_value = 0,

                coupon = (string?)null
            };

            var data = await SendAsync(
                HttpMethod.Post,
                "v2/shipping-order/fee",
                body,
                needShopId: true);

            if (!data.TryGetProperty(
                    "total",
                    out var totalElement))
            {
                throw new Exception(
                    "GHN không trả về tổng phí vận chuyển.");
            }

            return totalElement.GetInt32();
        }
    }
}