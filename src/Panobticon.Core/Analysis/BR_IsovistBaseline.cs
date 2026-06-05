using System;
using System.Collections.Generic;
using Rhino.Geometry;

namespace Panobticon.Core
{
    /// <summary>
    /// Established visibility baselines used to validate the gaze field against
    /// classical measures (isovist area, naive multi-observer viewshed count).
    /// </summary>
    public static class BR_IsovistBaseline
    {
        /// <summary>
        /// Planar isovist area at a viewpoint: cast rays in a horizontal fan and
        /// integrate the unobstructed radius into an approximate visible area.
        /// </summary>
        public static double IsovistArea2D(
            Point3d viewpoint, IList<GeometryBase> obstacles,
            int rayCount, double maxRadius, BR_SimulationSettings s)
        {
            if (s == null) s = BR_SimulationSettings.Default;
            if (rayCount < 8) rayCount = 8;

            double area = 0.0;
            double dTheta = 2.0 * Math.PI / rayCount;

            for (int i = 0; i < rayCount; i++)
            {
                double a = i * dTheta;
                var dir = new Vector3d(Math.Cos(a), Math.Sin(a), 0.0);
                Point3d target = viewpoint + dir * maxRadius;
                double vis = BR_OcclusionLogic.GetVisibilityFactor(viewpoint, target, obstacles, false, 0.0, s);
                double r = vis > 0.0 ? maxRadius : FirstHitRadius(viewpoint, dir, maxRadius, obstacles, s);
                area += 0.5 * r * r * dTheta; // sector area
            }
            return area;
        }

        private static double FirstHitRadius(
            Point3d origin, Vector3d unitDir, double maxRadius,
            IList<GeometryBase> obstacles, BR_SimulationSettings s)
        {
            // Coarse bisection on the visibility step function along the ray.
            double lo = 0.0, hi = maxRadius;
            for (int it = 0; it < 18; it++)
            {
                double mid = 0.5 * (lo + hi);
                Point3d p = origin + unitDir * mid;
                double vis = BR_OcclusionLogic.GetVisibilityFactor(origin, p, obstacles, false, 0.0, s);
                if (vis > 0.0) lo = mid; else hi = mid;
            }
            return lo;
        }

        /// <summary>
        /// Naive viewshed: number of observers with an unobstructed line of sight to
        /// the point, ignoring distance decay. This is the standard binary baseline
        /// the continuous gaze field is correlated against.
        /// </summary>
        public static int BinaryVisibilityCount(
            Point3d point, IList<BR_GazeData> gazes,
            IList<GeometryBase> obstacles, BR_SimulationSettings s)
        {
            if (s == null) s = BR_SimulationSettings.Default;
            int count = 0;
            for (int j = 0; j < gazes.Count; j++)
            {
                BR_GazeData g = gazes[j];
                if (point.DistanceTo(g.ObserverPos) > g.MaxDistance) continue;

                Vector3d toT = point - g.ObserverPos;
                if (toT.Length > 1e-12 && g.Direction.Length > 1e-12)
                {
                    double ang = Vector3d.VectorAngle(g.Direction, toT) * (180.0 / Math.PI);
                    if (ang > g.FOV * 0.5) continue;
                }
                double vis = BR_OcclusionLogic.GetVisibilityFactor(g.ObserverPos, point, obstacles, false, 0.0, s);
                if (vis > 0.0) count++;
            }
            return count;
        }
    }
}
