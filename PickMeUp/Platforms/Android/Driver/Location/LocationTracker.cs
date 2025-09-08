using Android.App;
using Android.Gms.Location;
using Android.Gms.Maps.Model;
using PickMeUp.Platforms.Android.Driver.Interfaces;

namespace PickMeUp.Platforms.Android.Driver.Location
{
    //This class represents a helper for GPS location tracking for drivers
    public class LocationTracker
    {
        private readonly IFusedLocationProviderClient _locationClient;
        private readonly LocationCallback _locationCallback;

        public LocationTracker(Activity activity, IRouteManager routeManager)
        {
            _locationClient = LocationServices.GetFusedLocationProviderClient(activity);
            _locationCallback = new LocationUpdateCallback(routeManager);
        }

        //Tracks the current location(updates with movement 0.5 sec without 1 sec)
        public async Task StartTrackingAsync()
        {
            var request = LocationRequest.Create()
                .SetPriority(LocationRequest.PriorityHighAccuracy)
                .SetInterval(1000)
                .SetFastestInterval(500);

            await _locationClient.RequestLocationUpdatesAsync(request, _locationCallback);
        }

        public async Task<LatLng?> GetLastKnownLocationAsync()
        {
            var location = await _locationClient.GetLastLocationAsync();
            if (location != null)
            {
                return new LatLng(location.Latitude, location.Longitude);
            }
            return null;
        }


        //Special class that runs it and its method when drivers move
        private class LocationUpdateCallback : LocationCallback
        {
            private readonly IRouteManager _routeManager;

            public LocationUpdateCallback(IRouteManager routeManager)
            {
                _routeManager = routeManager;
            }
            //Runs whenever movement is detected
            public override async void OnLocationResult(LocationResult result)
            {

                var location = result.LastLocation;
                float bearing = location.Bearing; //Faces direction of movement
                if (location == null) return;

                var latLng = new LatLng(location.Latitude, location.Longitude);
                _routeManager.UpdateCamera(latLng, bearing);//Move map to driver
                await _routeManager.RedrawRouteAsync(latLng);//Update the route
                await _routeManager.UpdateETAAsync(latLng);//Recalculate ETA
            }
        }
    }
}
