using Android.Gms.Maps.Model;

namespace PickMeUp.Platforms.Android.Driver.Interfaces
{
    //This is an interface of methods that handle route management
    public interface IRouteManager
    {
        Task RedrawRouteAsync(LatLng currentLocation);
        Task UpdateETAAsync(LatLng currentLocation);
        void UpdateCamera(LatLng currentLocation, float bearing);
        Task LoadNavigationInstructionsAsync(LatLng currentLocation);
        void UpdateRouteProgress(LatLng currentLocation);
    }
}
