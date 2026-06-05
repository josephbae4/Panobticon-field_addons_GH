using System;
using System.Collections.Generic;
using Grasshopper.Kernel;
using Panobticon.Core;

namespace Panobticon.Components
{
    /// <summary>Compresses a pressure list into a single fitness penalty for optimizers (Galapagos/Wallacei).</summary>
    public class C02_FitnessBridge : GH_Component
    {
        public C02_FitnessBridge()
          : base("Fitness Bridge", "F-Bridge",
                 "Penalty = |mean exposure - target|. Minimize with an evolutionary solver.",
                 "PANOBTICON FIELD", "2_Formation") { }

        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddNumberParameter("Pressure List", "Pr", "Pressures from Power Analyst.", GH_ParamAccess.list);
            pManager.AddNumberParameter("Target Exposure", "Target", "Target mean exposure (e.g. 0.15).", GH_ParamAccess.item, 0.15);
        }

        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
            pManager.AddNumberParameter("Fitness Penalty", "Fit", "Absolute distance to target (minimize).", GH_ParamAccess.item);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            var pressures = new List<double>();
            double target = 0.15;
            if (!DA.GetDataList(0, pressures) || pressures.Count == 0) return;
            DA.GetData(1, ref target);

            double mean = BR_StatisticalMetrics.Mean(pressures);
            DA.SetData(0, Math.Abs(mean - target));
        }

        public override GH_Exposure Exposure => GH_Exposure.primary;
        protected override System.Drawing.Bitmap Icon => IconLoader.Get("fitnessbridge_icon");
        public override Guid ComponentGuid => new Guid("D88E045F-AE3A-4CBE-B693-6123C12ED56A");
    }
}
