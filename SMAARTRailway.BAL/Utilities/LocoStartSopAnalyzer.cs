
namespace GPSdataReader.Utilities
{
    using Microsoft.VisualBasic;
    using SMAARTRailway.Model;
    using System;
    using System.Collections.Generic;
    using System.Linq;

    public class LocoStartSopAnalyzer
    {
        public class StopInfo
        {
            public TimeOnly StoppedAt { get; set; }
            public TimeOnly StoppedUntil { get; set; }
            public double TotalStopDurationInSeconds { get; set; }
            public double StoppingKM { get; set; }
            public string StationName { get; set; }
        }

        public enum TrainState
        {
            Moving,
            Stopped
        }

        public static List<StopInfo> GetStopPeriods(List<GPSrecord> records, int haltThresholdMinutes = 5)
        {
            var stopPeriods = new List<StopInfo>();

            if (records == null || records.Count == 0)
                return stopPeriods;

            TrainState currentState = TrainState.Moving;
            TimeOnly stoppedAt = TimeOnly.MinValue;

            foreach (var record in records)
            {
                double currentSpeed = record.Speed;

                switch (currentState)
                {
                    case TrainState.Moving:
                        if (currentSpeed == 0)
                        {
                            // Transition: Moving → Stopped
                            stoppedAt = record.GPSTime;
                            currentState = TrainState.Stopped;
                        }
                        break;

                    case TrainState.Stopped:
                        if (currentSpeed > 0)
                        {
                            // Transition: Stopped → Moving
                            var stoppedUntil = record.GPSTime;

                            double duration = stoppedUntil.ToTimeSpan().TotalSeconds - stoppedAt.ToTimeSpan().TotalSeconds;
                            if (duration < 0) duration += 24 * 60 * 60; // handle midnight rollover

                            stopPeriods.Add(new StopInfo
                            {
                                StoppedAt = stoppedAt,
                                StoppedUntil = stoppedUntil,
                                TotalStopDurationInSeconds = duration,
                                StationName = record.lastcurstationCode,
                            });

                            currentState = TrainState.Moving;
                        }
                        break;
                }
            }

            return stopPeriods;
        }

        public static List<StopInfo> GetStops(List<GPSrecord> records)
        {
            var stops = new List<StopInfo>();
            if (records == null || records.Count < 2)
            {
                return stops;
            }
            /*
            stops = GetStopPeriods(records);
            if(stops.Count > 0)
                return stops;
            */
            var stoppedAt = TimeOnly.MinValue;
            var stoppedUntil = TimeOnly.MinValue;
            var stoppingDistance = 0.0;
            string stationName = string.Empty;
            for (int i = 1; i < records.Count; i++)
            {
                double speedBefore = records[i - 1].Speed;
                double distanceBefore = records[i - 1].distFromPrevLatLng ?? 0;
                double currentSpeed = records[i].Speed;
                double currentDistance = records[i].distFromPrevLatLng ?? 0;
                if (speedBefore == 0 && distanceBefore == 0)
                {
                    if (currentSpeed == 0 && stoppedAt == TimeOnly.MinValue && currentDistance == 0)
                    {
                        stoppedAt = records[i - 1].GPSTime;
                        stoppingDistance = records[i - 1].CumulativeDistance ?? 0;
                        stationName = records[i - 1].lastcurstationCode;
                    }
                    else if (currentSpeed > 0 && stoppedAt != TimeOnly.MinValue && stoppedUntil == TimeOnly.MinValue)
                    {
                        stoppedUntil = records[i - 1].GPSTime;
                        stationName = records[i - 1].lastcurstationCode;
                    }
                    else if (currentSpeed > 0 && stoppedAt != TimeOnly.MinValue && stoppedUntil == TimeOnly.MinValue && speedBefore == 0)
                    {
                        stoppedUntil = records[i - 1].GPSTime;
                        stationName = records[i - 1].lastcurstationCode;
                    }
                }
                else if (currentSpeed == 0 && i + 1 == records.Count)
                {
                    /* Consider last record as a stop as per Ravi. */
                    stops.Add(new StopInfo { StationName = records[i - 1].lastcurstationCode, StoppingKM = records[i - 1].CumulativeDistance ?? 0, StoppedAt = records[i].GPSTime, StoppedUntil = records[i].GPSTime, TotalStopDurationInSeconds = 0 });
                }
                if (stoppedAt != TimeOnly.MinValue && stoppedUntil != TimeOnly.MinValue)
                {
                    stops.Add(new StopInfo { StationName = stationName, StoppingKM = stoppingDistance, StoppedAt = stoppedAt, StoppedUntil = stoppedUntil, TotalStopDurationInSeconds = (stoppedUntil - stoppedAt).TotalSeconds });
                    stoppedAt = TimeOnly.MinValue;
                    stoppedUntil = TimeOnly.MinValue;
                    stoppingDistance = 0.0;
                }
            }

            return stops;
        }

