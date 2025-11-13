namespace SMAARTRailway.Model
{
    public class ArrivalResult
    {
        public string Station { get; set; }
        public TimeOnly ActualArrival { get; set; }
        public TimeOnly ExpectedArrival { get; set; }
        public double DelayMinutes => (ActualArrival - ExpectedArrival).TotalMinutes;
        public double DelayInMinutes { get; set; }

    }

    public class RunningTime
    {
        public string SectionName { get; set; }
        public string StationName { get; set; }
        public double KMNo { get; set; }
        public double InterSectionalDistance { get; set; }
        public Dictionary<int, double> RunTimes { get; set; } = [];
    }

    public class TrainTimingAnalyzer
    {
        public List<ArrivalResult> AnalyzeTrainTiming(
            List<RunningTime> runningTimes,
            List<GPSrecord> gpsLogs,
            DateTime actualDeparture,
            int speedProfile = 100
            )
        {
            // Step 1️⃣ – Build cumulative distance from GPS
            double totalKm = 0;
            foreach (var log in gpsLogs)
            {
                totalKm += log.distFromPrevLatLng.HasValue ? log.distFromPrevLatLng.Value / 1000.0 : 0;
                log.CumulativeDistanceKM = totalKm;
            }

            // Step 2️⃣ – Compute cumulative running time
            double cumulativeTime = 0;
            foreach (var station in runningTimes)
            {
                cumulativeTime += station.RunTimes.Where(r => r.Key == speedProfile).Select(r => r.Value).Sum();
            }

            double startKm = runningTimes.First().KMNo;

            // Step 3️⃣ – Compare actual vs expected
            var results = new List<ArrivalResult>();
            double cumRunTime = 0;

            foreach (var station in runningTimes)
            {
                cumRunTime += station.RunTimes.Where(r => r.Key == speedProfile).Select(r => r.Value).Sum();
                var expectedTime = actualDeparture.AddMinutes(cumRunTime);

                // Find GPS log at or just beyond this KM
                double relKm = station.KMNo - startKm;
                var gps = gpsLogs
                    .OrderBy(x => Math.Abs(x.CumulativeDistanceKM.HasValue ? x.CumulativeDistanceKM.Value - relKm : 0))
                    .FirstOrDefault();

                if (gps != null)
                {
                    var actualTime = gps.GPSTime;
                    var expectedTimeOnly = TimeOnly.FromDateTime(expectedTime);
                    var delay = (actualTime - expectedTimeOnly).TotalMinutes;

                    results.Add(new ArrivalResult
                    {
                        Station = station.StationName,
                        ExpectedArrival = expectedTimeOnly,
                        ActualArrival = actualTime,
                        DelayInMinutes = delay
                    });
                }
            }

            return results;
        }
    }
}