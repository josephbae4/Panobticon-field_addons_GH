using System.Collections.Generic;
using Rhino.Geometry;

namespace Panobticon.Core
{
    /// <summary>
    /// Simplified Visibility Graph Analysis (VGA). Computes, for each sample point,
    /// the visual connectivity (count of mutually visible peers). A normalized
    /// connectivity stands in for Turner-style visual integration as a baseline.
    /// </summary>
    public static class BR_VisibilityGraph
    {
        /// <summary>Returns per-point visual connectivity counts.</summary>
        public static int[] Connectivity(
            IList<Point3d> points,
            IList<GeometryBase> obstacles,
            BR_SimulationSettings s)
        {
            if (s == null) s = BR_SimulationSettings.Default;
            int n = points.Count;
            var conn = new int[n];

            for (int i = 0; i < n; i++)
            {
                for (int j = i + 1; j < n; j++)
                {
                    double vis = BR_OcclusionLogic.GetVisibilityFactor(points[i], points[j], obstacles, false, 0.0, s);
                    if (vis > 0.0) { conn[i]++; conn[j]++; }
                }
            }
            return conn;
        }

        /// <summary>Connectivity normalized to [0,1] by (n-1); a proxy for visual integration.</summary>
        public static double[] NormalizedIntegration(
            IList<Point3d> points, IList<GeometryBase> obstacles, BR_SimulationSettings s)
        {
            int[] conn = Connectivity(points, obstacles, s);
            int n = points.Count;
            var outv = new double[n];
            double denom = n > 1 ? (n - 1) : 1;
            for (int i = 0; i < n; i++) outv[i] = conn[i] / denom;
            return outv;
        }
    }
}
