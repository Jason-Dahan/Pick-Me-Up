using Microsoft.AspNetCore.Mvc;
using PickMeUp.Shared.DTO;
using PickMeUp.Backend.Services.Interfaces;
namespace PickMeUp.Backend.Controllers
{
    [ApiController]
    [Route("api/google")]
    public sealed class GoogleController : ControllerBase
    {
        private readonly IGoogleService _service;
        public GoogleController(IGoogleService service) => _service = service;

        //Gets the address' coords
        [HttpGet("geocode")]
        public async Task<ActionResult<GeocodeResponseDto>> Geocode(
            [FromQuery] string address,
            CancellationToken ct)
        {
            var dto = await _service.GeocodeAsync(address, ct);
            return dto is null ? NotFound() : Ok(dto);
        }

        //Autocomplete list of places
        [HttpGet("autocomplete")]
        public async Task<ActionResult<List<PlacePredictionDto>>> Autocomplete(
        [FromQuery] string query,
        [FromQuery] string? sessionToken,
        CancellationToken ct)
        {
            var items = await _service.AutocompleteAsync(query, sessionToken, ct);
            return Ok(items);
        }

        //Returns the details of the place
        [HttpGet("place-details")]
        public async Task<ActionResult<PlaceDetailsDto>> PlaceDetails(
            [FromQuery] string placeId,
            [FromQuery] string? sessionToken,
            CancellationToken ct)
        {
            var dto = await _service.PlaceDetailsAsync(placeId, sessionToken, ct);
            return dto is null ? NotFound() : Ok(dto);
        }

        //Returns the polyline
        [HttpGet("polyline")]
        public async Task<ActionResult<PolylineResponseDto>> GetPolyline(
        [FromQuery] double originLat,
        [FromQuery] double originLng,
        [FromQuery] double destLat,
        [FromQuery] double destLng,
        CancellationToken ct)
        {
            var poly = await _service.GetEncodedPolylineAsync(originLat, originLng, destLat, destLng, ct);
            return poly is null ? NotFound() : Ok(new PolylineResponseDto { EncodedPolyline = poly });
        }

        //Calculates the travel time in seconds
        [HttpGet("traveltime")]
        public async Task<ActionResult<TravelTimeResponseDto>> GetTravelTime(
       [FromQuery] double originLat,
       [FromQuery] double originLng,
       [FromQuery] double destLat,
       [FromQuery] double destLng,
       CancellationToken ct)
        {
            var secs = await _service.GetTravelTimeAsync(originLat, originLng, destLat, destLng, ct);
            return secs < 0 ? NotFound() : Ok(new TravelTimeResponseDto { Seconds = secs });
        }

        //Checks if a point is on a route
        [HttpPost("is-pickup-on-route")]
        public async Task<ActionResult<PickupOnRouteResponse>> IsPickupOnRoute(
        [FromBody] PickupOnRouteRequest req, CancellationToken ct)
        {
            if (req is null || req.RoutePolyline is null || req.RoutePolyline.Count < 2)
                return Ok(new PickupOnRouteResponse { IsOnRoute = false });

            var isOn = await _service.IsPickupOnRouteAsync(req.Pickup, req.RoutePolyline, req.ToleranceMeters, ct);
            return Ok(new PickupOnRouteResponse { IsOnRoute = isOn });
        }

        //Returns the address of coords
        [HttpGet("reversegeocode")]
        public async Task<ActionResult<ReverseGeocodeResponseDto>> ReverseGeocode(
        [FromQuery] double lat,
        [FromQuery] double lng,
        CancellationToken ct)
        {
            var addr = await _service.ReverseGeocodeAsync(lat, lng, ct);
            return addr is null ? NotFound() : Ok(new ReverseGeocodeResponseDto { Address = addr });
        }

        //Returns navigation steps between two points
        [HttpGet("nav-steps")]
        public async Task<ActionResult<List<NavStepDto>>> GetNavSteps(
       [FromQuery] double originLat,
       [FromQuery] double originLng,
       [FromQuery] string destination,
       [FromQuery] long departureTime,
       CancellationToken ct)
        {
            var steps = await _service.GetNavigationInstructionsAsync(originLat, originLng, destination, departureTime, ct);
            return Ok(steps); // empty list if none
        }

        //Gets the route 
        [HttpGet("route")]
        public async Task<ActionResult<RouteSummaryDto>> GetRoute(
        [FromQuery] double originLat,
        [FromQuery] double originLng,
        [FromQuery] string destination,
        [FromQuery] long departureTime,
        CancellationToken ct)
        {
            var dto = await _service.GetRouteAsync(originLat, originLng, destination, departureTime, ct);
            return dto is null ? NotFound() : Ok(dto);
        }

        //Gets the ETA
        [HttpGet("eta")]
        public async Task<ActionResult<EtaResponseDto>> GetEta(
       [FromQuery] double originLat,
       [FromQuery] double originLng,
       [FromQuery] string destination,
       CancellationToken ct)
        {
            var eta = await _service.GetEtaAsync(originLat, originLng, destination, ct);
            return eta is null ? NotFound() : Ok(new EtaResponseDto { Eta = eta });
        }


    }

    }
