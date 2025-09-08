using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Android.Gms.Maps.Model;

namespace PickMeUp.Platforms.Android.Driver.Utils
{
    public static class SphericalUtil
    {
        private const double EarthRadius = 6371000; // in meters

        public static double ComputeDistanceBetween(LatLng from, LatLng to)
        {
            var lat1 = DegreesToRadians(from.Latitude);
            var lon1 = DegreesToRadians(from.Longitude);
            var lat2 = DegreesToRadians(to.Latitude);
            var lon2 = DegreesToRadians(to.Longitude);

            var dlat = lat2 - lat1;
            var dlon = lon2 - lon1;

            var a = Math.Sin(dlat / 2) * Math.Sin(dlat / 2) +
                    Math.Cos(lat1) * Math.Cos(lat2) *
                    Math.Sin(dlon / 2) * Math.Sin(dlon / 2);

            var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
            return EarthRadius * c;
        }

        private static double DegreesToRadians(double degrees) => degrees * Math.PI / 180.0;
    }

}
