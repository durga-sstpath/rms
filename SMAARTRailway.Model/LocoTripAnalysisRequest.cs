using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SMAARTRailway.Model
{
    public class LocoTripAnalysisRequest
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();

        public LocoTripHeader TripHeader { get; set; }
        public LocoPilot LocoPilot { get; set; }
        public LocoPilot AsstLocoPilot { get; set; }
        public Loco Loco { get; set; }

        public Train Train { get; set; }
        public Section Section { get; set; }
    }

    public class LocoTripAnalysis
    {
        public int Id { get; set; }
        public Guid TripAnalysisRequestId { get; set; }

        public DateTime TripDate { get; set; }
        public DateTime AnalysisDate { get; set; }
        public string CheckedBy { get; set; }

        public string LpCrewId { get; set; }
        public string LpFirstName { get; set; }
        public string LpLastName { get; set; }
        public string LpDesignation { get; set; }
        public string LpHeadQuarters { get; set; }

        public string AlpCrewId { get; set; }
        public string AlpFirstName { get; set; }
        public string AlpLastName { get; set; }
        public string AlpDesignation { get; set; }
        public string AlpHeadQuarters { get; set; }

        public string LocoNo { get; set; }
        public string LocoHeadQuarters { get; set; }
        public string LocoType { get; set; }
        public string LocoSPM { get; set; }

        public double MaximumSpeed_KMPH { get; set; }
    }
}
