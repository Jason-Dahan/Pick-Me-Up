namespace PickMeUp.Shared.DTO
{
    public sealed class RouteSummaryDto
    {
        public string? EtaText { get; set; }
        public int? EtaSeconds { get; set; }
        public string? EncodedPolyline { get; set; } 
    }
}
