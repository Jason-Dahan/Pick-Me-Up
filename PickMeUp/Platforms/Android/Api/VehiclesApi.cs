using System.Net.Http.Headers;
using System.Text;
using Newtonsoft.Json;
using PickMeUp.Platforms.Android.Net;
using PickMeUp.Shared.DTO;

namespace PickMeUp.Platforms.Android.Api
{
    public sealed class VehiclesApi
    {
        private readonly HttpClient _http = UriClient.Client;
        private readonly Func<CancellationToken, Task<string?>> _getTokenAsync;

        // Require a token provider so every request carries the bearer
        public VehiclesApi(Func<CancellationToken, Task<string?>> getTokenAsync)
        {
            _getTokenAsync = getTokenAsync ?? throw new ArgumentNullException(nameof(getTokenAsync));
        }
        public async Task<List<VehicleDto>> GetMineAsync(CancellationToken ct = default)
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, "api/vehicles/mine");
            await AttachAuthAsync(req, ct);

            using var resp = await _http.SendAsync(req, ct);
            await EnsureSuccessAsync(resp, ct);

            var json = await resp.Content.ReadAsStringAsync(ct);
            return JsonConvert.DeserializeObject<List<VehicleDto>>(json) ?? new List<VehicleDto>();
        }

        // Add a vehicle for the logged-in user. Returns the new vehicle’s id.
        public async Task<int> AddAsync(VehicleDto dto, CancellationToken ct = default)
        {
            using var req = new HttpRequestMessage(HttpMethod.Post, "api/vehicles")
            {
                Content = new StringContent(JsonConvert.SerializeObject(dto), Encoding.UTF8, "application/json")
            };
            await AttachAuthAsync(req, ct);

            using var resp = await _http.SendAsync(req, ct);
            await EnsureSuccessAsync(resp, ct);

            var json = await resp.Content.ReadAsStringAsync(ct);
            return JsonConvert.DeserializeObject<int>(json)!;
        }

        public async Task RemoveAsync(int vehicleId, CancellationToken ct = default)
        {
            using var req = new HttpRequestMessage(HttpMethod.Delete, $"api/vehicles/{vehicleId}");
            await AttachAuthAsync(req, ct);

            using var resp = await _http.SendAsync(req, ct);
            await EnsureSuccessAsync(resp, ct);
        }

        // ---------- helpers ----------

        private async Task AttachAuthAsync(HttpRequestMessage req, CancellationToken ct)
        {
            var token = await _getTokenAsync(ct);
            if (string.IsNullOrWhiteSpace(token))
                throw new InvalidOperationException("Bearer token is missing");

            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        }

        private static async Task EnsureSuccessAsync(HttpResponseMessage resp, CancellationToken ct)
        {
            if (!resp.IsSuccessStatusCode)
            {
                var body = await resp.Content.ReadAsStringAsync(ct);
                // Reuse your ApiException class from ProfileApi (same namespace)
                throw new ApiException(
                    $"HTTP {(int)resp.StatusCode} {resp.StatusCode}. Body: {body}",
                    resp.StatusCode,
                    body);
            }
        }
    }
}
