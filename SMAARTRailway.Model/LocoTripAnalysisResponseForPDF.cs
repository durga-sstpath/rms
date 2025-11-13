namespace SMAARTRailway.Model
{
    using System;
    using System.Collections.Generic;

    public class TripLocoPilots
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public DateTime TripDate { get; set; }
        public DateTime AnalysisDate { get; set; } = DateTime.Now;
        public string CheckedBy { get; set; }
        public string LPCrewId { get; set; }
        public string LPFirstName { get; set; }
        public string LPLastName { get; set; }
        public string LPDesignation { get; set; }
        public string LPHeadQuarters { get; set; }
        public string? LPCliName { get; set; }

        public string ALPCrewId { get; set; }
        public string ALPFirstName { get; set; }
        public string ALPLastName { get; set; }
        public string ALPDesignation { get; set; }
        public string ALPHeadQuarters { get; set; }
        public string? ALPCliName { get; set; }

        public string LocoNo { get; set; }
        public string LocoType { get; set; }
        public string SPM { get; set; }
        public string HeadQuarters { get; set; }

        public string TrainNo { get; set; }
        public string Departure { get; set; }
        public string Arrival { get; set; }
        public DateTime DepartureTime { get; set; }
        public DateTime ArrivalTime { get; set; }
        public string Service { get; set; } // Goods or Coaching
        public string LoadOrEmpty { get; set; }
        public double Load { get; set; }
        public int NoOfCoaches { get; set; }
        public double TrainLength { get; set; }
        public string StationFrom { get; set; }
        public double FromKMNo { get; set; }
        public string StationTo { get; set; }
        public double ToKMNo { get; set; }
        public string SectionName { get; set; }
        public string Direction { get; set; } // UP or DOWN
        public double TrainMPS { get; set; } // Train's Maximum Permissible Speed
    }

    public class TripAnalysisResult
    {
        public TripLocoPilots Header { get; set; } = new TripLocoPilots();
        public string AnalysisRequestId { get; set; }
        public double TotalDistance { get; set; }
        public TimeSpan TotalTime { get; set; }
        public string SectionalDetention { get; set; }
        public TimeSpan RunningTime { get; set; }
        public double DynamicSpeed { get; set; }
        public double AverageSpeed { get; set; }
        public int NoOfStops { get; set; }
        // Brake Feel Test (BFT) Details
        public double BFTstartSpeed { get; set; }
        public double BFTendSpeed { get; set; }
        public TimeOnly BFTstartTime { get; set; }
        public TimeOnly BFTendTime { get; set; }

        // Brake Power Test (BPT) Details
        public double BPTstartSpeed { get; set; }
        public double BPTendSpeed { get; set; }
        public TimeOnly BPTstartTime { get; set; }
        public TimeOnly BPTendTime { get; set; }
        public bool IsOverSpeed { get; set; } = false;
        public int RapidBrakingCount { get; set; } = 0;
        public double MaxMPSspeed { get; set; } = 0;
        public double MPSDistance { get; set; } = 0;
        public double MPSPercent { get; set; } = 0;
        public bool SpeedFollowedAtHome { get; set; } = true;
        public bool PoorRunning { get; set; } = false;
        public double EnergyConsumption { get; set; } = 0; // in KWH or Litres
        public string SEC { get; set; } = string.Empty;

        public TripAnalysisRemarks Remarks { get; set; } = new TripAnalysisRemarks();

        public List<SpeedGroup> SpeedGroups { get; set; } = [];
        public List<TemporarySpeedRestriction> TemporarySpeedRestrictions { get; set; } = [];

        public List<DistanceBinResult> DistanceVsSpeedList { get; set; } = [];
        public List<DistanceBinResult> TimeVsSpeedList { get; set; } = [];

        public List<TrainSpeedBeforeStoppage> ControllingOfTrainBeforeStoppages { get; set; } = [];
    }

    public class TrainSpeedBeforeStoppage
    {
        public int SLNo { get; set; }
        public string StationName { get; set; }
        public double SPMCumulativeDistance { get; set; }
        public string StoppedAtSignal { get; set; }
        public TimeOnly StoppedTime { get; set; } //TODO: Check with Ravi Gaaru
        public double StoppingKM { get; set; }
        public double SpeedAt10Mtrs { get; set; }
        public double SpeedAt150Mtrs { get; set; }
        public double SpeedAt350Mtrs { get; set; }
        public double SpeedAt500Mtrs { get; set; }
        public double SpeedAt650Mtrs { get; set; }
        public double SpeedAt1000Mtrs { get; set; }
        public string RapidBrakingAt500Mtrs { get; set; } // TODO: Check with Ravi Gaaru
        public string BrakingAtHomeSignal { get; set; } // TODO: Check with Ravi Gaaru
    }



    public class StopApproach
    {
        public TimeOnly StopTime { get; set; }
        public double StopDistanceM { get; set; }
        public double SpeedBeforeStop { get; set; }
    }

    public class TripAnalysisRemarks
    {
        public bool ExcessSpeed { get; set; } = false;
        public bool PoorRunning { get; set; } = false;
        public bool RapidBraking { get; set; } = false;
        public bool SpeedFollowedAtHome { get; set; } = true;
        public bool BFTDone { get; set; } = false;
        public bool BPTDone { get; set; } = false;
        public int SRFollowed { get; set; }
        public int SRNotFollowed { get; set; }
        public double CoastDistance { get; set; } = 0;
    }
    #region Speed Groups
    public class SpeedGroup
    {
        public int SlNo { get; set; }
        public string SpeedRange { get; set; }
        public double DistanceInKm { get; set; }
        public double DistanceInPercent { get; set; }
        public double EnergyConsumptionInKWH { get; set; }
        /// <summary>
        /// KWH%
        /// </summary>
        public double EnergyConsumptionInPercent { get; set; }
        public TimeSpan RangeTime { get; set; }
        public double RangeTimeInPercent { get; set; }
    }

    public class SpeedRangeResult
    {
        public string RangeLabel { get; set; } = "";
        public double TotalTimeSec { get; set; }  // seconds spent
        public double TotalDistanceKm { get; set; } // estimated distance
    }

    public class SpeedRangeCalculator
    {
        public static List<SpeedRangeResult> CalculateRanges(List<(TimeOnly GPStime, double speed, double? distance)> speeds, List<(int min, int max)> ranges)
        {
            var results = ranges.Select(r => new SpeedRangeResult
            {
                RangeLabel = $"{r.min}-{(r.max == int.MaxValue ? "Max" : r.max.ToString())} KMPH",
                TotalTimeSec = 0,
                TotalDistanceKm = 0
            }).ToList();

            for (int i = 0; i < speeds.Count; i++)
            {
                var curr = speeds[i];
                // Determine which range this interval falls into (based on avgSpeed)
                var rangeIndex = ranges.FindIndex(r => curr.speed >= r.min && curr.speed <= r.max);

                if (rangeIndex >= 0)
                {
                    results[rangeIndex].TotalTimeSec += 1;
                    results[rangeIndex].TotalDistanceKm += curr.distance ?? 0;
                }
            }

            return results;
        }
    }
    #endregion

    #region Distance Charts

    public class DistanceBinResult
    {
        public int Bin { get; set; }
        public double AvgSpeed { get; set; }
        public double MinSpeed { get; set; }
        public double MaxSpeed { get; set; }
        public double DistanceCovered { get; set; }
        public string JourneyTime { get; set; }
        public string StationName { get; set; }
    }

    #endregion

    public class TemporarySpeedRestriction
    {
        public int SLNo { set; get; }
        public string SRDescription { set; get; }
        public double SRFromKM { set; get; }
        public double SRToKM { set; get; }
        public string SRType { set; get; } // Temporary / Permanent
        public double SRDistance { set; get; }
        public double SREntrySpeed { set; get; }
        public double SRExitSpeed { set; get; }
        public double SRAvgSpeedByLPinKMPH { set; get; }
        public double DSCFromSPD { set; get; }
        public TimeSpan DSCTimeTaken { set; get; }
        public double ASCFromSPD { set; get; }
        public TimeSpan ASCTimeTaken { set; get; }
        public TimeSpan CDSpotTime { set; get; }
        public TimeSpan TotalSRTimeInSec { set; get; }
        public bool SRFollowed { set; get; } // Yes / No
    }

    public class TrainRunningDetails
    {
        public int SLNo { get; set; }
        public string Station { get; set; }
        public double KMNo { get; set; }
        public double InterSectionalDistance { get; set; }
        public TimeSpan Time { get; set; }
        public TimeSpan ActualTimeTaken { get; set; }
        public string WTTTimingsFor130 { get; set; } // TODO: Check with Ravi Gaaru
    }

    public class TrainSpeedReducedWhilePassingSignal
    {
        public int SLNo { get; set; }
        public double SigKmNo { get; set; }
        public string SigName { get; set; }
        public DateTime SigPassedTime { get; set; }
        public bool ControlledFromHigherSpeed { get; set; } // Yes / No
        public double SigPassedSpeed { get; set; }
        public bool TrainSpeedControlledOnPassingSignals { get; set; } // Yes / No
    }

    #region Classes For GRAPH
    public class SpeedRangesVsDistancePercent
    {
        public string SpeedRange { get; set; }
        public double DistancePercent { get; set; }
    }

    public class EnergyConsumptionVsSpeedRanges
    {
        public string SpeedRange { get; set; }
        public double EnergyConsumptionInKWH { get; set; }
    }

    public class SpeedAtCautionAspectAndPFEntrance
    {
        public double DistanceFromStoppedAtSignalInKM { get; set; }
        public double SpeedInKMPH { get; set; }
    }

    public class SpeedometerChart
    {
        public double DistanceInKM { get; set; }
        public double SpeedInKMPH { get; set; }
    }

    #endregion

    /* 
        ------ Graphs ------

        1) SPEED RANGES vs DISTANCE% (Pie Chart) : taking from the speed groups of train run with distances and time table

        2) Energy Consumption vs Speed Ranges : taking from the speed groups of train run with distances and time table in the x-axis we taking speed ranges and in y-axis we taking the energy kwh

        3) speed at caution aspect & pf entran : in this graph the x-axis we taking from the stopped @ signal from the controlling of train before stoppage table and y-axis is speed ranges

        4) speedo meter chart (distance vs speed) : in y-axis we taking the speed range in the x-axis we taking the total distance from the result table.
    */
}
