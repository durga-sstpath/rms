namespace SMAARTRailway.Model
{
    public class LocoPilot
    {
        public long Id { get; set; }
        public string CrewId { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string Designation { get; set; }
        public string HeadQuarters { get; set; }
        public string? CliId { get; set; }
        public string? CliName { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
