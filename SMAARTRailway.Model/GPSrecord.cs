namespace SMAARTRailway.Model
{
    public record GPSrecord
    {
        /* DeviceId,LoggingTime,GPSTime,Latitude,Longitude,Distance?,Speed,BEVersion,GUIVersion,ODUVersion,DBCiricle,DBPolygon */
        /* Device Id,Logging Time,Gps Time,Latitude,Longitude,Speed,distFromPrevLatLng,distFromSpeed,last/cur stationCode,BE Version,GUI Version,ODU Version,DB Circle Count,DB Polygon Count*/
        // [Name("Device Id")]
        public long DeviceId { get; set; }

        // [Name("Logging Time")]
        public DateTime LoggingTime { get; set; }

        // [Name("Gps Time")]
        public TimeOnly GPSTime { get; set; }

        // [Name("Latitude")]
        public double Latitude { set; get; }

        // [Name("Longitude")]
        public double Longitude { get; set; }

        // [Name("Speed")]
        public double Speed { get; set; } // in kmph

        // [Name("distFromPrevLatLng")]
        public double? distFromPrevLatLng { get; set; }

        // [Name("distFromSpeed")]
        public double? distFromSpeed { get; set; }

        // [Name("last/cur stationCode")]
        public string lastcurstationCode { get; set; }

        public double? CumulativeDistance { get; set; }
        public double? CumulativeDistanceKM { get; set; }
        public string DistanceAdjusted { get; set; }
    }
}
