namespace SMAARTRailway.Model
{
    public class LocoTripHeader
    {
        public DateTime TripDate { get; set; }
        public DateTime AnalysisDate { get; set; } = DateTime.Now;
        public string CheckedBy { get; set; }
    }
}
