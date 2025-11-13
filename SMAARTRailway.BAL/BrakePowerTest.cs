
namespace SMAARTRailway.BAL
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    public class SpeedLog
    {
        public double DistanceKm { get; set; }
        public double SpeedKmph { get; set; }
        public DateTime? Timestamp { get; set; } // optional (if available)
    }

    public class BPTResult
    {
        public bool? IsBPTperformed { get; set; } = null;
        public bool Passed { get; set; } = false;
        public TimeOnly? BrakingStartTime { get; set; } = null;
        public TimeOnly? BrakingEndTime { get; set; } = null;
        public double BrakingStartSpeedKmph { get; set; } = 0;
        public double BrakingEndSpeedKmph { get; set; } = 0;
        public double? BrakingDurationSec { get; set; }
        public double? StopDistanceKm { get; set; }
        public double? BrakingDistanceKm { get; set; }
    }

    public class BrakePowerTest
    {
        public static BPTResult GetBrakePowerTestResult(List<(TimeOnly GPStime, double speed)> speeds, double reachMaxSpeedTo = 60, double reduceSpeedTo = 30, double thresholdSpeed = 5)
        {
            var result = new BPTResult { Passed = false, IsBPTperformed = false };
            if (speeds?.Count < 2) return result;

            double bptMaxSpeed = 0;
            TimeOnly? bptMaxSpeedReachedTime = null;
            // Find the first point where speed >= reachMaxSpeedTo
            for (int i = 0, msB = 0; i < speeds.Count; i++)
            {
                if (speeds[i].speed >= reachMaxSpeedTo && bptMaxSpeed <= speeds[i].speed)
                {
                    bptMaxSpeed = speeds[i].speed;
                    bptMaxSpeedReachedTime = speeds[i].GPStime;
                    continue;
                }
                else if (bptMaxSpeed >= speeds[i].speed)
                {
                    msB++;
                    if (msB > 5)
                        break;
                }
            }

            if (bptMaxSpeed > 0 && bptMaxSpeed >= reachMaxSpeedTo)
            {
                double bptMinSpeed = 0;
                TimeOnly? bptMinSpeedReachedTime = null;
                // Now find the point where speed <= reduceSpeedTo after reaching max speed
                TimeOnly brakePowerTestInterval = bptMaxSpeedReachedTime.Value.AddMinutes(1);
                var reducingSpeeds = speeds.Where(s => s.GPStime > bptMaxSpeedReachedTime && s.GPStime <= brakePowerTestInterval).ToList();
                double minSpeed = reducingSpeeds.Min(s => s.speed);
                if(minSpeed > 0)
                {
                    double thresholdStart = reduceSpeedTo - thresholdSpeed;
                    double thresholdEnd = reduceSpeedTo + reduceSpeedTo;
                    if(minSpeed >= thresholdStart && minSpeed <= thresholdEnd)
                    {
                        var minSpeedLog = reducingSpeeds.FirstOrDefault(g => g.speed == minSpeed);
                        result = new BPTResult
                        {
                            IsBPTperformed = true,
                            Passed = true,
                            BrakingStartTime = bptMaxSpeedReachedTime,
                            BrakingStartSpeedKmph = bptMaxSpeed,
                            BrakingEndTime = minSpeedLog.GPStime,
                            BrakingEndSpeedKmph = minSpeedLog.speed,
                            BrakingDurationSec = (minSpeedLog.GPStime - bptMaxSpeedReachedTime)?.TotalSeconds
                        };
                        return result;
                    }
                }

                double prevSpeed = 0;
                double currentSpeed = 0;
                for (int i = 1; i < reducingSpeeds.Count; i++)
                {
                    prevSpeed = reducingSpeeds[i - 1].speed;
                    currentSpeed = reducingSpeeds[i].speed;
                    if (currentSpeed < prevSpeed)
                    {
                        continue;
                    }
                    else
                    {
                        if (currentSpeed >= prevSpeed)
                        {
                            // Speed increased, break the loop
                            bptMinSpeed = reducingSpeeds[i - 1].speed;
                            bptMinSpeedReachedTime = reducingSpeeds[i - 1].GPStime;

                            result = new BPTResult
                            {
                                IsBPTperformed = true,
                                Passed = true,
                                BrakingStartSpeedKmph = bptMaxSpeed,
                                BrakingStartTime = bptMaxSpeedReachedTime,
                                BrakingEndSpeedKmph = bptMinSpeed,
                                BrakingEndTime = bptMinSpeedReachedTime,
                            };
                            result.BrakingDurationSec = (bptMinSpeedReachedTime - bptMaxSpeedReachedTime)?.TotalSeconds;

                            return result;
                        }
                    }
                    if (reducingSpeeds[i].speed <= reduceSpeedTo)
                    {
                        bptMinSpeed = reducingSpeeds[i].speed;
                        bptMinSpeedReachedTime = reducingSpeeds[i].GPStime;
                        continue;
                    }
                    else if (bptMinSpeed <= reducingSpeeds[i].speed)
                    {
                        result = new BPTResult
                        {
                            IsBPTperformed = true,
                            Passed = true,
                            BrakingStartTime = bptMaxSpeedReachedTime,
                            BrakingEndTime = bptMinSpeedReachedTime,
                            BrakingStartSpeedKmph = bptMaxSpeed,
                            BrakingEndSpeedKmph = bptMinSpeed,
                        };
                        result.BrakingDurationSec = (bptMinSpeedReachedTime - bptMaxSpeedReachedTime)?.TotalSeconds;

                        return result;
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// Evaluates Brake Power Test (BPT) within a given distance range.
        /// </summary>
        /// <param name="logs">Ordered speed logs (by distance or time)</param>
        /// <param name="startKm">Start distance of BPT section (km)</param>
        /// <param name="endKm">End distance of BPT section (km)</param>
        /// <param name="thresholdSpeed">Speed threshold (km/h) to consider as stop</param>
        /// <returns>BPTResult with details</returns>
        public static BPTResult CheckBPT(List<SpeedLog> logs, double startKm, double endKm, double thresholdSpeed = 5)
        {
            var result = new BPTResult { Passed = false, IsBPTperformed = false };

            // Filter logs within the BPT range
            var bptLogs = logs
                .Where(l => l.DistanceKm >= startKm && l.DistanceKm <= endKm)
                .OrderBy(l => l.DistanceKm)
                .ToList();

            if (!bptLogs.Any())
                return result; // No data

            // Find the first point where speed <= threshold
            var stopLog = bptLogs.FirstOrDefault(l => l.SpeedKmph <= thresholdSpeed);

            if (stopLog != null)
            {
                result.Passed = true;
                result.IsBPTperformed = true;
                result.StopDistanceKm = stopLog.DistanceKm;
                result.BrakingDistanceKm = stopLog.DistanceKm - startKm;

                // If timestamps exist, calculate duration
                var startLog = bptLogs.First();
                if (startLog.Timestamp.HasValue && stopLog.Timestamp.HasValue)
                {
                    result.BrakingDurationSec = (stopLog.Timestamp.Value - startLog.Timestamp.Value).TotalSeconds;
                }
            }

            return result;
        }
    }
}
