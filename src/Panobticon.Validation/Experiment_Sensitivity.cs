using System.Globalization;
using System.Text;
using Rhino.Geometry;
using Panobticon.Core;
using System.Collections.Generic;

namespace Panobticon.Validation
{
    /// <summary>
    /// Sweeps the key parameters (beta, gain) and records mean/variance/Gini of the
    /// field over a fixed sample grid. Demonstrates stability and the effect of gain.
    /// </summary>
    public static class Experiment_Sensitivity
    {
        public static string Run()
        {
            var ci = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            sb.AppendLine("beta,gain,mean,variance,gini");

            // Fixed scene: one observer, planar 20x20 grid, no obstacles.
            var gaze = new BR_GazeData(new Point3d(0, 0, 5), new Vector3d(0, 0, -1), 1.0, 100.0, 360.0, 0.0);
            var gazes = new List<BR_GazeData> { gaze };

            var points = new List<Point3d>();
            for (int x = -10; x <= 10; x++)
                for (int y = -10; y <= 10; y++)
                    points.Add(new Point3d(x, y, 0));

            double[] betas = { 0.0, 0.5, 1.0, 2.0 };
            double[] gains = { 0.5, 1.0, 2.0, 5.0 };

            foreach (double beta in betas)
                foreach (double gain in gains)
                {
                    var g = gaze; g.Beta = beta;
                    var gl = new List<BR_GazeData> { g };
                    var s = BR_SimulationSettings.Default;
                    s.SigmoidGain = gain;

                    var pressures = new List<double>();
                    foreach (Point3d p in points)
                    {
                        var pr = BR_FieldSolver.EvaluatePoint(p, gl, null, false, 0.0, s);
                        pressures.Add(BR_PhysicsEngine.CalculatePsychologicalPressure(pr.RawForce, 0.0, s));
                    }

                    sb.AppendLine(string.Format(ci, "{0},{1},{2},{3},{4}",
                        beta, gain,
                        BR_StatisticalMetrics.Mean(pressures),
                        BR_StatisticalMetrics.Variance(pressures),
                        BR_StatisticalMetrics.Gini(pressures)));
                }

            return sb.ToString();
        }
    }
}
