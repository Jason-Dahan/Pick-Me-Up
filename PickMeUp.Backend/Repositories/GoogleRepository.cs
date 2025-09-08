using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using Newtonsoft.Json.Linq;
using PickMeUp.Backend.Repositories.Interfaces;
using PickMeUp.Shared.DTO;

namespace PickMeUp.Backend.Repositories
{
    public sealed class GoogleRepository : IGoogleRepository
    {
        private readonly IHttpClientFactory _httpFactory;
        private readonly string _apiKey;

        public GoogleRepository(IHttpClientFactory httpFactory, IOptions<GoogleMapsOptions> opts)
        {
            _httpFactory = httpFactory;
            _apiKey = string.IsNullOrWhiteSpace(opts.Value.ApiKey)
                ? throw new InvalidOperationException("GoogleMaps:ApiKey missing.")
                : opts.Value.ApiKey;
        }

        //Returns the LatLng of an address
        public async Task<(double lat, double lng)?> GeocodeAsync(string address, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(address)) return null;

            var client = _httpFactory.CreateClient();
            client.BaseAddress ??= new Uri("https://maps.googleapis.com/");
            client.Timeout = TimeSpan.FromSeconds(10);

            var url = QueryHelpers.AddQueryString("maps/api/geocode/json", new Dictionary<string, string?>
            {
                ["address"] = address,
                ["key"] = _apiKey
            });

            using var resp = await client.GetAsync(url, ct);
            if (!resp.IsSuccessStatusCode) return null;

            var json = await resp.Content.ReadAsStringAsync(ct);
            if (string.IsNullOrWhiteSpace(json)) return null;

            JObject jo;
            try { jo = JObject.Parse(json); }
            catch { return null; }

            var status = (string?)jo["status"];
            if (!string.Equals(status, "OK", StringComparison.OrdinalIgnoreCase))
                return null;

            var loc = jo["results"]?.FirstOrDefault()?["geometry"]?["location"];
            var lat = (double?)loc?["lat"];
            var lng = (double?)loc?["lng"];
            if (lat is null || lng is null) return null;

            return (lat.Value, lng.Value);
        }

        //Returns the list of places based on the user's input
        public async Task<List<PlacePredictionDto>> AutocompleteAsync(string query, string? sessionToken, CancellationToken ct)
        {
            var client = _httpFactory.CreateClient();
            client.BaseAddress ??= new Uri("https://maps.googleapis.com/");
            client.Timeout = TimeSpan.FromSeconds(10);

            var qs = new Dictionary<string, string?>
            {
                ["input"] = query,
                ["types"] = "geocode",
                ["components"] = "country:il",
                ["key"] = _apiKey
            };
            if (!string.IsNullOrWhiteSpace(sessionToken))
                qs["sessiontoken"] = sessionToken;

            var url = QueryHelpers.AddQueryString("maps/api/place/autocomplete/json", qs);
            using var resp = await client.GetAsync(url, ct);
            if (!resp.IsSuccessStatusCode) return new List<PlacePredictionDto>();

            var jo = JObject.Parse(await resp.Content.ReadAsStringAsync(ct));
            var status = (string?)jo["status"];
            if (status is null || (status != "OK" && status != "ZERO_RESULTS")) return new List<PlacePredictionDto>();

            var list = new List<PlacePredictionDto>();
            foreach (var p in (JArray?)jo["predictions"] ?? new JArray())
            {
                var desc = (string?)p["description"];
                var pid = (string?)p["place_id"];
                if (!string.IsNullOrWhiteSpace(desc) && !string.IsNullOrWhiteSpace(pid))
                    list.Add(new PlacePredictionDto { Description = desc, PlaceId = pid });
            }
            return list;
        }

        //Returns the details of a place
        public async Task<PlaceDetailsDto?> PlaceDetailsAsync(string placeId, string? sessionToken, CancellationToken ct)
        {
            var client = _httpFactory.CreateClient();
            client.BaseAddress ??= new Uri("https://maps.googleapis.com/");
            client.Timeout = TimeSpan.FromSeconds(10);

            var qs = new Dictionary<string, string?>
            {
                ["place_id"] = placeId,
                ["fields"] = "name,formatted_address,geometry/location",
                ["key"] = _apiKey
            };
            if (!string.IsNullOrWhiteSpace(sessionToken))
                qs["sessiontoken"] = sessionToken;

            var url = QueryHelpers.AddQueryString("maps/api/place/details/json", qs);
            using var resp = await client.GetAsync(url, ct);
            if (!resp.IsSuccessStatusCode) return null;

            var jo = JObject.Parse(await resp.Content.ReadAsStringAsync(ct));
            var status = (string?)jo["status"];
            if (!string.Equals(status, "OK", StringComparison.OrdinalIgnoreCase)) return null;

            var res = jo["result"];
            var loc = res?["geometry"]?["location"];
            var lat = (double?)loc?["lat"];
            var lng = (double?)loc?["lng"];
            if (lat is null || lng is null) return null;

            return new PlaceDetailsDto
            {
                Name = (string?)res?["name"] ?? "",
                Address = (string?)res?["formatted_address"] ?? "",
                Latitude = lat.Value,
                Longitude = lng.Value
            };
        }

