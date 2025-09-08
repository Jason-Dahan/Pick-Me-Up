using System.Collections.Generic;
using Android.Gms.Maps.Model;

namespace PickMeUp.Platforms.Android.Driver.Routing
{
    public interface IRouteUpdateStrategy
    {
        /// Returns the remaining polyline given current position and the original route points.
        IReadOnlyList<LatLng> UpdateRemaining(LatLng current, IReadOnlyList<LatLng> fullRoute);
    }
}
