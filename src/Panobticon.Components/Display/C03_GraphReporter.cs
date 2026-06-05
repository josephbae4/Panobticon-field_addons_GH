using System;
using System.Collections.Generic;
using Grasshopper.Kernel;
using Rhino.Geometry;
using Panobticon.Core;

namespace Panobticon.Components
{
    /// <summary>Reports summary statistics, classifies exposed/hidden zones, and a fitness score.</summary>
    public class C03_GraphReporter : GH_Component
    {
        public C03_GraphReporter()
          : base("Graph Reporter", "G-Report",
                 "Outputs statistics, exposed/hidden zones and a fitness score.",
                 "PANOBTICON FIELD", "3_Display") { }

        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddPointParameter("Points", "P", "Evaluated points.", GH_ParamAccess.list);
            pManager.AddNumberParameter("Pressure", "Pr", "Pressure values.", GH_ParamAccess.list);
            pManager.AddNumberParameter("Threshold", "Th", "Exposure threshold (0..1).", GH_ParamAccess.item, 0.5);
            pManager.AddNumberParameter("Target Variance", "TV", "Target variance for fitness.", GH_ParamAccess.item, 0.0);
        }

        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
            pManager.AddTextParameter("Statistics", "Stat", "Summary string.", GH_ParamAccess.item);
            pManager.AddPointParameter("Exposed Zones", "E", "Points above threshold.", GH_ParamAccess.list);
            pManager.AddPointParameter("Hidden Zones", "H", "Points below threshold.", GH_ParamAccess.list);
            pManager.AddNumberParameter("Fitness Score", "Fit", "Variance-matching fitness (maximize).", GH_ParamAccess.item);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            var pts = new List<Point3d>();
            var pressures = new List<double>();
            double threshold = 0.5, targetVar = 0.0;

            if (!DA.GetDataList(0, pts)) return;
            if (!DA.GetDataList(1, pressures)) return;
            DA.GetData(2, ref threshold);
            DA.GetData(3, ref targetVar);

            if (pressures.Count == 0 || pts.Count != pressures.Count)
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Points and Pressure must be non-empty and equal length.");
                return;
            }

            double mean = BR_StatisticalMetrics.Mean(pressures);
            double variance = BR_StatisticalMetrics.Variance(pressures);
            double stdDev = Math.Sqrt(variance);
            double gini = BR_StatisticalMetrics.Gini(pressures);
            double coverage = BR_StatisticalMetrics.Coverage(pressures, threshold);

            double eps = 1e-4;
            double fitness = 1.0 / (Math.Abs(variance - targetVar) + eps);

            var exposed = new List<Point3d>();
            var hidden = new List<Point3d>();
            for (int i = 0; i < pts.Count; i++)
                (pressures[i] >= threshold ? exposed : hidden).Add(pts[i]);

            string report =
                "--- PANOBTICON FIELD REPORT ---\n" +
                "Total Points: " + pts.Count + "\n" +
                "Mean (mu): " + mean.ToString("F4") + "\n" +
                "Variance (s2): " + variance.ToString("F4") + "\n" +
                "Std Dev (s): " + stdDev.ToString("F4") + "\n" +
                "Gini: " + gini.ToString("F4") + "\n" +
                "Coverage >= Th: " + (coverage * 100).ToString("F1") + "%\n" +
                "-------------------------------\n" +
                "Fitness Score: " + fitness.ToString("F2") + "\n" +
                "Exposed: " + exposed.Count + "  Hidden: " + hidden.Count;

            DA.SetData(0, report);
            DA.SetDataList(1, exposed);
            DA.SetDataList(2, hidden);
            DA.SetData(3, fitness);
        }

        public override GH_Exposure Exposure => GH_Exposure.primary;
        protected override System.Drawing.Bitmap Icon => IconLoader.Get("graphreporter_icon");
        public override Guid ComponentGuid => new Guid("B3BE59B5-C01A-4B4E-84B7-83B68646A26A");
    }
}