        public static Tuple<double, double, List<StopInfo>> GetTotalJourneyTimeInMinutes(List<GPSrecord> records)
        {
            if (records == null || records.Count < 2)
            {
                return new Tuple<double, double, List<StopInfo>>(0, 0, []);
            }
            double stopDurationInSeconds = 0.0;
            double journeyDuration = 0.0;
            var stoppages = GetStops(records);
            if (stoppages.Count > 0)
            {
                stopDurationInSeconds = stoppages.Sum(s => s.TotalStopDurationInSeconds);
            }
            var firstRecord = records.First();
            var lastRecord = records.Last();
            if (firstRecord.LoggingTime.Date.Equals(lastRecord.LoggingTime.Date))
                return new Tuple<double, double, List<StopInfo>>((lastRecord.GPSTime - firstRecord.GPSTime).TotalMinutes, stopDurationInSeconds, stoppages);
            else if (lastRecord.LoggingTime.Date > firstRecord.LoggingTime.Date)
            {
                int daysDifference = (lastRecord.LoggingTime.Date - firstRecord.LoggingTime.Date).Days;
                if (daysDifference == 0)
                    journeyDuration = GetTimeCrossingMidnightInMinutes(firstRecord.GPSTime, lastRecord.GPSTime);
                else
                {
                    double totalMinutes = 0.0;
                    for (int i = 0; i < daysDifference; i++)
                    {
                        if (i == 0)
                            lastRecord = records.Where(r => r.LoggingTime.Date == firstRecord.LoggingTime.Date).Last();
                        else
                        {
                            firstRecord = records.Where(r => r.LoggingTime.Date == lastRecord.LoggingTime.Date.AddDays(1)).First();
                            lastRecord = records.Where(r => r.LoggingTime.Date == firstRecord.LoggingTime.Date).Last();
                        }

                        totalMinutes += GetTimeCrossingMidnightInMinutes(firstRecord.GPSTime, lastRecord.GPSTime);
                    }
                    journeyDuration = totalMinutes;
                }
            }

            return new Tuple<double, double, List<StopInfo>>(journeyDuration, stopDurationInSeconds, stoppages);
        }

        public static double GetTimeCrossingMidnightInMinutes(TimeOnly startTime, TimeOnly endTime)
        {
            double totalMinutes = 0.0;
            TimeSpan difference = endTime - startTime; // This will be negative
            // To get a positive duration for a time crossing midnight:
            if (difference.TotalMinutes < 0)
            {
                totalMinutes = (TimeSpan.FromDays(1) + difference).TotalMinutes;
            }
            else
            {
                totalMinutes = difference.TotalMinutes;
            }
            return totalMinutes;
        }

        public static List<TrainSpeedBeforeStoppage> GetStopageControllingData(List<StopInfo> stoppages, List<GPSrecord> data)
        {
            if (stoppages == null || stoppages.Count == 0)
                return [];
            List<TrainSpeedBeforeStoppage> result = [];
            int index = 1;
            foreach (var item in stoppages)
            {
                TrainSpeedBeforeStoppage speedB4stoppage = new()
                {
                    SLNo = index++,
                    StoppedTime = item.StoppedAt,
                    StoppingKM = 0,
                    SPMCumulativeDistance = item.StoppingKM,
                    StationName = item.StationName
                };
                var stopAnalysis = AnalyzeStops(item, data);
                if (stopAnalysis != null)
                {
                    foreach (var approach in stopAnalysis)
                    {
                        switch (approach.StopDistanceM)
                        {
                            case 10:
                                speedB4stoppage.SpeedAt10Mtrs = approach.SpeedBeforeStop;
                                break;
                            case 150:
                                speedB4stoppage.SpeedAt150Mtrs = approach.SpeedBeforeStop;
                                break;
                            case 350:
                                speedB4stoppage.SpeedAt350Mtrs = approach.SpeedBeforeStop;
                                break;
                            case 500:
                                speedB4stoppage.SpeedAt500Mtrs = approach.SpeedBeforeStop;
                                break;
                            case 650:
                                speedB4stoppage.SpeedAt650Mtrs = approach.SpeedBeforeStop;
                                break;
                            case 1000:
                                speedB4stoppage.SpeedAt1000Mtrs = approach.SpeedBeforeStop;
                                break;
                        }
                    }
                }
                result.Add(speedB4stoppage);
            }

            return result;
        }

        public static List<StopApproach> AnalyzeStops(StopInfo stopInfo, List<GPSrecord> journey)
        {
            var result = new List<StopApproach>();
            var distancesToCheck = new[] { 1000, 650, 500, 350, 150, 10 };

            foreach (var controllingDistance in distancesToCheck)
            {
                var records = journey.Where(j => j.CumulativeDistance >= (stopInfo.StoppingKM - controllingDistance)
                    && j.CumulativeDistance <= stopInfo.StoppingKM
                    && j.GPSTime <= stopInfo.StoppedAt).ToList();
                if (records == null || records.Count == 0)
                    result.Add(new StopApproach { StopDistanceM = controllingDistance, StopTime = stopInfo.StoppedAt });
                else
                {
                    var nearest = records.OrderBy(r => Math.Abs((r.CumulativeDistance ?? 0) - (stopInfo.StoppingKM - controllingDistance))).FirstOrDefault();
                    if (nearest != null)
                    {
                        result.Add(new StopApproach
                        {
                            StopDistanceM = controllingDistance,
                            StopTime = nearest.GPSTime,
                            SpeedBeforeStop = nearest.Speed
                        });
                    }
                }
            }
            if (result.Count > 0 && result.Count == distancesToCheck.Length)
                return result;

            return result;
        }
    }
}
