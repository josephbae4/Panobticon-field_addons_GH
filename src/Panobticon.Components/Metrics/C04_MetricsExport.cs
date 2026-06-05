using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Grasshopper.Kernel;
using Rhino.Geometry;
using Panobticon.Core;

namespace Panobticon.Components
{
    /// <summary>Computes summary metrics and writes a reproducible per-point CSV for the paper's tables/figures.</summary>
    public class C04_MetricsExport : GH_Component
    {
        public C04_MetricsExport()
          : base("Metrics Export", "M-Export",
                 "Summary metrics + optional CSV export of the field for analysis.",
                 "PANOBTICON FIELD", "4_Metrics") { }

        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddPointParameter("Points", "P", "Evaluated points.", GH_ParamAccess.list);
            pManager.AddNumberParameter("Pressure", "Pr", "Pressure values.", GH_ParamAccess.list);
            pManager.AddNumberParameter("Threshold", "Th", "Coverage threshold.", GH_ParamAccess.item, 0.5);
            pManager.AddTextParameter("CSV Path", "F", "Optional file path to write a CSV.", GH_ParamAccess.item);
            pManager.AddBooleanParameter("Write", "W", "Set true to write the CSV.", GH_ParamAccess.item, false);
            pManager[3].Optional = true;
        }

        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
            pManager.AddNumberParameter("Mean", "mu", "Mean pressure.", GH_ParamAccess.item);
            pManager.AddNumberParameter("Variance", "s2", "Variance.", GH_ParamAccess.item);
            pManager.AddNumberParameter("Gini", "G", "Gini inequality.", GH_ParamAccess.item);
            pManager.AddNumberParameter("Coverage", "Cov", "Fraction >= threshold.", GH_ParamAccess.item);
            pManager.AddTextParameter("Status", "S", "Export status.", GH_ParamAccess.item);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            var pts = new List<Point3d>();
            var pressures = new List<double>();
            double threshold = 0.5; string path = null; bool write = false;

            if (!DA.GetDataList(0, pts)) return;
            if (!DA.GetDataList(1, pressures)) return;
            DA.GetData(2, ref threshold);
            DA.GetData(3, ref path);
            DA.GetData(4, ref write);

            if (pressures.Count == 0 || pts.Count != pressures.Count)
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Points and Pressure must be equal length and non-empty.");
                return;
            }

            double mean = BR_StatisticalMetrics.Mean(pressures);
            double variance = BR_StatisticalMetrics.Variance(pressures);
            double gini = BR_StatisticalMetrics.Gini(pressures);
            double coverage = BR_StatisticalMetrics.Coverage(pressures, threshold);

            string status = "metrics computed (not written)";
            if (write && !string.IsNullOrWhiteSpace(path))
            {
                try
                {
                    var ci = CultureInfo.InvariantCulture;
                    var sb = new StringBuilder();
                    sb.AppendLine("index,x,y,z,pressure");
                    for (int i = 0; i < pts.Count; i++)
                        sb.AppendLine(string.Format(ci, "{0},{1},{2},{3},{4}",
                            i, pts[i].X, pts[i].Y, pts[i].Z, pressures[i]));
                    File.WriteAllText(path, sb.ToString());
                    status = "wrote " + pts.Count + " rows to " + path;
                }
                catch (Exception ex) { status = "ERROR: " + ex.Message; }
            }

            DA.SetData(0, mean);
            DA.SetData(1, variance);
            DA.SetData(2, gini);
            DA.SetData(3, coverage);
            DA.SetData(4, status);
        }

        public override GH_Exposure Exposure => GH_Exposure.primary;
        protected override System.Drawing.Bitmap Icon => IconLoader.Get("metricsexport_icon");
        public override Guid ComponentGuid => new Guid("C0401001-1111-4A01-9001-A1B2C3D40001");
    }
}
