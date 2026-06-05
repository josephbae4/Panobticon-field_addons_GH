using System;
using System.Collections.Generic;
using Grasshopper.Kernel;
using Rhino.Geometry;
using Panobticon.Core;

namespace Panobticon.Components
{
    /// <summary>Simplified Visibility Graph Analysis: per-point visual connectivity / integration.</summary>
    public class C04_BaselineVGA : GH_Component
    {
        public C04_BaselineVGA()
          : base("Baseline VGA", "B-VGA",
                 "Visual connectivity and normalized integration (VGA-style baseline).",
                 "PANOBTICON FIELD", "4_Metrics") { }

        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddPointParameter("Points", "P", "Analysis points.", GH_ParamAccess.list);
            pManager.AddGeometryParameter("Obstacles", "O", "Blocking geometry.", GH_ParamAccess.list);
            pManager[1].Optional = true;
        }

        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
            pManager.AddIntegerParameter("Connectivity", "C", "Mutually visible peer count.", GH_ParamAccess.list);
            pManager.AddNumberParameter("Integration", "I", "Connectivity normalized to [0,1].", GH_ParamAccess.list);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            var pts = new List<Point3d>();
            var obstacles = new List<GeometryBase>();
            if (!DA.GetDataList(0, pts)) return;
            DA.GetDataList(1, obstacles);

            if (pts.Count > 2000)
                AddRuntimeMessage(GH_RuntimeMessageLevel.Warning,
                    "VGA is O(n^2); " + pts.Count + " points may be slow.");

            var s = BR_SimulationSettings.Default;
            int[] conn = BR_VisibilityGraph.Connectivity(pts, obstacles, s);
            double[] integ = BR_VisibilityGraph.NormalizedIntegration(pts, obstacles, s);

            DA.SetDataList(0, new List<int>(conn));
            DA.SetDataList(1, new List<double>(integ));
        }

        public override GH_Exposure Exposure => GH_Exposure.primary;
        protected override System.Drawing.Bitmap Icon => IconLoader.Get("baselinevga_icon");
        public override Guid ComponentGuid => new Guid("C0403003-3333-4A03-9003-A1B2C3D40003");
    }
}
