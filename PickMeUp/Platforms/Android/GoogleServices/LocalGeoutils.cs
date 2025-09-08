using Android.Gms.Maps.Model;
using PickMeUp.Shared;

namespace PickMeUp.Platforms.Android.GoogleServices
{
    public static class LocalGeoUtils
    {
        // Projects a point onto a polyline and returns:
        // (segmentIndex, projectedPoint, perpendicularDistanceMeters).
        // If no projection, segmentIndex = -1.
        public static (int segmentIndex, LatLng projected, double distanceMeters)
            ProjectPointToPolyline(IReadOnlyList<LatLng> polyline, LatLng p)
        {
            if (polyline == null || polyline.Count < 2)
                return (-1, new LatLng(0, 0), double.PositiveInfinity);

            int bestIdx = -1;
            LatLng bestPoint = new LatLng(0, 0);
            double bestDist = double.PositiveInfinity;

            for (int i = 0; i < polyline.Count - 1; i++)
            {
                var a = polyline[i];
                var b = polyline[i + 1];

                // Convert to cartesian-ish by treating lat/lng as planar for short segments
                var ax = a.Longitude; var ay = a.Latitude;
                var bx = b.Longitude; var by = b.Latitude;
                var px = p.Longitude; var py = p.Latitude;

                var abx = bx - ax; var aby = by - ay;
                var apx = px - ax; var apy = py - ay;

                var ab2 = abx * abx + aby * aby;
                if (ab2 == 0) continue;

                double t = (apx * abx + apy * aby) / ab2;
                if (t < 0) t = 0; else if (t > 1) t = 1;

                var projX = ax + t * abx;
                var projY = ay + t * aby;

                var proj = new LatLng(projY, projX);
                double dist = GeoUtils.HaversineMeters(p.Latitude,p.Longitude, proj.Latitude,proj.Longitude);

                if (dist < bestDist)
                {
                    bestDist = dist;
                    bestPoint = proj;
                    bestIdx = i;
                }
            }

            return (bestIdx, bestPoint, bestDist);
        }
    }
}
