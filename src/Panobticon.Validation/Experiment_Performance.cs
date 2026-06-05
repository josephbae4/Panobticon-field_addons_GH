using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Collections.Generic;
using Rhino.Geometry;
using Panobticon.Core;

namespace Panobticon.Validation
{
    /// <summary>
    /// Benchmarks the solver runtime versus grid size and observer count, comparing
    /// serial and parallel execution. Produces the paper's performance table.
    /// </summary>
    public static class Experiment_Performance
    {
        public static string Run()
        {
            var ci = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            sb.AppendLine("grid_n,observers,serial_ms,parallel_ms,speedup");

            int[] grids = { 20, 40, 80 };       // grid_n x grid_n subjects
            int[] obsCounts = { 1, 4, 16 };
            var s = BR_SimulationSettings.Default;

            foreach (int gn in grids)
                foreach (int oc in obsCounts)
                {
                    var subjects = new List<BR_SubjectData>();
                    for (int x = 0; x < gn; x++)
                        for (int y = 0; y < gn; y++)
                            subjects.Add(new BR_SubjectData(new Point3d(x, y, 0), -5.0, 1));

                    var gazes = new List<BR_GazeData>();
                    for (int i = 0; i < oc; i++)
                        gazes.Add(new BR_GazeData(new Point3d(i * 3, 0, 5), new Vector3d(0, 0, -1), 1.0, 200.0, 360.0, 0.0));

                    var sw = Stopwatch.StartNew();
                    BR_FieldSolver.SolveField(subjects, gazes, null, false, 0.0, s, parallel: false);
                    sw.Stop(); long serial = sw.ElapsedMilliseconds;

                    sw.Restart();
                    BR_FieldSolver.SolveField(subjects, gazes, null, false, 0.0, s, parallel: true);
                    sw.Stop(); long par = sw.ElapsedMilliseconds;

                    double speedup = par > 0 ? (double)serial / par : 0;
                    sb.AppendLine(string.Format(ci, "{0},{1},{2},{3},{4}", gn, oc, serial, par, speedup));
                }

            return sb.ToString();
        }
    }
}
