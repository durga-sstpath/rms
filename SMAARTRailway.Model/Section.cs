namespace SMAARTRailway.Model
{
    public class Section
    {
        public string Id { get; set; }
        public string StationFrom { get; set; }
        public double FromKMNo { get; set; }

        public string StationTo { get; set; }
        public double ToKMNo { get; set; }
        public string SectionName { get; set; }

        public string Direction { get; set; }
        /// <summary>
        /// Train's Maximum Permissible Speed
        /// </summary>
        public double TrainMPS { get; set; }
        /*
        public string Division { get; set; }
        public string Zone { get; set; }
        public string State { get; set; }

        public double Gradient { get; set; }

        public string Curve { get; set; }

        public double CurveRadius { get; set; }

        public double SectionLength => ToKMNo - KMNo;

        public double PermissibleSpeed { get; set; }
        public string TrackType { get; set; }

        public string TrackCondition { get; set; }

        public string Remarks { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public string CreatedBy { get; set; } = "System";
        public DateTime ModifiedAt { get; set; } = DateTime.Now;
        public string ModifiedBy { get; set; } = "System";

        public List<SectionSpeedLimit> SpeedLimits { get; set; } = new List<SectionSpeedLimit>();
        */
    }

}
