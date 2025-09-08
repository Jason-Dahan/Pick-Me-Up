using System.Net.Http.Json;
using Android.Gms.Maps.Model;
using PickMeUp.Platforms.Android.Net;
using PickMeUp.Shared.DTO;
using PickMeUp.Platforms.Android.Map;

namespace PickMeUp.Platforms.Android.Api
{
    public sealed class GoogleApi
    {
        private readonly HttpClient _client = UriClient.Client;

        public GoogleApi()
        {
        }

        //Gets the LatLng of an address
        public async Task<LatLng?> GeocodeAsync(string address, CancellationToken ct = default)
        {
            var url = $"api/google/geocode?address={Uri.EscapeDataString(address)}";
            using var resp = await _client.GetAsync(url, ct);
            if (!resp.IsSuccessStatusCode)
                return null;

            var dto = await resp.Content.ReadFromJsonAsync<GeocodeResponseDto>(cancellationToken: ct);
            return dto is null ? null : new LatLng(dto.Latitude, dto.Longitude);
        }

        //Gets a list of autocomplete locations
        public async Task<List<PlacePredictionDto>> AutocompleteAsync(
        string query, string? sessionToken = null, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(query)) return new List<PlacePredictionDto>();

            var url = $"api/google/autocomplete?query={Uri.EscapeDataString(query)}";
            if (!string.IsNullOrWhiteSpace(sessionToken))
                url += $"&sessionToken={Uri.EscapeDataString(sessionToken)}";

            using var resp = await _client.GetAsync(url, ct);
            if (!resp.IsSuccessStatusCode) return new List<PlacePredictionDto>();

            return await resp.Content.ReadFromJsonAsync<List<PlacePredictionDto>>(cancellationToken: ct)
                   ?? new List<PlacePredictionDto>();
        }

        //Gets details on a place
        public async Task<PlaceDetailsDto?> GetPlaceDetailsAsync(
            string placeId, string? sessionToken = null, CancellationToken ct = default)
        {
            var url = $"api/google/place-details?placeId={Uri.EscapeDataString(placeId)}";
            if (!string.IsNullOrWhiteSpace(sessionToken))
                url += $"&sessionToken={Uri.EscapeDataString(sessionToken)}";

            using var resp = await _client.GetAsync(url, ct);
            if (!resp.IsSuccessStatusCode) return null;

            return await resp.Content.ReadFromJsonAsync<PlaceDetailsDto>(cancellationToken: ct);
        }

        //Gets the time it takes in seconds to travel to a location from origin
        public async Task<int> GetTravelTimeAsync(LatLng origin, LatLng destination, CancellationToken ct = default)
        {
            string F(double d) => d.ToString(System.Globalization.CultureInfo.InvariantCulture);

            var url = $"api/google/traveltime?originLat={F(origin.Latitude)}&originLng={F(origin.Longitude)}" +
                      $"&destLat={F(destination.Latitude)}&destLng={F(destination.Longitude)}";

            using var resp = await _client.GetAsync(url, ct);
            if (!resp.IsSuccessStatusCode) return -1;

            var dto = await resp.Content.ReadFromJsonAsync<TravelTimeResponseDto>(cancellationToken: ct);
            return dto?.Seconds ?? -1;
        }

        //Returns the encoded polyline
        public async Task<string?> GetEncodedPolylineAsync(LatLng origin, LatLng destination, CancellationToken ct = default)
        {
            string F(double d) => d.ToString(System.Globalization.CultureInfo.InvariantCulture);

            var url = $"api/google/polyline?originLat={F(origin.Latitude)}&originLng={F(origin.Longitude)}" +
                      $"&destLat={F(destination.Latitude)}&destLng={F(destination.Longitude)}";

            using var resp = await _client.GetAsync(url, ct);
            if (!resp.IsSuccessStatusCode) return null;

            var dto = await resp.Content.ReadFromJsonAsync<PolylineResponseDto>(cancellationToken: ct);
            return dto?.EncodedPolyline;
        }

        //Gets the instructions from the origin to destination
        public async Task<List<(string Instruction, LatLng StepLocation)>> GetNavigationInstructions(
       double originLat, double originLng, string destination, long departureTime, CancellationToken ct = default)
        {
            string F(double d) => d.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var url = $"api/google/nav-steps?originLat={F(originLat)}&originLng={F(originLng)}" +
                      $"&destination={Uri.EscapeDataString(destination)}&departureTime={departureTime}";

            using var resp = await _client.GetAsync(url, ct);
            if (!resp.IsSuccessStatusCode) return new List<(string, LatLng)>();

            var dtos = await resp.Content.ReadFromJsonAsync<List<NavStepDto>>(cancellationToken: ct);
            if (dtos == null) return new List<(string, LatLng)>();

            return dtos.Select(d => (d.Instruction, new LatLng(d.StepLocation.Latitude, d.StepLocation.Longitude))).ToList();
        }

        //Draws the route from origin to destination
        public async Task DrawRoute(
        double originLat,
        double originLng,
        string destination,
        long departureTime,
        Action<string>? onEtaReady = null,
        Action<List<LatLng>>? onRouteReady = null,
        CancellationToken ct = default)
        {
            try
            {
                string F(double d) => d.ToString(System.Globalization.CultureInfo.InvariantCulture);
                var url = $"api/google/route?originLat={F(originLat)}&originLng={F(originLng)}" +
                          $"&destination={Uri.EscapeDataString(destination)}&departureTime={departureTime}";

                using var resp = await _client.GetAsync(url, ct);
                if (!resp.IsSuccessStatusCode) return;

                var dto = await resp.Content.ReadFromJsonAsync<RouteSummaryDto>(cancellationToken: ct);
                if (dto == null) return;

                // Notify ETA
                if (!string.IsNullOrWhiteSpace(dto.EtaText))
                    onEtaReady?.Invoke(dto.EtaText);

                // Decode polyline and notify
                if (!string.IsNullOrWhiteSpace(dto.EncodedPolyline))
                {
                    var decoded = MapService.DecodePolyline(dto.EncodedPolyline);
                    onRouteReady?.Invoke(decoded);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"DrawRoute error: {ex.Message}");
            }
        }

        //Updates the ETA based on location and destination
        public async Task<string?> UpdateEta(LatLng origin, string destination, CancellationToken ct = default)
        {
            string F(double d) => d.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var url = $"api/google/eta?originLat={F(origin.Latitude)}&originLng={F(origin.Longitude)}" +
                      $"&destination={Uri.EscapeDataString(destination)}";

            using var resp = await _client.GetAsync(url, ct);
            if (!resp.IsSuccessStatusCode) return null;

            var dto = await resp.Content.ReadFromJsonAsync<EtaResponseDto>(cancellationToken: ct);
            return dto?.Eta;
        }

        //Checks if the location address is valid.
        public async Task<bool> IsValidLocationAsync(string address)
        {
            var coords = await GeocodeAsync(address);
            return coords != null;
        }
    }
    }
