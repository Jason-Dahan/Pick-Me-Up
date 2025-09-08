using PickMeUp.Shared.DTO;

namespace PickMeUp.Backend.Services.Interfaces
{
    public interface IGoogleService
    {
        Task<GeocodeResponseDto?> GeocodeAsync(string address, CancellationToken ct);
        Task<List<PlacePredictionDto>> AutocompleteAsync(string query, string? sessionToken, CancellationToken ct);
        Task<PlaceDetailsDto?> PlaceDetailsAsync(string placeId, string? sessionToken, CancellationToken ct);
        Task<string?> GetEncodedPolylineAsync(
       double originLat, double originLng,
       double destLat, double destLng,
       CancellationToken ct);

        Task<int> GetTravelTimeAsync(
         double originLat, double originLng,
         double destLat, double destLng,
         CancellationToken ct);

        Task<bool> IsPickupOnRouteAsync(
       LatLngDto pickup, IReadOnlyList<LatLngDto> route, double toleranceMeters, CancellationToken ct);

        Task<string?> ReverseGeocodeAsync(double lat, double lng, CancellationToken ct);

        Task<List<NavStepDto>> GetNavigationInstructionsAsync(
        double originLat, double originLng, string destination, long departureTime, CancellationToken ct);

        Task<RouteSummaryDto?> GetRouteAsync(
        double originLat, double originLng,
        string destination, long departureTime,
        CancellationToken ct);

        Task<string?> GetEtaAsync(double originLat, double originLng, string destination, CancellationToken ct);



    }
}
