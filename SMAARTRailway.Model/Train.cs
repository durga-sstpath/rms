namespace SMAARTRailway.Model
{
    public class Train
    {
        public string TrainNo { get; set; }
        public string Departure { get; set; }
        public string Arrival { get; set; }
        //public string TrainType { get; set; }

        /// <summary>
        /// Is VEH mean no. of vehicles (wagons + coaches)
        /// </summary>
        public string VEH { get; set; }
        public string Length { get; set; }

        /// <summary>
        /// Goods or Passenger
        /// </summary>
        public string Service { get; set; }

        /// <summary>
        /// Load or Empty
        /// </summary>
        public string LoadOrEmpty { get; set; }

        /// <summary>
        /// Load in Tonnes
        /// </summary>
        public double Load { get; set; }
    }

}
