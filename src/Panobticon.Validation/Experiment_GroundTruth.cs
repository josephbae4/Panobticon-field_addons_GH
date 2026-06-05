using System.Globalization;
using System.Text;
using System.Collections.Generic;
using Rhino.Geometry;
using Panobticon.Core;

namespace Panobticon.Validation
{
    /// <summary>
    /// Tests whether the model's coverage (raw force > 0) recovers the analytic
    /// FOV-cone ground truth in free space, across a range of FOV angles.
    /// </summary>
    public static class Experiment_GroundTruth
    {
        public static string Run()
        {
            var ci = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            sb.AppendLine("fov_deg,recovery_accuracy");

            var points = new List<Point3d>();
            for (int x = -10; x <= 10; x++)
                for (int y = -10; y <= 10; y++)
                    points.Add(new Point3d(x, y, 0));

            double[] fovs = { 30, 60, 90, 120, 180, 360 };
            var s = BR_SimulationSettings.Default;

            foreach (double fov in fovs)
            {
                var gaze = new BR_GazeData(new Point3d(0, 0, 0), new Vector3d(1, 0, 0), 1.0, 50.0, fov, 0.0);
                double acc = BR_GroundTruth.RecoveryAccuracy(gaze, points, s);
                sb.AppendLine(string.Format(ci, "{0},{1}", fov, acc));
            }
            return sb.ToString();
        }
    }
}
