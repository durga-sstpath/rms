using SMAARTRailway.Model;
using System.Globalization;

namespace GPSdataReader.Utilities
{
    public class GpsDistance
    {

        public static decimal GetSixDecimal(double value)
        {
            return decimal.Parse(value.ToString("F6", CultureInfo.InvariantCulture));
        }

        public static decimal CalculatePathDistance(List<GPSrecord> logs, bool useVincentyFormulae = false)
        {
            decimal totalDistance = 0.0m;
            Console.WriteLine("{0,-6} {1,-6} {2,-6} {3, 15} {4, -15}", "SNo", "MTRS", "KMs", "From", "To");
            for (int i = 1; i < logs.Count; i++)
            {
                var p1 = logs[i - 1];
                var p2 = logs[i];
                var p1Latt = GetSixDecimal(p1.Latitude);
                var p1Long = GetSixDecimal(p1.Longitude);
                var p2Latt = GetSixDecimal(p2.Latitude);
                var p2Long = GetSixDecimal(p2.Longitude);
                var distance = useVincentyFormulae
                    ? VincentyDecimalCalculator.GetDistanceUsingVincenty(p1Latt, p1Long, p2Latt, p2Long)
                    // VincentyCalculator.GetDistanceUsingVincenty(p1.Latitude, p1.Longitude, p2.Latitude, p2.Longitude)
                    : HaversineCalculator.GetDistanceUsingHaversine(p1.Latitude, p1.Longitude, p2.Latitude, p2.Longitude);
                Console.WriteLine("{0:D4}. {1,-6} {2,-6} {3, 15} {4, -15}",
                    i+1,
                    Math.Round(distance, 2),
                    Math.Round(distance / 1000, 3),
                    "(" + p1Latt + ", " + p1Long + ")",
                    "(" + p2Latt + ", " + p2Long + ")"
                    );
                if (distance > 0)
                    totalDistance += Math.Round(distance, 2);
            }
            return totalDistance; // in meters
        }
    }

}
