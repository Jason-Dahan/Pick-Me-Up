using Android.Gms.Maps.Model;

namespace PickMeUp.Platforms.Android.Driver.Routing
{
    public sealed class StaticTrim : IRouteUpdateStrategy
    {
        public IReadOnlyList<LatLng> UpdateRemaining(LatLng current, IReadOnlyList<LatLng> pts)
        {
            if (pts == null || pts.Count < 2) return pts ?? Array.Empty<LatLng>();

            // Project to a local flat plane (same math you already use)
            double lat0 = Math.PI * current.Latitude / 180.0;

            (double x, double y) Proj(LatLng p)
            {
                double x = (Math.PI * p.Longitude / 180.0) * Math.Cos(lat0);
                double y = (Math.PI * p.Latitude / 180.0);
                return (x, y);
            }

            LatLng Unproj(double x, double y)
            {
                double lat = (180.0 / Math.PI) * y;
                double lon = (180.0 / Math.PI) * (x / Math.Cos(lat0));
                return new LatLng(lat, lon);
            }

            var (px, py) = Proj(current);
            double bestD2 = double.MaxValue;
            int bestSegStartIdx = 0;
            LatLng snapped = pts[0];

            for (int i = 0; i < pts.Count - 1; i++)
            {
                var a = pts[i];
                var b = pts[i + 1];

                var (ax, ay) = Proj(a);
                var (bx, by) = Proj(b);

                double vx = bx - ax, vy = by - ay;
                double wx = px - ax, wy = py - ay;

                double c1 = vx * wx + vy * wy;
                double c2 = vx * vx + vy * vy;
                double t = (c2 <= 0) ? 0 : Math.Max(0, Math.Min(1, c1 / c2)); // clamp [0,1]

                double cx = ax + t * vx, cy = ay + t * vy;
                double dx = px - cx, dy = py - cy;
                double d2 = dx * dx + dy * dy;

                if (d2 < bestD2)
                {
                    bestD2 = d2;
                    snapped = Unproj(cx, cy);
                    bestSegStartIdx = i;
                }
            }

            var remaining = new List<LatLng>(pts.Count - bestSegStartIdx) { snapped };
            for (int j = bestSegStartIdx + 1; j < pts.Count; j++) remaining.Add(pts[j]);
            return remaining;
        }
    }
}
