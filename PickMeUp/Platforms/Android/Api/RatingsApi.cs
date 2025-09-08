using System.Net.Http.Headers;
using System.Text;
using Newtonsoft.Json;
using PickMeUp.Platforms.Android.Net;
using PickMeUp.Shared.DTO;

namespace PickMeUp.Platforms.Android.Api
{
    public sealed class RatingsApi
    {
        private readonly HttpClient _http = UriClient.Client;

        // POST /api/ratings/driver with body = byte (0..5). Requires Bearer token.
        public async Task RateDriverAsync(int targetDriverUserId, byte score, string bearerToken, CancellationToken ct = default)
        {
            if (score > 5) 
                score = 5;

            var body = new RatingDto { ReceiverId = targetDriverUserId, Rating = score };
            var json = JsonConvert.SerializeObject(body);

            using var req = new HttpRequestMessage(HttpMethod.Post, "/api/ratings/driver")
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);

            using var resp = await _http.SendAsync(req, ct);
            resp.EnsureSuccessStatusCode();
        }

        // POST /api/ratings/batch with a list of { userId, score }. Requires Bearer token.
        public async Task RatePassengersAsync(IEnumerable<RatingDto> ratings, string? bearerToken, CancellationToken ct = default)
        {
            if (ratings == null) throw new ArgumentNullException(nameof(ratings));
            if (string.IsNullOrWhiteSpace(bearerToken))
                throw new InvalidOperationException("Bearer token is missing");

            var json = JsonConvert.SerializeObject(ratings); // send a JSON array of RatingDto
            using var req = new HttpRequestMessage(HttpMethod.Post, "/api/ratings/batch")
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);

            using var resp = await _http.SendAsync(req, ct);

            if (!resp.IsSuccessStatusCode)
            {
                var body = await resp.Content.ReadAsStringAsync(ct);
                throw new HttpRequestException(
                    $"POST /api/ratings/batch failed: {(int)resp.StatusCode} {resp.StatusCode}. Body: {body}");
            }
        }

        // GET /api/ratings/{driveId}/passengers-for-rating
        public async Task<List<PassengerForRatingDto>> GetPassengersForRatingAsync(
            int driveId,
            string? bearerToken = null,
            CancellationToken ct = default)
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, $"/api/drives/{driveId}/passengers-for-rating");

            if (!string.IsNullOrWhiteSpace(bearerToken))
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);

            using var resp = await _http.SendAsync(req, ct);

            if (resp.StatusCode == System.Net.HttpStatusCode.NotFound)
                return new List<PassengerForRatingDto>(); // no passengers to rate

            resp.EnsureSuccessStatusCode();

            var json = await resp.Content.ReadAsStringAsync(ct);
            var list = JsonConvert.DeserializeObject<List<PassengerForRatingDto>>(json)
                       ?? new List<PassengerForRatingDto>();
            return list;
        }
    }
}
