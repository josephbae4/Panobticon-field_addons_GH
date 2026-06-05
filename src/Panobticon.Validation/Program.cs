using System;
using System.Runtime.CompilerServices;

namespace Panobticon.Validation
{
    /// <summary>
    /// Headless validation harness.
    /// RhinoCore() spins up an in-process Rhino 8 so RhinoCommon geometry works
    /// without the full Rhino UI. Run experiments and write CSVs.
    /// Usage: Panobticon.Validation.exe [sensitivity|groundtruth|performance|all] [outDir]
    /// </summary>
    public static class Program
    {
        [STAThread]
        public static int Main(string[] args)
        {
            // RhinoCore constructor bootstraps Rhino.Inside — no separate
            // Initialize() call needed in Rhino 8's in-process API.
            return Run(args);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static int Run(string[] args)
        {
            string mode   = args.Length > 0 ? args[0].ToLowerInvariant() : "all";
            string outDir = args.Length > 1 ? args[1] : Environment.CurrentDirectory;

            try
            {
                using (new Rhino.Runtime.InProcess.RhinoCore())
                {
                    var harness = new ValidationHarness(outDir);
                    if (mode == "sensitivity" || mode == "all") harness.RunSensitivity();
                    if (mode == "groundtruth"  || mode == "all") harness.RunGroundTruth();
                    if (mode == "performance"  || mode == "all") harness.RunPerformance();
                }
                Console.WriteLine("Done. CSVs written to: " + outDir);
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("FAILED: " + ex);
                return 1;
            }
        }
    }
}
