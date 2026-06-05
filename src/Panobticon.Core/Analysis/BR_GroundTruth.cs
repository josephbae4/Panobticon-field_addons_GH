using System;
using Rhino.Geometry;

namespace Panobticon.Core
{
    /// <summary>
    /// Synthetic, analytically-known coverage scenarios for validation. In free
    /// space with no obstacles, whether a point is "covered" by an observer is
    /// exactly the FOV cone + range test, giving a ground truth the model must recover.
    /// </summary>
    public static class BR_GroundTruth
    {
        /// <summary>True if the point lies within the observer's ideal range + FOV cone.</summary>
        public static bool IsCovered(BR_GazeData gaze, Point3d point)
        {
            double d = gaze.ObserverPos.DistanceTo(point);
            if (d > gaze.MaxDistance) return false;

            Vector3d toT = point - gaze.ObserverPos;
            if (toT.Length <= 1e-12) return true;
            if (gaze.Direction.Length <= 1e-12) return true; // omni

            double ang = Vector3d.VectorAngle(gaze.Direction, toT) * (180.0 / Math.PI);
            return ang <= gaze.FOV * 0.5;
        }

        /// <summary>
        /// Recovery accuracy: fraction of points whose model pressure sign (>0) agrees
        /// with the analytic coverage truth, for a single observer in free space.
        /// </summary>
        public static double RecoveryAccuracy(
            BR_GazeData gaze, System.Collections.Generic.IList<Point3d> points, BR_SimulationSettings s)
        {
            if (s == null) s = BR_SimulationSettings.Default;
            int agree = 0;
            var gazes = new[] { gaze };
            for (int i = 0; i < points.Count; i++)
            {
                bool truth = IsCovered(gaze, points[i]);
                var pr = BR_FieldSolver.EvaluatePoint(points[i], gazes, null, false, 0.0, s);
                bool pred = pr.RawForce > 0.0;
                if (truth == pred) agree++;
            }
            return points.Count == 0 ? 0.0 : (double)agree / points.Count;
        }
    }
}
