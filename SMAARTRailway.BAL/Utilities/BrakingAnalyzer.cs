namespace GPSdataReader.Utilities
{
    using System.Collections.Generic;
    using System.ComponentModel;
    using System;

    public enum BrakingEvent
    {
        None,
        /// <summary>
        /// Brake Feel Test
        /// </summary>
        [Description("BrakeFeelTest")]
        BFT,
        /// <summary>
        /// Brake Power Test
        /// </summary>
        [Description("BrakePowerTest")]
        BPT
    }

    public class BrakingAnalyzer
    {
        // Define the characteristics of each braking test as average deceleration thresholds
        private const double BFT_DECEL_THRESHOLD_MPS2 = 0.5; // Example: 0.5 m/s^2 deceleration
        private const double BPT_DECEL_THRESHOLD_MPS2 = 1.0; // Example: 1.0 m/s^2 deceleration

        // Define speed ranges (in m/s) where each test typically occurs
        private const double BFT_SPEED_RANGE_START_MPS = 0;
        private const double BFT_SPEED_RANGE_END_MPS = 5.5; // Approx 20 km/h
        private const double BPT_SPEED_RANGE_START_MPS = 11.0; // Approx 40 km/h
        private const double BPT_SPEED_RANGE_END_MPS = 20.0; // Approx 70 km/h

        /// <summary>
        /// Analyzes a series of speed measurements to identify BFT and BPT events.
        /// </summary>
        /// <param name="speedMeasurements">An array of speed values in m/s.</param>
        /// <param name="timeIntervalInSeconds">The time interval between each speed measurement, in seconds.</param>
        /// <returns>A list of detected braking events and their characteristics.</returns>
        public static List<(BrakingEvent EventType, double StartSpeed, double EndSpeed, double Deceleration)> AnalyzeBraking(
            double[] speedMeasurements, double timeIntervalInSeconds)
        {
            var events = new List<(BrakingEvent, double, double, double)>();
            if (speedMeasurements == null || speedMeasurements.Length < 2)
            {
                return events;
            }

            // Get first max speed
            var maxSpeed = speedMeasurements[0];
            for (int s = 1; s < speedMeasurements.Length; s++)
            {
                if (speedMeasurements[s] > maxSpeed)
                    maxSpeed = speedMeasurements[s];
            }

            for (int i = 0; i < speedMeasurements.Length - 1; i++)
            {
                double speedBefore = speedMeasurements[i];
                double speedAfter = speedMeasurements[i + 1];

                // Calculate instantaneous deceleration
                double deceleration = (speedBefore - speedAfter) / timeIntervalInSeconds;

                // Only consider points where deceleration is positive (slowing down)
                if (deceleration > 0)
                {
                    // Check for a Brake Feel Test (BFT)
                    if (speedBefore > BFT_SPEED_RANGE_START_MPS && speedBefore <= BFT_SPEED_RANGE_END_MPS &&
                        deceleration >= BFT_DECEL_THRESHOLD_MPS2)
                    {
                        events.Add((BrakingEvent.BFT, speedBefore, speedAfter, deceleration));
                    }
                    // Check for a Brake Power Test (BPT)
                    else if (speedBefore > BPT_SPEED_RANGE_START_MPS && speedBefore <= BPT_SPEED_RANGE_END_MPS &&
                             deceleration >= BPT_DECEL_THRESHOLD_MPS2)
                    {
                        events.Add((BrakingEvent.BPT, speedBefore, speedAfter, deceleration));
                    }
                }
            }

            return events;
        }

        // A helper method to demonstrate a simulated speed profile
        public static double[] SimulateSpeedProfile(double timeInterval, params (double duration, double acceleration)[] sections)
        {
            var speeds = new List<double> { 0.0 };
            if (timeInterval <= 0) return speeds.ToArray();
            double currentSpeed = 0.0;

            foreach (var section in sections)
            {
                int numIntervals = (int)(section.duration / timeInterval);
                for (int i = 0; i < numIntervals; i++)
                {
                    currentSpeed += section.acceleration * timeInterval;
                    if (currentSpeed < 0) currentSpeed = 0; // Prevent negative speed
                    speeds.Add(currentSpeed);
                }
            }
            return [.. speeds];
        }
    }

    public class BrakeFeelTest
    {
        /* 
         Deceleration is commonly expressed in units of meters per second squared (m/s²) in physics. 
         To convert km/h/s to m/s², you can perform the following calculation:
            1 km/h/s = (1000 m / 3600 s²) / 1 s = 1000 / 3600 m/s² ≈ 0.2778 m/s². 
        */
        private const double BftMinSpeed_KMPH = 10.0; // prev 10.0
        private const double BftMaxSpeed_KMPH = 15.0; // prev 20.0
        /*
         Normal service braking: To convert mph/sec to km/h/sec, you can use the conversion factor 
            1 mph/s = 1.609344 km/h/s.
         */
        private const double LightBrakeDecelerationThreshold_KMPH = 2.22; //Actual 3.22
        private const double NormalBrakeDecelerationThreshold_KMPH = 5.02; //Actual 4.02

        // Define BFT parameters based on operational guidelines.
        // Speed range for a BFT (converted from kmph to m/s).
        private const double BftMinSpeed_mps = BftMinSpeed_KMPH * 1000 / 3600; // ~2.78 m/s
        private const double BftMaxSpeed_mps = BftMaxSpeed_KMPH * 1000 / 3600; // ~5.56 m/s
                                                                               // Deceleration threshold for a light brake application.
        private const double LightBrakeDecelerationThreshold = -0.1; // m/s²
                                                                     // Deceleration threshold for normal braking.
        private const double NormalBrakeDecelerationThreshold = -0.5; // m/s²
                                                                      // The BFT should not last for an extended period.
        private const int BftDuration_seconds = 5; // Example: a BFT is typically very brief.

        public static void HowToUseMain(string[] args)
        {
            // Sample speed data in m/s at 1-second intervals.
            // This array simulates a train starting, performing a BFT, and then continuing.
            List<double> speedData = new List<double>
        {
            0.0, 1.5, 3.0, 4.5, 5.0, 4.8, 4.6, 4.9, 5.2, 5.5, 5.8, 6.1, 6.4, 6.7
        };

            var bftResult = DetectBFT(speedData)?.FirstOrDefault();
            if (bftResult != null && bftResult.IsBftDetected)
            {
                Console.WriteLine($"Brake Feel Test (BFT) detected at interval starting at second {bftResult.StartTime}.");
                Console.WriteLine($"Speed at start of test: {bftResult.BrakingStartSpeed:F2} m/s");
                Console.WriteLine($"Speed at end of test: {bftResult.BrakingEndSpeed:F2} m/s");
            }
            else
            {
                Console.WriteLine("No Brake Feel Test (BFT) detected in the provided data.");
            }
        }

        /// <summary>
        /// Considering only first 30 minutes of data, perform BFT detection
        /// </summary>
        /// <param name="speeds"></param>
        /// <returns></returns>
        public static BFTResult GetBrakeFeelTestResult(List<(TimeOnly GPStime, double speed)> speeds)
        {
            var speedData = speeds.Take(30 * 60).Select(s => s.speed).ToList(); // consider only first 30 minutes of data

            // 1. Get first max speed 
            var startIndex = GetFirstMaxSpeedIndexForBFT(speedData, 2);
            int stopIndex = GetFirstMinSpeedIndexAfterFirstMaxSpeed(speedData, startIndex, 2);

            if (startIndex > 0 && stopIndex > 0)
            {
                var bfStart = speedData[startIndex];
                var bfEnd = speedData[stopIndex];
                return new BFTResult
                {
                    IsBftDetected = true,
                    IsBFTconducted = true,
                    StartTime = speeds[startIndex].GPStime,
                    BrakingStartSpeed = bfStart,
                    StopTime = speeds[stopIndex].GPStime,
                    BrakingEndSpeed = bfEnd,
                };
            }

            return new BFTResult
            {
                IsBftDetected = false,
                IsBFTconducted = false,
            };
        }

        /// <summary>
        /// Speed will be in KMPH
        /// </summary>
        /// <param name="speedData"></param>
        /// <returns></returns>
        public static List<BFTResult> DetectBFT(List<double> speeds)
        {
            var result = new List<BFTResult>();
            if (speeds == null || speeds.Count < 2)
            {
                return null;
            }
            var speedData = speeds.Take(30 * 60).ToList(); // consider only first 30 minutes of data

            // 1. Get first max speed 
            var maxSpeedIndex = GetFirstMaxSpeedIndexForBFT(speedData, 2);
            int minSpeedIndexAfterFirstMax = GetFirstMinSpeedIndexAfterFirstMaxSpeed(speedData, maxSpeedIndex, 2);

            if (maxSpeedIndex > 0 && minSpeedIndexAfterFirstMax > 0)
            {
                var bfStart = speedData[maxSpeedIndex];
                var bfEnd = speedData[minSpeedIndexAfterFirstMax];
                return new List<BFTResult> { new BFTResult
                {
                    IsBftDetected = true,
                    //StartTime = speeds[],
                    BrakingStartSpeed = bfStart,
                    BrakingEndSpeed = bfEnd
                }
                };
            }


            double bftStartSpeed = -99, bftStopdSpeed = -99;
            int bftStartIndex = -99, bftStopdIndex = -99;
            for (int i = 1; i < speedData.Count; i++)
            {
                double prevSpeed = speedData[i - 1];
                double currSpeed = speedData[i];

                if (bftStartSpeed == -99 && !IsLocoReachedBFTminSpeed(currSpeed, useKMPH: true))
                {
                    Console.Write($"{currSpeed} ");
                    continue;
                }
                else if (bftStartSpeed == -99 || (currSpeed > bftStartSpeed && bftStopdSpeed == -99))
                {
                    bftStartSpeed = currSpeed;
                    bftStartIndex = i;
                    bftStopdSpeed = -99;
                }
                else if (bftStartSpeed != -99 && (bftStopdSpeed == -99 || currSpeed < bftStopdSpeed))
                {
                    // Once the loco has reached above BFT max speed, we can start looking for BFT
                    bftStopdSpeed = currSpeed;
                    bftStopdIndex = i;


                }
                continue;
                // A BFT occurs at low speed shortly after starting.
                if (prevSpeed >= BftMinSpeed_KMPH && prevSpeed <= BftMaxSpeed_KMPH)
                {
                    double deceleration = currSpeed - prevSpeed; // since time interval is 1s
                    if (deceleration == 0 || currSpeed > prevSpeed) continue;
                    // Check for a brief, light braking event.
                    //if (deceleration < LightBrakeDecelerationThreshold && deceleration > NormalBrakeDecelerationThreshold)
                    if (IsInBFTBrakingRange(currSpeed, useKMPH: true))
                    {
                        Console.WriteLine($"{i} in braking range, {prevSpeed} {currSpeed}");
                        // Look ahead for the speed to pick up again after a brief pause.
                        // This is to distinguish a BFT from a full stop or continuous slowing.
                        if (i + 1 < speedData.Count && speedData[i + 1] >= currSpeed)
                        {
                            Console.WriteLine($"StartInterval {i - 1} InitialSpeed: {prevSpeed} FinalSpeed: {currSpeed}");

                            result.Add(new BFTResult
                            {
                                IsBftDetected = true,
                                //StartTime = i - 1,
                                BrakingStartSpeed = prevSpeed,
                                BrakingEndSpeed = currSpeed
                            });
                        }
                    }
                }
            }
            return result;
        }

        private static int GetFirstMinSpeedIndexAfterFirstMaxSpeed(List<double> speeds, int maxSpeedIndex, int minutes = 1)
        {
            if (speeds == null || speeds.Count == 0)
                return -1;
            double minSpeed = 999;
            if (minutes <= 0) minutes = 1;
            var speedData = speeds.Where((s, index) => index > maxSpeedIndex && index <= (maxSpeedIndex + (minutes * 60))).ToList();

            if (speedData.Count > 0)
            {
                minSpeed = speedData.Min();
                int lastIndex = speeds.Select((s, index) => new { Speed = s, Index = index })  // project both
                    .Where(x => x.Index > maxSpeedIndex && x.Speed == minSpeed)
                    .Select(x => x.Index)
                    .FirstOrDefault();
                if (lastIndex > 0)
                    return lastIndex;
            }

            int index = 0;
            foreach (var speed in speedData)
            {
                if (speed < minSpeed)
                {
                    minSpeed = speed;
                }
                else if (speed > minSpeed)
                {
                    for (int i = index + 1; i < index + 5; i++)
                    {
                        if (i < speedData.Count && speedData[i] < minSpeed)
                        {
                            minSpeed = speedData[i];
                            if (minSpeed <= BftMinSpeed_KMPH)
                            {
                                return maxSpeedIndex + i + 1 < speeds.Count ? maxSpeedIndex + i + 1 : maxSpeedIndex + i;
                            }
                        }
                    }
                    return index;
                }
                index++;
            }
            return index;
        }

        private static int GetFirstMaxSpeedIndexForBFT(List<double> speeds, int minutes = 2)
        {
            if (speeds == null || speeds.Count == 0)
                return -1;
            double maxSpeed = -99;
            int index = -1;
            if (minutes <= 0) minutes = 2;
            var speedData = speeds.Take(minutes * 60).ToList();
            for (int i = 0; i < speedData.Count; i++)
            {
                if (speedData[i] <= 0 || speedData[i] < BftMinSpeed_KMPH)
                {
                    if (maxSpeed >= BftMinSpeed_KMPH)
                        return index;
                    continue;
                }
                //            var maxSpeeds = speeds.Where(s => s >= BftMinSpeed_KMPH && s <= BftMaxSpeed_KMPH).ToList();
                if (speedData[i] >= BftMinSpeed_KMPH)
                {
                    maxSpeed = speedData[i];
                    index = i;
                }
                else if (maxSpeed > speedData[i])
                {
                    for (int j = 0; j < 5; j++)
                    {
                        index = i + j + 1;
                        if (index < speedData.Count && speedData[index] > maxSpeed)
                        {
                            maxSpeed = speedData[index];
                            if (maxSpeed >= BftMinSpeed_KMPH)
                            {
                                return index;
                            }
                        }
                    }
                    if (index + 1 < speedData.Count && speedData[index + 1] > maxSpeed)
                    {
                        maxSpeed = speedData[index + 1];
                        i = index + 1;
                    }
                }
            }

            foreach (var speed in speedData)
            {
                index++;
                if (speed <= 0) continue;
                if (speed > maxSpeed)
                {
                    maxSpeed = speed;
                }
                else if (maxSpeed > speed)
                {
                    return index;
                }
            }
            return index;
        }

        public static bool IsInBFTBrakingRange(double speed, bool useKMPH = true)
        {
            return useKMPH
                ? (speed >= BftMinSpeed_KMPH && speed <= BftMaxSpeed_KMPH)
                : (speed >= BftMinSpeed_mps && speed <= BftMaxSpeed_mps);
        }
        public static bool IsLocoReachedBFTmaxSpeed(double speed, bool useKMPH = true)
        {
            return useKMPH ? speed >= BftMaxSpeed_KMPH : speed >= BftMaxSpeed_mps;
        }
        public static bool IsLocoReachedBFTminSpeed(double speed, bool useKMPH = true)
        {
            return useKMPH ? speed >= BftMinSpeed_KMPH : speed >= BftMinSpeed_mps;
        }
    }

    public class BFTResult
    {
        public bool? IsBFTconducted { get; set; }
        public bool IsBftDetected { get; set; } = false;
        public TimeOnly StartTime { get; set; }
        public TimeOnly StopTime { get; set; }
        public double BrakingStartSpeed { get; set; }
        public double BrakingEndSpeed { get; set; }
    }
    /*
    public class Program
    {
        public static void Main()
        {
            double interval = 1.0; // 1 second interval

            // Simulate a train journey including a BFT and BPT
            // Sections: Accel, BFT, Accel, BPT, Accel, Final Brake
            var speedProfile = BrakingAnalyzer.SimulateSpeedProfile(
                interval,
                (duration: 5, acceleration: 1.5), // Acceleration to BFT speed
                (duration: 2, acceleration: -0.8), // Deceleration for BFT
                (duration: 10, acceleration: 0.5), // Acceleration to BPT speed
                (duration: 3, acceleration: -1.2), // Deceleration for BPT
                (duration: 10, acceleration: 0.2), // Final acceleration
                (duration: 5, acceleration: -2.0) // Final braking to stop
            );

            Console.WriteLine("Simulated Speed Profile (m/s): " + string.Join(", ", speedProfile));
            Console.WriteLine();

            var brakingEvents = BrakingAnalyzer.AnalyzeBraking(speedProfile, interval);

            Console.WriteLine("Detected Braking Events:");
            foreach (var ev in brakingEvents)
            {
                Console.WriteLine($"Event: {ev.EventType}");
                Console.WriteLine($"  Start Speed: {ev.StartSpeed:F2} m/s");
                Console.WriteLine($"  End Speed:   {ev.EndSpeed:F2} m/s");
                Console.WriteLine($"  Deceleration: {ev.Deceleration:F2} m/s^2");
                Console.WriteLine();
            }
        }
    }
    */
}