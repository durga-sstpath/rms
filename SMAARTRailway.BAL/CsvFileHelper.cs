namespace SMAARTRailway.BAL
{
    using CsvHelper;
    using CsvHelper.Configuration;
    using SMAARTRailway.Model;
    using System.Globalization;
    using System.Text.RegularExpressions;

    public static partial class CsvFileHelper
    {
        public static List<dynamic> ReadCsvFile(string filePath)
        {
            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException($"File not found: {filePath}");
            }
            using (var reader = new StreamReader(filePath))
            using (var csv = new CsvReader(reader, CultureInfo.InvariantCulture))
            {
                // CsvHelper reads the header and creates dynamic ExpandoObjects.
                var records = csv.GetRecords<dynamic>().ToList();
                // (new System.Collections.Generic.IDictionaryDebugView<string, object>(((CsvHelper.FastDynamicObject)(new System.Linq.SystemCore_EnumerableDebugView<object>(source).Items[0])).dict).Items[0]).Value
                return records;
            }
        }

        public static List<GPSrecord> GetGSPrecords(List<dynamic> records)
        {
            if (records == null || records.Count == 0)
            {
                return null;
            }

            // The first record can be used to discover the column names.
            var firstRecord = (IDictionary<string, object>)records.First();
            Console.WriteLine("Detected Columns: " + string.Join(", ", firstRecord.Keys.Select(k => k.Replace(" ", string.Empty))));
            var data = new List<GPSrecord>();
            foreach (var item in records)
            {
                GPSrecord rec = GPSMapper.MapDictionaryToGpsRecord((IDictionary<string, object>)item);
                if (rec?.DeviceId > 0)
                    data.Add(rec);
            }
            if (data.Count > 0)
                return data;

            string pattern = @"[ /]";
            foreach (var record in records)
            {
                var recordDictionary = (IDictionary<string, object>)record;
                // Iterate over all columns and print the values.
                GPSrecord gpsRec = new GPSrecord();
                foreach (var keyValuePair in recordDictionary)
                {
                    object recValue = keyValuePair.Value;
                    string recKey = Regex.Replace(keyValuePair.Key, pattern, string.Empty);
                    if (string.IsNullOrWhiteSpace(recKey)) continue;

                    if (recKey.Equals(nameof(gpsRec.DeviceId), StringComparison.OrdinalIgnoreCase))
                    {
                        gpsRec.DeviceId = Convert.ToInt64(recValue);
                    }
                    else if (recKey.Equals(nameof(gpsRec.LoggingTime), StringComparison.OrdinalIgnoreCase))
                    {
                        gpsRec.LoggingTime = Convert.ToDateTime(recValue);
                    }
                    else if (recKey.Equals(nameof(gpsRec.GPSTime), StringComparison.OrdinalIgnoreCase))
                    {
                        gpsRec.GPSTime = TimeOnly.Parse(keyValuePair.Value.ToString() ?? "00:00:00");
                    }
                    else if (recKey.Equals(nameof(gpsRec.Latitude), StringComparison.OrdinalIgnoreCase))
                    {
                        gpsRec.Latitude = Convert.ToDouble(recValue);
                    }
                    else if (recKey.Equals(nameof(gpsRec.Longitude), StringComparison.OrdinalIgnoreCase))
                    {
                        gpsRec.Longitude = Convert.ToDouble(recValue);
                    }
                    else if (recKey.Equals(nameof(gpsRec.Speed), StringComparison.OrdinalIgnoreCase))
                    {
                        gpsRec.Speed = Convert.ToDouble(recValue);
                    }
                    else if (recKey.Equals(nameof(gpsRec.distFromPrevLatLng), StringComparison.OrdinalIgnoreCase))
                    {
                        if (keyValuePair.Value != null && !string.IsNullOrWhiteSpace(keyValuePair.Value.ToString()))
                            gpsRec.distFromPrevLatLng = Convert.ToDouble(recValue);
                    }
                    else if (recKey.Equals(nameof(gpsRec.distFromSpeed), StringComparison.OrdinalIgnoreCase))
                    {
                        if (keyValuePair.Value != null && !string.IsNullOrWhiteSpace(keyValuePair.Value.ToString()))
                            gpsRec.distFromSpeed = Convert.ToDouble(recValue);
                    }
                    else if (recKey.Equals(nameof(gpsRec.lastcurstationCode), StringComparison.OrdinalIgnoreCase))
                    {
                        gpsRec.lastcurstationCode = recValue != null ? recValue.ToString() : "N/A";
                    }
                }
                if (gpsRec?.DeviceId > 0)
                    data.Add(gpsRec);
            }

            return data;
        }

        public static List<GPSrecord> GetDataFromCSV(string filePath)
        {
            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException($"File not found: {filePath}");
            }
            var data = GetGSPrecords(ReadCsvFile(filePath));
            if (data != null && data.Count > 0)
            {
                return data;
            }

            List<GPSrecord> GPSrecords;

            // CsvReader configuration 
            var config = new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                PrepareHeaderForMatch = args => Regex.Replace(args.Header, @"\s", string.Empty),
                // HeaderValidated = null,
            };
            // using (var csv = new CsvReader(reader,config) //Not worked

            using (var reader = new StreamReader(filePath))
            using (var csv = new CsvReader(reader, config))
            {
                GPSrecords = [.. csv.GetRecords<GPSrecord>()];
            }

            return GPSrecords;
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