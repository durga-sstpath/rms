
namespace SMAARTRailway.BAL
{
    using GPSdataReader.Utilities;
    using SMAARTRailway.Model;
    using System;
    using System.Collections.Generic;
    using System.Linq;

    public class AnalyzeSPM
    {
        private readonly string _SPMFilePath = null;
        // private readonly List<string> _masterFiles = null;
        private List<GPSrecord> GPSrecords { get; set; }

        #region [ Private Members ]


        private List<GPSrecord> GetGPSrecordsFromSPMfile(string spmFilePath, TimeOnly extractFrom, TimeOnly extractUpto)
        {
            if (string.IsNullOrWhiteSpace(spmFilePath))
            {
                throw new ArgumentNullException("SPM file path is null or empty.");
            }
            var records = CsvFileHelper.GetDataFromCSV(spmFilePath);
            if (records == null || records.Count == 0)
            {
                throw new Exception("No records found in the SPM file.");
            }
            var data = records.FindAll(r => r.GPSTime >= extractFrom && r.GPSTime <= extractUpto);
            if (data == null || data.Count == 0)
            {
                throw new Exception("No valid GPS records found in the SPM file.");
            }
            // calculate cumulative distance
            double distnace = 0;
            data.ForEach(d => d.CumulativeDistance = (distnace += d.distFromPrevLatLng ?? 0));

            return data;
        }

        #endregion

        /// <summary>
        /// 
        /// </summary>
        /// <param name="spmFilePath"></param>
        /// <param name="masterFiles"></param>
        public AnalyzeSPM(string spmFilePath, List<string> masterFiles)
        {
            _SPMFilePath = spmFilePath;
            //_masterFiles = masterFiles;
        }