        //Returns the encoded polyline
        public async Task<string?> GetEncodedPolylineAsync(
       double originLat, double originLng,
       double destLat, double destLng,
       CancellationToken ct)
        {
            var client = _httpFactory.CreateClient();
            client.BaseAddress ??= new Uri("https://maps.googleapis.com/");
            client.Timeout = TimeSpan.FromSeconds(10);

            // format doubles with invariant culture to enforce decimal dot
            string F(double d) => d.ToString("G17", CultureInfo.InvariantCulture);

            var qs = new Dictionary<string, string?>
            {
                ["origin"] = $"{F(originLat)},{F(originLng)}",
                ["destination"] = $"{F(destLat)},{F(destLng)}",
                ["mode"] = "driving",
                // ["alternatives"] = "false",
                ["key"] = _apiKey
            };

            var url = QueryHelpers.AddQueryString("maps/api/directions/json", qs);

            using var resp = await client.GetAsync(url, ct);
            if (!resp.IsSuccessStatusCode) return null;

            var json = await resp.Content.ReadAsStringAsync(ct);
            if (string.IsNullOrWhiteSpace(json)) return null;

            JObject jo;
            try { jo = JObject.Parse(json); }
            catch { return null; }

            var status = (string?)jo["status"];
            if (!string.Equals(status, "OK", StringComparison.OrdinalIgnoreCase))
                return null;

            var poly = (string?)jo["routes"]?.FirstOrDefault()?["overview_polyline"]?["points"];
            return string.IsNullOrWhiteSpace(poly) ? null : poly;
        }

        //Gets the travel time between to points
        public async Task<int> GetTravelTimeAsync(
        double originLat, double originLng,
        double destLat, double destLng,
        CancellationToken ct)
        {
            var client = _httpFactory.CreateClient();
            client.BaseAddress ??= new Uri("https://maps.googleapis.com/");
            client.Timeout = TimeSpan.FromSeconds(10);

            string F(double d) => d.ToString("G17", CultureInfo.InvariantCulture);

            var qs = new Dictionary<string, string?>
            {
                ["origin"] = $"{F(originLat)},{F(originLng)}",
                ["destination"] = $"{F(destLat)},{F(destLng)}",
                ["mode"] = "driving",
                ["key"] = _apiKey
            };

            var url = QueryHelpers.AddQueryString("maps/api/directions/json", qs);

            using var resp = await client.GetAsync(url, ct);
            if (!resp.IsSuccessStatusCode) return -1;

            var json = await resp.Content.ReadAsStringAsync(ct);
            if (string.IsNullOrWhiteSpace(json)) return -1;

            JObject jo;
            try { jo = JObject.Parse(json); }
            catch { return -1; }

            var status = (string?)jo["status"];
            if (!string.Equals(status, "OK", StringComparison.OrdinalIgnoreCase))
                return -1;

            var secs = (int?)jo["routes"]?.FirstOrDefault()?["legs"]?.FirstOrDefault()?["duration"]?["value"];
            return secs ?? -1;
        }

