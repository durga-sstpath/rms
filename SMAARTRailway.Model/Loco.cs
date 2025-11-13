namespace SMAARTRailway.Model
{
    public class Loco
    {
        public string LocoNo { get; set; }
        public string HeadQuarters { get; set; }
        public string LocoType { get; set; }

        /// <summary>
        /// Speedo Meter (Manufactured by)
        /// </summary>
        public string SPM { get; set; }

        public double MaximumSpeed_KMPH { get; set; }
    }

}
