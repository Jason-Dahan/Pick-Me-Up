using System.Net.Http.Json;
using PickMeUp.Platforms.Android.Net;
using PickMeUp.Shared.DTO;

namespace PickMeUp.Platforms.Android.Api
{
    public sealed class AccountApi
    {
        private readonly HttpClient _client;

        public AccountApi()
        {
            // Use the singleton HttpClient configured in UriClient
            _client = UriClient.Client;
        }

        // Get account status for the specified user.
        // Calls: GET api/account/status/{userId}
        public async Task<AccountStatusDto?> GetStatusAsync(int userId, CancellationToken ct = default)
        {
            using var resp = await _client.GetAsync($"api/account/status/{userId}", ct);
            resp.EnsureSuccessStatusCode();
            return await resp.Content.ReadFromJsonAsync<AccountStatusDto>(cancellationToken: ct);
        }
    }
}