        //Takes a rough coords and snaps it to a road
        public async Task<List<LatLngDto>> SnapToRoadsAsync(
        IReadOnlyList<LatLngDto> path, CancellationToken ct)
        {
            var snapped = new List<LatLngDto>();
            if (path == null || path.Count < 2) return snapped;

            // Downsample to <= 100 points (simple stride)
            var pts = Downsample(path, 100);

            string F(double d) => d.ToString("G17", CultureInfo.InvariantCulture);
            var pathParam = string.Join("|", pts.Select(p => $"{F(p.Latitude)},{F(p.Longitude)}"));

            var qs = new Dictionary<string, string?>
            {
                ["path"] = pathParam,
                ["interpolate"] = "true",
                ["key"] = _apiKey
            };

            var client = _httpFactory.CreateClient();
            client.BaseAddress ??= new Uri("https://roads.googleapis.com/");
            client.Timeout = TimeSpan.FromSeconds(10);

            var url = QueryHelpers.AddQueryString("v1/snapToRoads", qs);

            using var resp = await client.GetAsync(url, ct);
            if (!resp.IsSuccessStatusCode) return snapped;

            var json = await resp.Content.ReadAsStringAsync(ct);
            if (string.IsNullOrWhiteSpace(json)) return snapped;

            JObject jo;
            try { jo = JObject.Parse(json); }
            catch { return snapped; }

            var arr = jo["snappedPoints"] as JArray;
            if (arr == null || arr.Count == 0) return snapped;

            foreach (var sp in arr)
            {
                var loc = sp["location"];
                var lat = (double?)loc?["latitude"];
                var lng = (double?)loc?["longitude"];
                if (lat.HasValue && lng.HasValue)
                    snapped.Add(new LatLngDto { Latitude = lat.Value, Longitude = lng.Value });
            }

            return snapped;
        }

        //Returns the address of coords
        public async Task<string?> ReverseGeocodeAsync(double lat, double lng, CancellationToken ct)
        {
            var client = _httpFactory.CreateClient();
            client.BaseAddress ??= new Uri("https://maps.googleapis.com/");
            client.Timeout = TimeSpan.FromSeconds(10);

            string F(double d) => d.ToString("G17", CultureInfo.InvariantCulture);

            var qs = new Dictionary<string, string?>
            {
                ["latlng"] = $"{F(lat)},{F(lng)}",
                ["key"] = _apiKey
            };

            var url = QueryHelpers.AddQueryString("maps/api/geocode/json", qs);

            using var resp = await client.GetAsync(url, ct);
            if (!resp.IsSuccessStatusCode) return null;

            var json = await resp.Content.ReadAsStringAsync(ct);
            if (string.IsNullOrWhiteSpace(json)) return null;

            JObject jo;
            try { jo = JObject.Parse(json); }
            catch { return null; }

            var status = (string?)jo["status"];
            if (!string.Equals(status, "OK", StringComparison.OrdinalIgnoreCase)) return null;

            var addr = (string?)jo["results"]?.FirstOrDefault()?["formatted_address"];
            return string.IsNullOrWhiteSpace(addr) ? null : addr;
        }


        private static List<LatLngDto> Downsample(IReadOnlyList<LatLngDto> pts, int max)
        {
            if (pts.Count <= max) return pts.ToList();
            var result = new List<LatLngDto>(max);
            var stride = (double)(pts.Count - 1) / (max - 1);
            for (int i = 0; i < max; i++)
            {
                var idx = (int)Math.Round(i * stride);
                if (idx >= pts.Count) idx = pts.Count - 1;
                result.Add(pts[idx]);
            }
            return result;
        }

        //Returns the navigation instructions
        public async Task<List<NavStepDto>> GetNavigationInstructionsAsync(
       double originLat, double originLng, string destination, long departureTime, CancellationToken ct)
        {
            var client = _httpFactory.CreateClient();
            client.BaseAddress ??= new Uri("https://maps.googleapis.com/");
            client.Timeout = TimeSpan.FromSeconds(10);

            string F(double d) => d.ToString("G17", CultureInfo.InvariantCulture);

            var qs = new Dictionary<string, string?>
            {
                ["origin"] = $"{F(originLat)},{F(originLng)}",
                ["destination"] = destination,              // free text; Google geocodes it
                ["mode"] = "driving",
                ["departure_time"] = departureTime.ToString(CultureInfo.InvariantCulture),
                // Optional: language/region
                // ["language"]       = "he",
                // ["region"]         = "il",
                ["key"] = _apiKey
            };

            var url = QueryHelpers.AddQueryString("maps/api/directions/json", qs);

            using var resp = await client.GetAsync(url, ct);
            if (!resp.IsSuccessStatusCode) return new List<NavStepDto>();

            var json = await resp.Content.ReadAsStringAsync(ct);
            if (string.IsNullOrWhiteSpace(json)) return new List<NavStepDto>();

            JObject jo;
            try { jo = JObject.Parse(json); } catch { return new List<NavStepDto>(); }

            var status = (string?)jo["status"];
            if (!string.Equals(status, "OK", StringComparison.OrdinalIgnoreCase))
                return new List<NavStepDto>();

            var steps = jo["routes"]?.FirstOrDefault()?["legs"]?.FirstOrDefault()?["steps"] as JArray;
            if (steps == null || steps.Count == 0) return new List<NavStepDto>();

            var list = new List<NavStepDto>(steps.Count);
            foreach (var step in steps)
            {
                var instructionHtml = (string?)step?["html_instructions"] ?? "";
                var distanceText = (string?)step?["distance"]?["text"];
                var endLoc = step?["end_location"];
                var lat = (double?)endLoc?["lat"] ?? 0d;
                var lng = (double?)endLoc?["lng"] ?? 0d;

                var clean = Regex.Replace(instructionHtml, "<.*?>", string.Empty);
                var prefix = !string.IsNullOrWhiteSpace(distanceText) ? $"In {distanceText}, " : string.Empty;
                list.Add(new NavStepDto
                {
                    Instruction = prefix + clean,
                    StepLocation = new LatLngDto { Latitude = lat, Longitude = lng }
                });
            }
            return list;
        }