        public TripAnalysisResult ProcessAndAnalyze(TimeOnly from, TimeOnly upto)
        {
            if (string.IsNullOrWhiteSpace(_SPMFilePath))
            {
                throw new ArgumentNullException("SPM file path is null or empty.");
            }

            GPSrecords = GetGPSrecordsFromSPMfile(_SPMFilePath, from, upto);

            if (GPSrecords.Count < 2)
            {
                throw new Exception("Not enough valid GPS records found in the SPM file for analysis.");
            }
            else
            {
                var maxSpeed = GPSrecords.Max(g => g.Speed);
                var maxDistanceTrainTravelsInOneSecond = (maxSpeed * 1000) / 3600;
                GPSrecords = CorrectDistancesInGPSdata(GPSrecords, maxDistanceTrainTravelsInOneSecond);
            }

            var result = new TripAnalysisResult();
            /* */
            var journeyTimeResult = LocoStartSopAnalyzer.GetTotalJourneyTimeInMinutes(GPSrecords);
            var journeyDuration = journeyTimeResult.Item1;
            var stopDurationInSeconds = TimeSpan.FromSeconds(journeyTimeResult.Item2);

            var stoppages = journeyTimeResult.Item3;
            result.NoOfStops = stoppages?.Count ?? 0;

            int hours = (int)journeyDuration / 60;
            int minutes = (int)journeyDuration % 60;
            int days = (hours < 24) ? 0 : (int)journeyDuration / (60 * 24);
            TimeSpan journeyTs = TimeSpan.FromMinutes(journeyDuration);

            result.TotalTime = TimeSpan.FromMinutes(journeyDuration) + stopDurationInSeconds;
            result.RunningTime = new TimeSpan(days, hours, minutes, journeyTs.Seconds);

            BFTResult bftResult = BrakeFeelTest.GetBrakeFeelTestResult(GPSrecords.Where(g => g.Speed >= 0).Select(g => (g.GPSTime, g.Speed)).ToList());
            if (bftResult.IsBFTconducted == true)
            {
                result.BFTstartSpeed = bftResult.BrakingStartSpeed;
                result.BFTendSpeed = bftResult.BrakingEndSpeed;
                result.BFTstartTime = bftResult.StartTime;
                result.BFTendTime = bftResult.StopTime;
                result.Remarks = new TripAnalysisRemarks
                {
                    BFTDone = true,
                };
            }
            else
            {
                result.BFTstartSpeed = 0;
                result.BFTendSpeed = 0;
                result.Remarks = new TripAnalysisRemarks
                {
                    BFTDone = false,
                };
            }

            var bptResults = BrakePowerTest.GetBrakePowerTestResult(
                GPSrecords.Where(g => g.Speed >= 0).Select(g => (g.GPSTime, g.Speed)).ToList(),
                reachMaxSpeedTo: 60, // Speed to reach to start BPT
                reduceSpeedTo: 30,   // Speed to reduce to end BPT
                thresholdSpeed: 5    // Threshold speed to consider for BPT
            );

            if (bptResults.IsBPTperformed == true)
            {
                result.BPTstartSpeed = bptResults.BrakingStartSpeedKmph;
                result.BPTendSpeed = bptResults.BrakingEndSpeedKmph;
                result.BPTstartTime = bptResults.BrakingStartTime.Value;
                result.BPTendTime = bptResults.BrakingEndTime.Value;
                result.Remarks.BPTDone = true;
            }
            else
            {
                result.BPTstartSpeed = 0;
                result.BPTendSpeed = 0;
            }

            decimal totalDistanceMeters = GpsDistance.CalculatePathDistance(GPSrecords, true);
            decimal totalDistanceKm = totalDistanceMeters / 1000;

            result.TotalDistance = (double)Math.Round(totalDistanceKm, 2);

            const double OverSpeedLimit = 130; // SPEED LIMIT in kmph
            int suddenBrakes = 0;

            for (int i = 1; i < GPSrecords.Count; i++)
            {
                // Detect sudden braking (drop > 20 kmph in 2 sec)
                double speedDrop = GPSrecords[i - 1].Speed - GPSrecords[i].Speed;
                if (speedDrop > 20) suddenBrakes++;
            }
            var avgSpeed = TrainUtility.CalculateAverageSpeed(totalDistanceKm, TimeSpan.FromMinutes(journeyDuration));
            result.AverageSpeed = (double)Math.Round(avgSpeed, 2);
            result.MaxMPSspeed = GPSrecords.Max(g => g.Speed);
            result.RapidBrakingCount = suddenBrakes;
            result.IsOverSpeed = GPSrecords.Any(g => g.Speed > OverSpeedLimit);
            result.PoorRunning = avgSpeed < 30;

            /* Speed Groups calculations */
            result.SpeedGroups = [];
            var ranges = new List<(int, int)> { (0, 90), (91, 100), (101, 110), (111, 180) };
            var speedRanges = SpeedRangeCalculator.CalculateRanges(GPSrecords.Where(g => g.Speed >= 0).Select(g => (g.GPSTime, g.Speed, g.distFromPrevLatLng)).ToList(), ranges);
            if (speedRanges?.Count > 0)
            {
                for (int i = 0; i < speedRanges.Count; i++)
                {
                    var item = speedRanges[i];
                    result.SpeedGroups.Add(new SpeedGroup
                    {
                        SlNo = i + 1,
                        SpeedRange = item.RangeLabel,
                        DistanceInKm = Math.Round(item.TotalDistanceKm / 1000, 2),
                        RangeTime = item.TotalTimeSec > 0 ? TimeSpan.FromSeconds(item.TotalTimeSec) : TimeSpan.Zero,
                        DistanceInPercent = item.TotalDistanceKm > 0 ? Math.Round(((item.TotalDistanceKm / result.TotalDistance) / 1000) * 100, 2) : 0
                    });
                }
            }

            try
            {
                if (stoppages != null)
                    result.ControllingOfTrainBeforeStoppages = LocoStartSopAnalyzer.GetStopageControllingData(stoppages, GPSrecords);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
            }

            // Distance vs Speed
            // Compute cumulative distance and bin assignment
            List<DistanceBinResult> distancesByBin = GetDistanceBins();
            if (distancesByBin?.Count > 0)
            {
                var last = distancesByBin.Last();
                if (last.AvgSpeed > 0 && last.AvgSpeed < 11)
                {
                    var lastBin = new DistanceBinResult
                    {
                        Bin = last.Bin + 1,
                        AvgSpeed = 0
                    };
                    distancesByBin.Add(lastBin);
                }
                result.DistanceVsSpeedList = distancesByBin;
            }
            try
            {
                // Time vs Speed
                var speedByMinute = GetSpeedByMinute(GPSrecords);
                if (speedByMinute?.Count > 0)
                {
                    var last = speedByMinute.Last();
                    if (last.AvgSpeed > 0 && last.AvgSpeed < 11)
                    {
                        /* To plot last point to touch at zero axis in graph */
                        var newBin = new DistanceBinResult
                        {
                            AvgSpeed = 0,
                            Bin = last.Bin + 1,
                            JourneyTime = last.JourneyTime,
                            DistanceCovered = last.DistanceCovered
                        };
                        speedByMinute.Add(newBin);
                    }
                    result.TimeVsSpeedList = speedByMinute;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
            }

            return result;
        }

        private List<GPSrecord> CorrectDistancesInGPSdata(List<GPSrecord> gpsRecords, double maxDistanceTrainCanGoInOneSecond)
        {
            if (gpsRecords == null || gpsRecords.Count < 2)
            {
                return gpsRecords;
            }

            var cumulativeDistance = gpsRecords.Sum( g => g.CumulativeDistance)


            for (int i = 0; i < gpsRecords.Count; i++)
            {
                var distance = gpsRecords[i].distFromPrevLatLng ?? 0;
                if (distance > 0 && distance > maxDistanceTrainCanGoInOneSecond)
                {
                    double previous = -99, after = -99;
                    if (i-1 >= 0)
                    {
                        previous = gpsRecords[i - 1].distFromPrevLatLng ?? 0;
                    }
                    if(i + 1 < gpsRecords.Count)
                    {
                        after = gpsRecords[i + 1].distFromPrevLatLng ?? 0;
                    }
                    if(previous > 0 && after > 0)
                    {
                        gpsRecords[i].distFromPrevLatLng = (previous + after) / 2.0;
                        gpsRecords[i].DistanceAdjusted = "Y";
                    }
                    else if(previous > 0)
                    {
                        gpsRecords[i].distFromPrevLatLng = previous;
                        gpsRecords[i].DistanceAdjusted = "Y";
                    }
                    else if(after > 0)
                    {
                        gpsRecords[i].distFromPrevLatLng = after;
                        gpsRecords[i].DistanceAdjusted = "Y";
                    }
                    else
                    {
                        gpsRecords[i].distFromPrevLatLng = 0;
                    }
                }
            }

            if(gpsRecords.Any(g => g.DistanceAdjusted == "Y"))
            {
                // Recalculate cumulative distance
                double distnace = 0;
                gpsRecords.ForEach(d => d.CumulativeDistance = (distnace += d.distFromPrevLatLng ?? 0));
            }

            return gpsRecords;
        }

        private List<DistanceBinResult> GetDistanceBins()
        {
            double cumulative = 0;
            var distanceBins = new List<DistanceBinResult>();
            foreach (var g in GPSrecords)
            {
                cumulative += g.distFromPrevLatLng.HasValue ? (g.distFromPrevLatLng.Value / 1000.0) : 0;
                distanceBins.Add(new DistanceBinResult
                {
                    Bin = (int)(cumulative / 1.0), // 1 km bins
                    AvgSpeed = g.Speed,
                    MinSpeed = g.Speed,
                    MaxSpeed = g.Speed,
                    DistanceCovered = cumulative
                });
            }

            // Group by bins
            var distancesByBin = distanceBins
                .GroupBy(l => l.Bin)
                .Select(g => new DistanceBinResult
                {
                    Bin = g.Key,
                    AvgSpeed = Math.Round(g.Average(x => x.AvgSpeed), 2),
                    MinSpeed = g.Min(x => x.MinSpeed),
                    MaxSpeed = g.Max(x => x.MaxSpeed),
                    DistanceCovered = Math.Round(g.Max(x => x.DistanceCovered), 2)
                })
                .OrderBy(r => r.Bin)
                .ToList();
            return distancesByBin;
        }

        public static List<DistanceBinResult>? GetSpeedByMinute(List<GPSrecord> data)
        {
            try
            {
                var grouped = data
                    .GroupBy(d => GetTimeAsKey(d.GPSTime))
                    .Select((g, index) => new DistanceBinResult
                    {
                        Bin = index + 1,
                        JourneyTime = g.Key,
                        AvgSpeed = Math.Round(g.Average(x => x.Speed), 0),
                        //MinSpeed = g.Min(x => x.Speed),
                        //MaxSpeed = g.Max(x => x.Speed),
                        DistanceCovered = g.Sum(g => g.distFromPrevLatLng ?? 0)
                    })
                    .OrderBy(x => x.JourneyTime)
                    .ToList();

                return grouped;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                return null;
            }
        }

        private static string GetTimeAsKey(TimeOnly gPSTime)
        {
            return gPSTime.ToString("HH:mm");
        }
    }
}
