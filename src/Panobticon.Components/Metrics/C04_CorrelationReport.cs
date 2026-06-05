using System;
using System.Collections.Generic;
using Grasshopper.Kernel;
using Panobticon.Core;

namespace Panobticon.Components
{
    /// <summary>Correlates the gaze field against a baseline (r, r^2) and emits paired scatter data.</summary>
    public class C04_CorrelationReport : GH_Component
    {
        public C04_CorrelationReport()
          : base("Correlation Report", "Corr",
                 "Pearson r and r^2 between the gaze field and a baseline measure.",
                 "PANOBTICON FIELD", "4_Metrics") { }

        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddNumberParameter("Field", "X", "Panobticon pressure (or any series X).", GH_ParamAccess.list);
            pManager.AddNumberParameter("Baseline", "Y", "Baseline measure (isovist, viewshed, VGA).", GH_ParamAccess.list);
        }

        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
            pManager.AddNumberParameter("Pearson r", "r", "Correlation coefficient.", GH_ParamAccess.item);
            pManager.AddNumberParameter("R Squared", "r2", "Coefficient of determination.", GH_ParamAccess.item);
            pManager.AddTextParameter("Summary", "S", "One-line summary.", GH_ParamAccess.item);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            var x = new List<double>();
            var y = new List<double>();
            if (!DA.GetDataList(0, x)) return;
            if (!DA.GetDataList(1, y)) return;

            if (x.Count != y.Count || x.Count < 2)
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "X and Y must be equal length (>= 2).");
                return;
            }

            double r = BR_StatisticalMetrics.Pearson(x, y);
            double r2 = r * r;

            DA.SetData(0, r);
            DA.SetData(1, r2);
            DA.SetData(2, "n=" + x.Count + "  r=" + r.ToString("F4") + "  r2=" + r2.ToString("F4"));
        }

        public override GH_Exposure Exposure => GH_Exposure.primary;
        protected override System.Drawing.Bitmap Icon => IconLoader.Get("correlationreport_icon");
        public override Guid ComponentGuid => new Guid("C0404004-4444-4A04-9004-A1B2C3D40004");
    }
}
