namespace PickMeUp.Shared.DTO
{
    public sealed class PickupOnRouteRequest
    {
        public LatLngDto Pickup { get; set; } = new();
        public List<LatLngDto> RoutePolyline { get; set; } = new(); 
        public double ToleranceMeters { get; set; } = 30;          
    }
}
