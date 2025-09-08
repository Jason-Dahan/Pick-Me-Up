using Android.Gms.Maps.Model;

namespace PickMeUp.Platforms.Android.Map
{
    public enum StopType { Pickup, Dropoff }

    public sealed class StopCounter
    {
        public StopType Type { get; init; }
        public LatLng Center { get; init; }
        public Marker Marker { get; set; }
        public HashSet<int> PassengerIds { get; } = new();
    }
}
