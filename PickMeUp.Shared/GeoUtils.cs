
namespace PickMeUp.Shared
{

    public static class GeoUtils
    {
        private const double EarthRadiusMeters = 6371000.0;

        // Haversine distance in meters between two LatLng points.
        public static double HaversineMeters(double lat1, double lon1, double lat2, double lon2)
        {
            const double R = EarthRadiusMeters; // mean Earth radius in meters
            double ToRad(double deg) => deg * Math.PI / 180.0;

            var dLat = ToRad(lat2 - lat1);
            var dLon = ToRad(lon2 - lon1);
            var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                    Math.Cos(ToRad(lat1)) * Math.Cos(ToRad(lat2)) *
                    Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
            var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
            return R * c;
        }

    }
}
