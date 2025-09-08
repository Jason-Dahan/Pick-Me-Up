using PickMeUp.Shared.DTO;

namespace PickMeUp.Backend.Repositories.Interfaces
{
    public interface IGoogleRepository
    {
        Task<(double lat, double lng)?> GeocodeAsync(string address, CancellationToken ct);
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

        Task<List<LatLngDto>> SnapToRoadsAsync(
        IReadOnlyList<LatLngDto> path, CancellationToken ct);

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
