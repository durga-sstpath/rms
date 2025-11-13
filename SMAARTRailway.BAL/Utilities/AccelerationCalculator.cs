using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GPSdataReader.Utilities
{
    using System;
    using System.Collections.Generic;

    public class AccelerationCalculator
    {
        /// <summary>
        /// Calculates the average acceleration over the entire time interval.
        /// </summary>
        /// <param name="speedMeasurements">An array of speed values.</param>
        /// <param name="timeIntervalInSeconds">The time interval between each speed measurement, in seconds.</param>
        /// <returns>The average acceleration over the interval, or null if there is insufficient data.</returns>
        public static double? CalculateAverageAcceleration(double[] speedMeasurements, double timeIntervalInSeconds)
        {
            // Must have at least two points to calculate a change in speed.
            if (speedMeasurements == null || speedMeasurements.Length < 2)
            {
                return null;
            }

            // Calculate the total change in speed from the first to the last measurement.
            double totalChangeInSpeed = speedMeasurements[speedMeasurements.Length - 1] - speedMeasurements[0];

            // Calculate the total time elapsed.
            double totalTime = (speedMeasurements.Length - 1) * timeIntervalInSeconds;

            // Avoid division by zero.
            if (totalTime == 0)
            {
                return null;
            }

            return totalChangeInSpeed / totalTime;
        }

        /// <summary>
        /// Calculates the acceleration between each successive speed measurement.
        /// </summary>
        /// <param name="speedMeasurements">An array of speed values.</param>
        /// <param name="timeIntervalInSeconds">The time interval between each speed measurement, in seconds.</param>
        /// <returns>A list of acceleration values for each interval.</returns>
        public static List<double> CalculateInstantaneousAccelerations(double[] speedMeasurements, double timeIntervalInSeconds)
        {
            var accelerations = new List<double>();

            // Must have at least two points to calculate a change in speed.
            if (speedMeasurements == null || speedMeasurements.Length < 2)
            {
                return accelerations;
            }

            // Avoid division by zero.
            if (timeIntervalInSeconds == 0)
            {
                throw new ArgumentException("Time interval cannot be zero.", nameof(timeIntervalInSeconds));
            }

            for (int i = 0; i < speedMeasurements.Length - 1; i++)
            {
                double deltaSpeed = speedMeasurements[i + 1] - speedMeasurements[i];
                double acceleration = deltaSpeed / timeIntervalInSeconds;
                accelerations.Add(acceleration);
            }

            return accelerations;
        }
    }
    /*
    // Example usage
public class Program
{
    public static void Main()
    {
        // Example 1: Gradual acceleration (low jerk)
        double[] gradualSpeeds = { 0.0, 5.0, 10.0, 15.0, 20.0, 25.0 };
        double interval = 2.0; // 2 seconds between each measurement

        double? avgAccelGradual = AccelerationCalculator.CalculateAverageAcceleration(gradualSpeeds, interval);
        Console.WriteLine("Gradual Acceleration Test:");
        Console.WriteLine($"Average Acceleration: {avgAccelGradual} m/s^2");

        List<double> instantAccelsGradual = AccelerationCalculator.CalculateInstantaneousAccelerations(gradualSpeeds, interval);
        Console.WriteLine("Instantaneous Accelerations: " + string.Join(", ", instantAccelsGradual) + " m/s^2");
        Console.WriteLine();

        // Example 2: Rapid acceleration (high jerk)
        double[] rapidSpeeds = { 0.0, 15.0, 20.0, 22.0, 23.0, 25.0 };
        // Notice the large initial jump from 0 to 15, resulting in high initial acceleration (high jerk).
        double? avgAccelRapid = AccelerationCalculator.CalculateAverageAcceleration(rapidSpeeds, interval);
        Console.WriteLine("Rapid Acceleration Test:");
        Console.WriteLine($"Average Acceleration: {avgAccelRapid} m/s^2");

        List<double> instantAccelsRapid = AccelerationCalculator.CalculateInstantaneousAccelerations(rapidSpeeds, interval);
        Console.WriteLine("Instantaneous Accelerations: " + string.Join(", ", instantAccelsRapid) + " m/s^2");
    }
}
    */
}
