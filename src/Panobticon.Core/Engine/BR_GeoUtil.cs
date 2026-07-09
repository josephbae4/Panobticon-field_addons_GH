using System;
using Rhino.Geometry;

namespace Panobticon.Core
{
    /// <summary>
    /// WGS84 ↔ EPSG:5186 (한국 중부원점 TM) 직접 구현.
    /// GRS80 타원체, datum shift 생략 (현대 한국 데이터 불필요).
    /// </summary>
    public static class BR_GeoUtil
    {
        // GRS80 ellipsoid
        private const double A   = 6378137.0;
        private const double F   = 1.0 / 298.257222101;
        private const double E2  = 2 * F - F * F;

        // EPSG:5186 TM parameters
        private const double K0          = 1.0;
        private const double LON0_DEG    = 127.0;
        private const double LAT0_DEG    = 38.0;
        private const double FALSE_EAST  = 200000.0;
        private const double FALSE_NORTH = 600000.0;

        private const double LON0 = LON0_DEG * Math.PI / 180.0;
        private const double LAT0 = LAT0_DEG * Math.PI / 180.0;

        /// <summary>WGS84 위경도 → EPSG:5186 평면 좌표 (x=동, y=북, z=0).</summary>
        public static Point3d WGS84toTM5186(double lon, double lat)
        {
            double phi = lat * Math.PI / 180.0;
            double lam = lon * Math.PI / 180.0;

            double N = A / Math.Sqrt(1 - E2 * Math.Sin(phi) * Math.Sin(phi));
            double T = Math.Tan(phi) * Math.Tan(phi);
            double C = (E2 / (1 - E2)) * Math.Cos(phi) * Math.Cos(phi);
            double Av = Math.Cos(phi) * (lam - LON0);

            double M  = MeridionalArc(phi);
            double M0 = MeridionalArc(LAT0);

            double x = K0 * N * (Av
                + Av * Av * Av / 6.0 * (1 - T + C)
                + Av * Av * Av * Av * Av / 120.0 * (5 - 18 * T + T * T + 72 * C - 58 * (E2 / (1 - E2))))
                + FALSE_EAST;

            double y = K0 * (M - M0
                + N * Math.Tan(phi) * (
                    Av * Av / 2.0
                    + Av * Av * Av * Av / 24.0 * (5 - T + 9 * C + 4 * C * C)
                    + Av * Av * Av * Av * Av * Av / 720.0 * (61 - 58 * T + T * T + 600 * C - 330 * (E2 / (1 - E2)))))
                + FALSE_NORTH;

            return new Point3d(x, y, 0.0);
        }

        /// <summary>EPSG:5186 평면 좌표 → WGS84 위경도 (z=0).</summary>
        public static Point3d TM5186toWGS84(double x, double y)
        {
            double M0 = MeridionalArc(LAT0);
            double M  = M0 + (y - FALSE_NORTH) / K0;
            double e1 = (1 - Math.Sqrt(1 - E2)) / (1 + Math.Sqrt(1 - E2));
            double mu = M / (A * (1 - E2 / 4.0 - 3 * E2 * E2 / 64.0 - 5 * E2 * E2 * E2 / 256.0));

            double phi1 = mu
                + (3 * e1 / 2.0 - 27 * e1 * e1 * e1 / 32.0) * Math.Sin(2 * mu)
                + (21 * e1 * e1 / 16.0 - 55 * e1 * e1 * e1 * e1 / 32.0) * Math.Sin(4 * mu)
                + (151 * e1 * e1 * e1 / 96.0) * Math.Sin(6 * mu);

            double N1 = A / Math.Sqrt(1 - E2 * Math.Sin(phi1) * Math.Sin(phi1));
            double T1 = Math.Tan(phi1) * Math.Tan(phi1);
            double C1 = (E2 / (1 - E2)) * Math.Cos(phi1) * Math.Cos(phi1);
            double R1 = A * (1 - E2) / Math.Pow(1 - E2 * Math.Sin(phi1) * Math.Sin(phi1), 1.5);
            double D  = (x - FALSE_EAST) / (N1 * K0);

            double lat = phi1
                - (N1 * Math.Tan(phi1) / R1) * (
                    D * D / 2.0
                    - D * D * D * D / 24.0 * (5 + 3 * T1 + 10 * C1 - 4 * C1 * C1 - 9 * (E2 / (1 - E2))))
                + D * D * D * D * D * D / 720.0 * (61 + 90 * T1 + 298 * C1 + 45 * T1 * T1 - 252 * (E2 / (1 - E2)) - 3 * C1 * C1);

            double lon = LON0 + (D
                - D * D * D / 6.0 * (1 + 2 * T1 + C1)
                + D * D * D * D * D / 120.0 * (5 - 2 * C1 + 28 * T1 - 3 * C1 * C1 + 8 * (E2 / (1 - E2)) + 24 * T1 * T1))
                / Math.Cos(phi1);

            return new Point3d(lon * 180.0 / Math.PI, lat * 180.0 / Math.PI, 0.0);
        }

        private static double MeridionalArc(double phi)
        {
            double e4 = E2 * E2, e6 = e4 * E2;
            return A * (
                (1 - E2 / 4.0 - 3 * e4 / 64.0 - 5 * e6 / 256.0) * phi
                - (3 * E2 / 8.0 + 3 * e4 / 32.0 + 45 * e6 / 1024.0) * Math.Sin(2 * phi)
                + (15 * e4 / 256.0 + 45 * e6 / 1024.0) * Math.Sin(4 * phi)
                - (35 * e6 / 3072.0) * Math.Sin(6 * phi));
        }
    }
}
