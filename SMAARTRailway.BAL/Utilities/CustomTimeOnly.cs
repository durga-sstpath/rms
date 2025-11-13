
namespace GPSdataReader.Utilities
{
    using System;
    public sealed class CustomTimeOnly : IEquatable<CustomTimeOnly>, IComparable<CustomTimeOnly>
    {
        private readonly TimeSpan _timeOfDay;

        public int Hour => _timeOfDay.Hours;
        public int Minute => _timeOfDay.Minutes;
        public int Second => _timeOfDay.Seconds;

        public CustomTimeOnly(int hour, int minute, int second = 0)
        {
            if (hour < 0 || hour > 23)
                throw new ArgumentOutOfRangeException(nameof(hour));
            if (minute < 0 || minute > 59)
                throw new ArgumentOutOfRangeException(nameof(minute));
            if (second < 0 || second > 59)
                throw new ArgumentOutOfRangeException(nameof(second));

            _timeOfDay = new TimeSpan(hour, minute, second);
        }

        public CustomTimeOnly(TimeSpan timeSpan)
        {
            if (timeSpan.Days != 0 || timeSpan.TotalHours >= 24 || timeSpan.TotalHours < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(timeSpan), "TimeSpan must represent a single day.");
            }
            _timeOfDay = timeSpan;
        }

        public override string ToString() => _timeOfDay.ToString("hh\\:mm\\:ss");

        // Implement methods for comparison and equality
        public bool Equals(CustomTimeOnly other)
        {
            if (ReferenceEquals(null, other)) return false;
            if (ReferenceEquals(this, other)) return true;
            return _timeOfDay.Equals(other._timeOfDay);
        }

        public override bool Equals(object obj)
        {
            if (ReferenceEquals(null, obj)) return false;
            if (ReferenceEquals(this, obj)) return true;
            return obj is CustomTimeOnly other && Equals(other);
        }

        public override int GetHashCode() => _timeOfDay.GetHashCode();

        public int CompareTo(CustomTimeOnly other) => _timeOfDay.CompareTo(other._timeOfDay);
    }
}
