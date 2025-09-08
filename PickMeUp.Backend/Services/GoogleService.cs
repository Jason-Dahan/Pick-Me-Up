using PickMeUp.Backend.Repositories.Interfaces;
using PickMeUp.Backend.Services.Interfaces;
using PickMeUp.Shared.DTO;
using PickMeUp.Shared;

namespace PickMeUp.Backend.Services
{
    public sealed class GoogleService : IGoogleService
    {
        private readonly IGoogleRepository _repo;
        public GoogleService(IGoogleRepository repo) => _repo = repo;

        //Returns the LatLng of an address
        public async Task<GeocodeResponseDto?> GeocodeAsync(string address, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(address)) return null;

            var res = await _repo.GeocodeAsync(address.Trim(), ct);
            if (res is null) return null;

            var (lat, lng) = res.Value;
            return new GeocodeResponseDto { Latitude = lat, Longitude = lng };
        }

        //Returns a list of places to autocomplete the user's typing
        public Task<List<PlacePredictionDto>> AutocompleteAsync(string query, string? sessionToken, CancellationToken ct)
       => _repo.AutocompleteAsync(query?.Trim() ?? "", sessionToken?.Trim(), ct);

        //Returns a place's details
        public Task<PlaceDetailsDto?> PlaceDetailsAsync(string placeId, string? sessionToken, CancellationToken ct)
            => _repo.PlaceDetailsAsync(placeId?.Trim() ?? "", sessionToken?.Trim(), ct);

        //Returns the encoded polyline
        public Task<string?> GetEncodedPolylineAsync(
       double originLat, double originLng,
       double destLat, double destLng,
       CancellationToken ct)
       => _repo.GetEncodedPolylineAsync(originLat, originLng, destLat, destLng, ct);

        //Gets the travel time between two points
        public Task<int> GetTravelTimeAsync(
        double originLat, double originLng,
        double destLat, double destLng,
        CancellationToken ct)
        => _repo.GetTravelTimeAsync(originLat, originLng, destLat, destLng, ct);

        //Returns if coords is on the route
        public async Task<bool> IsPickupOnRouteAsync(
        LatLngDto pickup, IReadOnlyList<LatLngDto> route, double toleranceMeters, CancellationToken ct)
        {
            if (route == null || route.Count < 2) return false;

            var snappedRoute = await _repo.SnapToRoadsAsync(route, ct);
            if (snappedRoute.Count == 0) return false;

            foreach (var pt in snappedRoute)
            {
                var d = GeoUtils.HaversineMeters(pickup.Latitude, pickup.Longitude, pt.Latitude, pt.Longitude);
                if (d <= toleranceMeters) return true;
            }
            return false;
        }

        //Returns the address from coords
        public Task<string?> ReverseGeocodeAsync(double lat, double lng, CancellationToken ct)
       => _repo.ReverseGeocodeAsync(lat, lng, ct);

        //Returns nav instructions
        public Task<List<NavStepDto>> GetNavigationInstructionsAsync(
        double originLat, double originLng, string destination, long departureTime, CancellationToken ct)
        => _repo.GetNavigationInstructionsAsync(originLat, originLng, destination?.Trim() ?? "", departureTime, ct);

        //Returns the route 
        public Task<RouteSummaryDto?> GetRouteAsync(
        double originLat, double originLng, string destination, long departureTime, CancellationToken ct)
        => _repo.GetRouteAsync(originLat, originLng, destination?.Trim() ?? "", departureTime, ct);

        //Returns the ETA
        public Task<string?> GetEtaAsync(double originLat, double originLng, string destination, CancellationToken ct)
       => _repo.GetEtaAsync(originLat, originLng, destination?.Trim() ?? "", ct);

    }
}

