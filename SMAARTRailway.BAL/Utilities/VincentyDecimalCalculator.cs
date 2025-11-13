namespace GPSdataReader.Utilities
{
    using DecimalMath;
    using static System.Decimal;

    public class VincentyDecimalCalculator
    {
        // WGS-84 ellipsoid parameters using decimal literals
        private const decimal a = 6378137.0M;       // semi-major axis (meters)
        private const decimal f = 1M / 298.257223563M; // flattening
        private const decimal b = (1M - f) * a;     // semi-minor axis

        /// <summary>
        /// Calculates distance between two GPS coordinates using Vincenty's formula.
        /// Returns distance in meters.
        /// </summary>
        public static decimal GetDistanceUsingVincenty(decimal lat1, decimal lon1, decimal lat2, decimal lon2)
        {
            decimal φ1 = DegreesToRadians(lat1);
            decimal φ2 = DegreesToRadians(lat2);
            decimal L = DegreesToRadians(lon2 - lon1);

            decimal U1 = DecimalEx.ATan((1M - f) * DecimalEx.Tan(φ1));
            decimal U2 = DecimalEx.ATan((1M - f) * DecimalEx.Tan(φ2));

            decimal sinU1 = DecimalEx.Sin(U1), cosU1 = DecimalEx.Cos(U1);
            decimal sinU2 = DecimalEx.Sin(U2), cosU2 = DecimalEx.Cos(U2);

            decimal λ = L;
            decimal λPrev;
            int iterLimit = 100;
            decimal cosSqAlpha, sinSigma, cos2SigmaM, cosSigma, sigma;

            do
            {
                decimal sinλ = DecimalEx.Sin(λ), cosλ = DecimalEx.Cos(λ);
                sinSigma = DecimalEx.Sqrt(
                    (cosU2 * sinλ) * (cosU2 * sinλ) +
                    (cosU1 * sinU2 - sinU1 * cosU2 * cosλ) *
                    (cosU1 * sinU2 - sinU1 * cosU2 * cosλ)
                );

                if (sinSigma == 0M)
                    return 0M; // coincident points

                cosSigma = sinU1 * sinU2 + cosU1 * cosU2 * cosλ;
                sigma = DecimalEx.ATan2(sinSigma, cosSigma);
                decimal sinAlpha = cosU1 * cosU2 * sinλ / sinSigma;
                cosSqAlpha = 1M - sinAlpha * sinAlpha;
                cos2SigmaM = cosSqAlpha != 0M
                    ? cosSigma - 2M * sinU1 * sinU2 / cosSqAlpha
                    : 0M; // equatorial line

                decimal C = f / 16M * cosSqAlpha * (4M + f * (4M - 3M * cosSqAlpha));
                λPrev = λ;
                λ = L + (1M - C) * f * sinAlpha *
                    (sigma + C * sinSigma *
                    (cos2SigmaM + C * cosSigma *
                    (-1M + 2M * cos2SigmaM * cos2SigmaM)));
            }
            while (Abs(λ - λPrev) > 1e-12M && --iterLimit > 0);

            if (iterLimit == 0)
                return 0; // formula failed to converge

            decimal uSq = cosSqAlpha * (a * a - b * b) / (b * b);
            decimal A = 1M + uSq / 16384M * (4096M + uSq * (-768M + uSq * (320M - 175M * uSq)));
            decimal B = uSq / 1024M * (256M + uSq * (-128M + uSq * (74M - 47M * uSq)));

            decimal deltaSigma = B * sinSigma *
                (cos2SigmaM + B / 4M *
                (cosSigma * (-1M + 2M * cos2SigmaM * cos2SigmaM) -
                B / 6M * cos2SigmaM *
                (-3M + 4M * sinSigma * sinSigma) *
                (-3M + 4M * cos2SigmaM * cos2SigmaM)));

            decimal s = b * A * (sigma - deltaSigma);

            return s; // meters
        }

        private static decimal DegreesToRadians(decimal degrees) => degrees * DecimalEx.Pi / 180M;

    }
}
