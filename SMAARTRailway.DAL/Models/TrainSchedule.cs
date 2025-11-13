namespace SMAARTRailway.DAL.Models
{
    public class TrainSchedule
    {
        public string TrainNo { get; set; }
        public string LocoNo { get; set; }
        public TimeSpan DepartureTime { get; set; }
        public TimeSpan ArrivalTime { get; set; }
    }

    public class TrainJourneyPair
    {
        public string TrainNo { get; set; }
        public string LocoNo { get; set; }
        public DateTime JourneyDate { get; set; }
        public int PairNumber { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan StopTime { get; set; }
        public double Avg_Speed_KMPH { get; set; }
        public string Status { get; set; }
    }
}