        //Gets the route summary
        public async Task<RouteSummaryDto?> GetRouteAsync(
        double originLat, double originLng, string destination, long departureTime, CancellationToken ct)
        {
            var client = _httpFactory.CreateClient();
            client.BaseAddress ??= new Uri("https://maps.googleapis.com/");
            client.Timeout = TimeSpan.FromSeconds(10);

            string F(double d) => d.ToString("G17", CultureInfo.InvariantCulture);

            var qs = new Dictionary<string, string?>
            {
                ["origin"] = $"{F(originLat)},{F(originLng)}",
                ["destination"] = destination, // free text allowed
                ["mode"] = "driving",
                ["departure_time"] = departureTime.ToString(CultureInfo.InvariantCulture),
                // Prefer traffic-aware estimate when possible:
                ["traffic_model"] = "best_guess",
                ["key"] = _apiKey
            };

            var url = QueryHelpers.AddQueryString("maps/api/directions/json", qs);

            using var resp = await client.GetAsync(url, ct);
            if (!resp.IsSuccessStatusCode) return null;

            var json = await resp.Content.ReadAsStringAsync(ct);
            if (string.IsNullOrWhiteSpace(json)) return null;

            JObject jo;
            try { jo = JObject.Parse(json); } catch { return null; }

            var status = (string?)jo["status"];
            if (!string.Equals(status, "OK", StringComparison.OrdinalIgnoreCase)) return null;

            var route = jo["routes"]?.FirstOrDefault();
            if (route is null) return null;

            var leg = route["legs"]?.FirstOrDefault();
            var poly = (string?)route["overview_polyline"]?["points"];

            // Prefer duration_in_traffic; fallback to duration
            var etaText = (string?)leg?["duration_in_traffic"]?["text"]
                       ?? (string?)leg?["duration"]?["text"];
            var etaSecs = (int?)leg?["duration_in_traffic"]?["value"]
                       ?? (int?)leg?["duration"]?["value"];

            return new RouteSummaryDto
            {
                EtaText = etaText,
                EtaSeconds = etaSecs,
                EncodedPolyline = poly
            };
        }

        //Gets the ETA
        public async Task<string?> GetEtaAsync(double originLat, double originLng, string destination, CancellationToken ct)
        {
            var client = _httpFactory.CreateClient();
            client.BaseAddress ??= new Uri("https://maps.googleapis.com/");
            client.Timeout = TimeSpan.FromSeconds(10);

            string F(double d) => d.ToString("G17", CultureInfo.InvariantCulture);

            var qs = new Dictionary<string, string?>
            {
                ["origin"] = $"{F(originLat)},{F(originLng)}",
                ["destination"] = destination,
                ["mode"] = "driving",
                ["key"] = _apiKey
            };

            var url = QueryHelpers.AddQueryString("maps/api/directions/json", qs);

            using var resp = await client.GetAsync(url, ct);
            if (!resp.IsSuccessStatusCode) return null;

            var json = await resp.Content.ReadAsStringAsync(ct);
            if (string.IsNullOrWhiteSpace(json)) return null;

            JObject jo;
            try { jo = JObject.Parse(json); }
            catch { return null; }

            var status = (string?)jo["status"];
            if (!string.Equals(status, "OK", StringComparison.OrdinalIgnoreCase)) return null;

            return (string?)jo["routes"]?.FirstOrDefault()?["legs"]?.FirstOrDefault()?["duration"]?["text"];
        }
    }
}
