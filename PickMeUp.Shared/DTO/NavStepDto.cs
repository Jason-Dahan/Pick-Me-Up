namespace PickMeUp.Shared.DTO
{
    public sealed class NavStepDto
    {
        public string Instruction { get; set; } = "";
        public LatLngDto StepLocation { get; set; } = new();
    }
}
