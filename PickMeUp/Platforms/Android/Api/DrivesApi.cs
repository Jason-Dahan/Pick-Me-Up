using System.Net.Http.Json;
using Newtonsoft.Json;
using PickMeUp.Shared.DTO;
using PickMeUp.Platforms.Android.Net;

namespace PickMeUp.Platforms.Android.Api
{
    public sealed class DrivesApi
    {
        private readonly HttpClient _client = UriClient.Client;

        public void SetBearerToken(string? token) =>
        UriClient.SetBearerToken(token);

        //Create a new drive. Returns the created driveId.
        public async Task<int> CreateAsync(DriveDto dto, CancellationToken ct = default)
        {
            using var response = await _client.PostAsJsonAsync("api/drives", dto, ct);
            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(ct);
                System.Diagnostics.Debug.WriteLine($"[DrivesApi] Create failed: {(int)response.StatusCode} {response.ReasonPhrase} — {body}");
                return 0;
            }
            var obj = await response.Content.ReadFromJsonAsync<Dictionary<string, int>>(cancellationToken: ct);
            return obj is not null && obj.TryGetValue("driveId", out var id) ? id : 0;
        }

        //Search drives with optional filters.
        public async Task<List<DriveDto>> SearchByPickupAsync(
    double pickupLat,
    double pickupLng,
    DateTime desiredUtc,
    int windowMinutes = 30,
    int? minSeats = 1,
    CancellationToken ct = default)
        {
            string F(double d) => d.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var desiredIso = (desiredUtc.Kind == DateTimeKind.Utc
                ? desiredUtc
                : DateTime.SpecifyKind(desiredUtc, DateTimeKind.Utc)).ToString("o");

            var url = $"api/drives?pickupLat={F(pickupLat)}&pickupLng={F(pickupLng)}" +
                      $"&desiredUtc={Uri.EscapeDataString(desiredIso)}" +
                      $"&windowMinutes={windowMinutes}" +
                      (minSeats.HasValue ? $"&minSeats={minSeats.Value}" : "");

            using var response = await _client.GetAsync(url, ct);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync(ct);
            return JsonConvert.DeserializeObject<List<DriveDto>>(json) ?? new List<DriveDto>();
        }

        //Delete a drive.
        public async Task DeleteAsync(int id, CancellationToken ct = default)
        {
            using var response = await _client.DeleteAsync($"api/drives/{id}", ct);
            response.EnsureSuccessStatusCode();
        }
    }
}
