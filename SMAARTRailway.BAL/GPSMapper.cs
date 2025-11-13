namespace SMAARTRailway.BAL
{
    using SMAARTRailway.Model;
    using System.Globalization;
    using System.Text.RegularExpressions;

    public static partial class CsvFileHelper
    {
        public partial class GPSMapper
        {
            public static GPSrecord MapDictionaryToGpsRecord(IDictionary<string, object> recordDictionary)
            {
                string pattern = "[ /]";
                GPSrecord gpsRec = new();

                foreach (var keyValuePair in recordDictionary)
                {
                    object recValue = keyValuePair.Value;
                    var recKey = Regex.Replace(keyValuePair.Key, pattern, string.Empty);

                    // Use a switch expression to handle mapping
                    _ = recKey switch
                    {
                        // `when` clauses are used for conditional matching, including case-insensitive comparisons
                        var s when s.Equals(nameof(gpsRec.DeviceId), StringComparison.OrdinalIgnoreCase) => gpsRec.DeviceId = Convert.ToInt64(recValue),
                        var s when s.Equals(nameof(gpsRec.LoggingTime), StringComparison.OrdinalIgnoreCase) => gpsRec.LoggingTime = Convert.ToDateTime(recValue),
                        var s when s.Equals(nameof(gpsRec.GPSTime), StringComparison.OrdinalIgnoreCase) => gpsRec.GPSTime = ExtractTime(recValue),
                        var s when s.Equals(nameof(gpsRec.Latitude), StringComparison.OrdinalIgnoreCase) => gpsRec.Latitude = Convert.ToDouble(recValue),
                        var s when s.Equals(nameof(gpsRec.Longitude), StringComparison.OrdinalIgnoreCase) => gpsRec.Longitude = Convert.ToDouble(recValue),
                        var s when s.Equals(nameof(gpsRec.Speed), StringComparison.OrdinalIgnoreCase) => gpsRec.Speed = Convert.ToDouble(recValue),
                        var s when s.Equals(nameof(gpsRec.distFromPrevLatLng), StringComparison.OrdinalIgnoreCase) && recValue != null && !string.IsNullOrWhiteSpace(recValue.ToString()) => gpsRec.distFromPrevLatLng = Convert.ToDouble(recValue),
                        var s when s.Equals(nameof(gpsRec.distFromSpeed), StringComparison.OrdinalIgnoreCase) && recValue != null && !string.IsNullOrWhiteSpace(recValue.ToString()) => gpsRec.distFromSpeed = Convert.ToDouble(recValue),
                        var s when s.Equals(nameof(gpsRec.lastcurstationCode), StringComparison.OrdinalIgnoreCase) => gpsRec.lastcurstationCode = recValue?.ToString() ?? "N/A",
                        _ => null as object, // Default case (do nothing)
                    };
                }
                return gpsRec;
            }

            private static readonly string[] formats = ["HH:mm", "HH:mm:ss", "H:mm", "H:mm:ss"];
            // ✅ Match time in formats like HH:mm, HH:mm:ss, HH:mm:ss.fff
            [GeneratedRegex(@"\b([01]?\d|2[0-3]):[0-5]\d(:[0-5]\d)?(\.\d+)?\b")]
            private static partial Regex ExtractTimeOnlyRegex();

            private static TimeOnly ExtractTime(object datetime)
            {
                if (datetime == null || string.IsNullOrWhiteSpace(datetime.ToString()))
                    return new TimeOnly(0, 0, 0);
                string input = datetime.ToString();
                var match = ExtractTimeOnlyRegex().Match(input);

                if (match.Success)
                {
                    string timePart = match.Value;

                    // ✅ Optionally, validate that it's a valid time
                    if (DateTime.TryParseExact(
                            timePart,
                            formats,
                            CultureInfo.InvariantCulture,
                            DateTimeStyles.None,
                            out DateTime parsedTime))
                    {
                        return new TimeOnly(parsedTime.Hour, parsedTime.Minute, parsedTime.Second);
                    }
                }

                return new TimeOnly(0, 0, 0);
            }
        }
    }

    /*
    public sealed class MapGPSrecord : ClassMap<GPSrecord>
    {
        public MapGPSrecord()
        {
            // Use a regular expression to replace spaces in header names with an empty string
            // ,,Gps Time,Latitude,Longitude,Speed,distFromPrevLatLng,distFromSpeed,last/cur stationCode,BE Version,GUI Version,ODU Version,DB Circle Count,DB Polygon Count
            Map(m => m.DeviceId).Name("Device Id");
            Map(m => m.LoggingTime).Name("Logging Time");
            Map(m => m.GPSTime).Name("Gps Time");
            Map(m => m.Latitude).Name("Latitude");
            Map(m => m.Longitude).Name("Longitude");
            Map(m => m.Speed).Name("Speed");
            Map(m => m.distFromPrevLatLng).Name("distFromPrevLatLng");
            Map(m => m.distFromSpeed).Name("distFromSpeed");
            //Map(m => m.LastOrCurrentStationCode).Name("last/cur stationCode");
            Map(m => m.BEVersion).Name("BE Version");
            Map(m => m.GUIVersion).Name("GUI Version");
            Map(m => m.ODUVersion).Name("ODU Version");
            Map(m => m.DBCircle).Name("DB Circle Count");
            Map(m => m.DBPolygon).Name("DB Polygon Count");
        }
    }

    */
}