using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Newtonsoft.Json;
using PickMeUp.Platforms.Android.Net;
using PickMeUp.Shared.DTO;

namespace PickMeUp.Platforms.Android.Api
{
    //Strongly-typed API for profile endpoints.
    public sealed class ProfileApi
    {
        private readonly HttpClient _http;
        private readonly Func<CancellationToken, Task<string?>> _getTokenAsync;

        public ProfileApi(Func<CancellationToken, Task<string?>> getTokenAsync)
        {
            _http = UriClient.Client;
            _getTokenAsync = getTokenAsync ?? throw new ArgumentNullException(nameof(getTokenAsync));
        }
        public async Task<ProfileDto> GetMeAsync(CancellationToken ct = default)
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, "api/profile/me");
            await AttachAuthAsync(req, ct);

            using var resp = await _http.SendAsync(req, ct);
            await EnsureSuccessAsync(resp, ct);

            var json = await resp.Content.ReadAsStringAsync(ct);
            var dto = JsonConvert.DeserializeObject<ProfileDto>(json);
            if (dto == null)
                throw new ApiException("Empty or invalid response when fetching profile.", resp.StatusCode, json);

            return dto;
        }

        public async Task SubmitLicenseAsync(CancellationToken ct = default)
        {
            using var req = new HttpRequestMessage(HttpMethod.Put, "api/profile/license")
            {
                Content = new StringContent("{}", Encoding.UTF8, "application/json")
            };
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
                throw new ApiException(
                    $"HTTP {(int)resp.StatusCode} {resp.StatusCode}. Body: {body}",
                    resp.StatusCode,
                    body);
            }
        }
    }

    /// <summary>
    /// Uniform API error with StatusCode + raw Body.
    /// </summary>
    public sealed class ApiException : Exception
    {
        public HttpStatusCode StatusCode { get; }
        public string? Body { get; }

        public ApiException(string message, HttpStatusCode statusCode, string? body = null)
            : base(message)
        {
            StatusCode = statusCode;
            Body = body;
        }
    }
}
