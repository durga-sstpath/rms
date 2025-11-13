namespace GPSdataReader
{
    using GPSdataReader.Utilities;
    using SMAARTRailway.BAL;
    using SMAARTRailway.Model;

    internal class Program
    {
        static void Main()
        {
            /*
            double dist = VincentyCalculator.GetDistanceUsingVincenty(17.7044, 83.2138, 17.6853, 83.2037);
            Console.WriteLine($"Gajuwaka-Vizag Vincenty Distance: {dist / 1000:F3} km");
            Console.WriteLine("----------");
            {
                dist = VincentyCalculator.GetDistanceUsingVincenty(17.7214, 83.2905, 17.7030, 83.1511);
                Console.WriteLine($"Vizag-Duvvada Vincenty Distance: {dist / 1000:F3} km");
                dist = VincentyCalculator.GetDistanceUsingVincenty(17.7030, 83.1511, 17.6950, 83.0083);
                Console.WriteLine($"Duvvada-Anakapalle Vincenty Distance: {dist / 1000:F3} km");
                dist = VincentyCalculator.GetDistanceUsingVincenty(17.6950, 83.0083, 17.3610, 82.5434);
                Console.WriteLine($"Anakapalle-Tuni Vincenty Distance: {dist / 1000:F3} km");
                dist = VincentyCalculator.GetDistanceUsingVincenty(17.3610, 82.5434 , 17.0453, 82.1691);
                Console.WriteLine($"Tuni-Samlkot Vincenty Distance: {dist / 1000:F3} km");
                dist = VincentyCalculator.GetDistanceUsingVincenty(17.0453, 82.1691, 16.9847, 81.7843);
                Console.WriteLine($"Samlkot-Rajahmundry Vincenty Distance: {dist / 1000:F3} km");
                dist = VincentyCalculator.GetDistanceUsingVincenty(16.9847, 81.7843, 16.7180, 81.1195);
                Console.WriteLine($"Rajahmundry-Eluru Vincenty Distance: {dist / 1000:F3} km");
                dist = VincentyCalculator.GetDistanceUsingVincenty(16.7180, 81.1195, 16.5187, 80.6200);
                Console.WriteLine($"Eluru-Vijayawada Vincenty Distance: {dist / 1000:F3} km");

            }
            Console.WriteLine("----------");
            Console.WriteLine();
            dist = VincentyCalculator.GetDistanceUsingVincenty(17.7214, 83.2905, 16.5187, 80.6200);
            Console.WriteLine($"Vizag-Vijayawada Vincenty Distance: {dist / 1000:F3} km");
            Console.WriteLine();
            Console.WriteLine("----------");
            */
            Console.Title = "SMAART Railways - SconexSoft";
            LogMessage("Processing started...", ConsoleColor.Cyan);
            // 1. Load CSV
            var GPSrecords = new List<GPSrecord>();
            //using (var reader = new StreamReader(@"c:\TEMP\gps_logs_from_screenshots.csv"))
            //GPSrecords = CsvFileHelper.GetDataFromCSV(@"c:\TEMP\gps_logs_Vizag-Vijaywada-Railway.csv");
            // GPSrecords = CsvFileHelper.GetDataFromCSV(@"c:\TEMP\Ravi_13921_SecondaryGPSData_2025_09_10.csv");
            GPSrecords = CsvFileHelper.GetDataFromCSV(@"c:\TEMP\13921_SecondaryGPSData_2025-09-10.csv");

            Console.WriteLine($"File has {GPSrecords?.Count} records.");
            // 9:15:36 AM TO 10:37:59 AM
            TimeOnly filterStartTime = new TimeOnly(9, 15, 36);
            TimeOnly filterEndTime = new TimeOnly(10, 37, 59);
            GPSrecords = GPSrecords.Where(g => g.GPSTime >= filterStartTime && g.GPSTime <= filterEndTime).ToList(); // Filter out invalid speeds
            Console.WriteLine($"Filtered between {filterStartTime} and {filterEndTime}, got {GPSrecords?.Count} records.");

            if (GPSrecords.Count < 2)
            {
                Console.WriteLine("Not enough GPS records!");
                return;
            }
            /* Detect loco stopages. */
            var stoppages = LocoStartSopAnalyzer.GetStops(GPSrecords);
            Console.ForegroundColor = ConsoleColor.Green;
            LogMessage("Detected Stoppages:");
            Console.ForegroundColor = ConsoleColor.Red;
            foreach (var stop in stoppages)
            {
                Console.WriteLine($"{stop.StoppedAt.ToString("HH:mm:ss")} {stop.StoppedUntil.ToString("HH:mm:ss")} {string.Format("{0,5:0}", stop.TotalStopDurationInSeconds)} seconds.");
            }

            var journeyTimeResult = LocoStartSopAnalyzer.GetTotalJourneyTimeInMinutes(GPSrecords);
            var journeyDuration = journeyTimeResult.Item1;
            var stoppage = TimeSpan.FromSeconds(journeyTimeResult.Item2);
            int hours = (int)journeyDuration / 60;
            int minutes = (int)journeyDuration % 60;
            int days = (hours < 24) ? 0 : (int)journeyDuration / (60 * 24);
            string formattedTimeWithTotalHours = $"{hours:D2}:{minutes:D2}";
            TimeSpan journeyTs = TimeSpan.FromMinutes(journeyDuration);
            Console.WriteLine($"Total Running Time: {days:D1} Days {hours:D2}:{minutes:D2}:{journeyTs.Seconds:D2}");
            Console.WriteLine($"Total Stop    Time: {stoppage.Days:D1} Days {stoppage.Hours:D2}:{stoppage.Minutes:D2}:{stoppage.Seconds:D2}");

            Console.ForegroundColor = ConsoleColor.White;
            Console.WriteLine("------------------");
            /* Detected Braking Events */
            {
                BFTResult bftResult = BrakeFeelTest.GetBrakeFeelTestResult(GPSrecords.Where(g => g.Speed >= 0).Select(g => (g.GPSTime, g.Speed)).ToList());
                if (bftResult.IsBFTconducted == true)
                {
                    Console.WriteLine($"Brake Feel Test (BFT) performed in between {bftResult.StartTime.ToLongTimeString()} and {bftResult.StopTime.ToLongTimeString()}.");
                    Console.WriteLine($"Speed at start of test: {bftResult.BrakingStartSpeed:F2} KMPH");
                    Console.WriteLine($"Speed at   end of test: {bftResult.BrakingEndSpeed:F2} KMPH");
                }
                else
                {
                    Console.WriteLine("No Brake Feel Test (BFT) detected in the provided data.");
                }

                var speedProfile = GPSrecords.Select(g => g.Speed).ToArray();
                var brakingEvents = BrakingAnalyzer.AnalyzeBraking(speedProfile, 1);
                Console.ForegroundColor = ConsoleColor.Yellow;
                LogMessage("Detected Braking Events:", ConsoleColor.Cyan);
                Console.ForegroundColor = ConsoleColor.Cyan;
                foreach (var ev in brakingEvents)
                {
                    if (ev.EventType == BrakingEvent.BFT)
                        Console.ForegroundColor = ConsoleColor.DarkCyan;
                    else
                        Console.ForegroundColor = ConsoleColor.Cyan;
                    Console.WriteLine($"Event: {ev.EventType} Start Speed: {ev.StartSpeed:F2} m/s End Speed:   {ev.EndSpeed:F2} m/s Deceleration: {ev.Deceleration:F2} m/s^2");
                }
            }
            Console.ForegroundColor = ConsoleColor.White;
            LogMessage("Calculating Total Distance in Meters:", ConsoleColor.Yellow);
            // 2. Calculate Distance
            decimal totalDistanceMeters = GpsDistance.CalculatePathDistance(GPSrecords, true);
            decimal totalDistanceKm = totalDistanceMeters / 1000;

            // 3. KPIs
            //DateTime start = GPSrecords[0].GPSTimeHolder;
            //DateTime end = GPSrecords[^1].GPSTimeHolder;

            double maxSpeed = 0;
            double minSpeed = 0;
            double overspeedLimit = 130; // SPEED LIMIT in kmph
            int overspeedEvents = 0;
            int suddenBrakes = 0;

            for (int i = 1; i < GPSrecords.Count; i++)
            {
                if (GPSrecords[i].Speed > 0)
                {
                    maxSpeed = Math.Max(maxSpeed, GPSrecords[i].Speed);
                    minSpeed = Math.Min(minSpeed, GPSrecords[i].Speed);
                }

                if (GPSrecords[i].Speed > overspeedLimit)
                    overspeedEvents++;

                // Detect sudden braking (drop > 20 kmph in 2 sec)
                double speedDrop = GPSrecords[i - 1].Speed - GPSrecords[i].Speed;
                if (speedDrop > 20)
                    suddenBrakes++;
            }
            LogMessage("Calculating Average speed:", ConsoleColor.Yellow);
            var avgSpeed = TrainUtility.CalculateAverageSpeed(totalDistanceKm, TimeSpan.FromMinutes(journeyDuration));

            // 4. Report
            LogMessage("===== Loco Pilot Performance Report =====", ConsoleColor.Green);
            Console.WriteLine("");
            Console.WriteLine($"Total Distance in KMs: {Math.Round(totalDistanceKm, 2)}");
            Console.WriteLine("");
            Console.WriteLine($"Total Running Duration: {days:D2}Days {hours:D2}:{minutes:D2}:{journeyTs.Seconds:D2}");
            Console.WriteLine();
            Console.WriteLine($"Total Stoppage Duration: {Math.Round(stoppage.TotalMinutes, 2)} minutes");
            Console.WriteLine();
            Console.WriteLine($"Max Speed      : {maxSpeed} kmph");
            Console.WriteLine();
            Console.WriteLine($"Avg Speed      : {avgSpeed:F2} kmph");
            Console.WriteLine();
            Console.WriteLine($"Overspeeding Events (> {overspeedLimit} kmph): {overspeedEvents}");
            Console.WriteLine();
            Console.WriteLine($"Sudden Brakes Detected: {suddenBrakes}");

            Console.ReadKey();
        }

        static void LogMessage(string message, ConsoleColor color = ConsoleColor.White)
        {
            Console.ForegroundColor = color;
            Console.WriteLine($"{DateTime.Now.ToShortDateString()} {DateTime.Now.ToLongTimeString()} - {message}");
            Console.ForegroundColor = ConsoleColor.White;
        }

        public static void SimulateBFTandBPT()
        {
            double interval = 1.0; // 1 second interval

            // Simulate a train journey including a BFT and BPT
            // Sections: Accel, BFT, Accel, BPT, Accel, Final Brake
            // Values are in m/s (approximate conversion: 1 m/s = 3.6 km/h)
            var speedProfile = BrakingAnalyzer.SimulateSpeedProfile(
                interval,
                (duration: 5, acceleration: 1.5), // Accel up to 7.5 m/s (~27 km/h)
                (duration: 2, acceleration: -0.8), // BFT (decel from 7.5 m/s)
                (duration: 10, acceleration: 0.5), // Accel up to 11.5 m/s (~41 km/h)
                (duration: 3, acceleration: -1.2), // BPT (decel from ~11.5 m/s)
                (duration: 10, acceleration: 0.2), // Accel
                (duration: 5, acceleration: -2.0)  // Final braking
            );

            Console.WriteLine("Simulated Speed Profile (m/s): " + string.Join(", ", speedProfile.Select(s => s.ToString("F2"))));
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
}
