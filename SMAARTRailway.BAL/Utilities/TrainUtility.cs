using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GPSdataReader.Utilities
{
    internal class TrainUtility
    {
        /// <summary>
        /// Calculates the average speed given a total distance and the total time taken.
        /// </summary>
        /// <param name="distanceInKm">The total distance covered, in kilometers.</param>
        /// <param name="timeTaken">The total time taken as a TimeSpan object.</param>
        /// <returns>The average speed in kilometers per hour (km/h).</returns>
        public static decimal CalculateAverageSpeed(decimal distanceInKm, TimeSpan timeTaken)
        {
            // Check for division by zero to prevent runtime errors.
            if (timeTaken.TotalHours == 0)
            {
                return 0; // Or throw an exception, depending on your application's needs
            }

            // The formula for average speed is Distance / Time.
            // We use TotalHours to ensure the units are consistent (km and hours).
            decimal speedInKmPerHour = distanceInKm / (decimal) timeTaken.TotalHours;

            return speedInKmPerHour;
        }
    }
}
