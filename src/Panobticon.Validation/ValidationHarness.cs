using System;
using System.IO;

namespace Panobticon.Validation
{
    /// <summary>Orchestrates the experiment suite and centralizes CSV output.</summary>
    public class ValidationHarness
    {
        private readonly string _outDir;

        public ValidationHarness(string outDir)
        {
            _outDir = outDir;
            Directory.CreateDirectory(_outDir);
        }

        public void RunSensitivity()
        {
            Console.WriteLine("[1/3] Sensitivity sweep ...");
            string csv = Experiment_Sensitivity.Run();
            Write("sensitivity.csv", csv);
        }

        public void RunGroundTruth()
        {
            Console.WriteLine("[2/3] Ground-truth recovery ...");
            string csv = Experiment_GroundTruth.Run();
            Write("groundtruth.csv", csv);
        }

        public void RunPerformance()
        {
            Console.WriteLine("[3/3] Performance benchmark ...");
            string csv = Experiment_Performance.Run();
            Write("performance.csv", csv);
        }

        private void Write(string name, string content)
        {
            string path = Path.Combine(_outDir, name);
            File.WriteAllText(path, content);
            Console.WriteLine("  -> " + path);
        }
    }
}
