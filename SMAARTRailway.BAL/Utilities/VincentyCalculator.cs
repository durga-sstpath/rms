namespace GPSdataReader.Utilities
{
    using System;

    public class VincentyCalculator
    {
        // WGS-84 ellipsoid parameters
        private const double a = 6378137.0;           // semi-major axis (meters)
        private const double f = 1 / 298.257223563;   // flattening
        private const double b = (1 - f) * a;         // semi-minor axis

        /// <summary>
        /// Calculates distance between two GPS coordinates using Vincenty's formula.
        /// Returns distance in meters.
        /// </summary>
        public static double GetDistanceUsingVincenty(double lat1, double lon1, double lat2, double lon2)
        {
            double φ1 = DegreesToRadians(lat1);
            double φ2 = DegreesToRadians(lat2);
            double L = DegreesToRadians(lon2 - lon1);

            double U1 = Math.Atan((1 - f) * Math.Tan(φ1));
            double U2 = Math.Atan((1 - f) * Math.Tan(φ2));

            double sinU1 = Math.Sin(U1), cosU1 = Math.Cos(U1);
            double sinU2 = Math.Sin(U2), cosU2 = Math.Cos(U2);

            double λ = L;
            double λPrev;
            int iterLimit = 100;
            double cosSqAlpha, sinSigma, cos2SigmaM, cosSigma, sigma;

            do
            {
                double sinλ = Math.Sin(λ), cosλ = Math.Cos(λ);
                sinSigma = Math.Sqrt(
                    (cosU2 * sinλ) * (cosU2 * sinλ) +
                    (cosU1 * sinU2 - sinU1 * cosU2 * cosλ) *
                    (cosU1 * sinU2 - sinU1 * cosU2 * cosλ)
                );

                if (sinSigma == 0)
                    return 0; // coincident points

                cosSigma = sinU1 * sinU2 + cosU1 * cosU2 * cosλ;
                sigma = Math.Atan2(sinSigma, cosSigma);
                double sinAlpha = cosU1 * cosU2 * sinλ / sinSigma;
                cosSqAlpha = 1 - sinAlpha * sinAlpha;
                cos2SigmaM = cosSqAlpha != 0
                    ? cosSigma - 2 * sinU1 * sinU2 / cosSqAlpha
                    : 0; // equatorial line

                double C = f / 16 * cosSqAlpha * (4 + f * (4 - 3 * cosSqAlpha));
                λPrev = λ;
                λ = L + (1 - C) * f * sinAlpha *
                    (sigma + C * sinSigma *
                    (cos2SigmaM + C * cosSigma *
                    (-1 + 2 * cos2SigmaM * cos2SigmaM)));
            }
            while (Math.Abs(λ - λPrev) > 1e-12 && --iterLimit > 0);

            if (iterLimit == 0)
                return double.NaN; // formula failed to converge

            double uSq = cosSqAlpha * (a * a - b * b) / (b * b);
            double A = 1 + uSq / 16384 * (4096 + uSq * (-768 + uSq * (320 - 175 * uSq)));
            double B = uSq / 1024 * (256 + uSq * (-128 + uSq * (74 - 47 * uSq)));

            double deltaSigma = B * sinSigma *
                (cos2SigmaM + B / 4 *
                (cosSigma * (-1 + 2 * cos2SigmaM * cos2SigmaM) -
                B / 6 * cos2SigmaM *
                (-3 + 4 * sinSigma * sinSigma) *
                (-3 + 4 * cos2SigmaM * cos2SigmaM)));

            double s = b * A * (sigma - deltaSigma);

            return s; // meters
        }

        private static double DegreesToRadians(double degrees) => degrees * Math.PI / 180.0;
    }
}
