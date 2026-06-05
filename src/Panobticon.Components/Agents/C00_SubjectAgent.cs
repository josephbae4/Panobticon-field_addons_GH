using System;
using System.Collections.Generic;
using Grasshopper.Kernel;
using Rhino.Geometry;
using Panobticon.Core;

namespace Panobticon.Components
{
    /// <summary>Assigns psychological tolerance (Eta) and behaviour to evaluation points.</summary>
    public class C00_SubjectAgent : GH_Component
    {
        public C00_SubjectAgent()
          : base("Subject Agent", "Sub-Agent",
                 "Assigns psychological tolerance and behaviour to spatial points.",
                 "PANOBTICON FIELD", "0_Agents") { }

        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddPointParameter("Sample Points", "P", "Points to evaluate.", GH_ParamAccess.list);
            pManager.AddNumberParameter("Tolerance (Eta)", "T", "Psychological threshold (lower = more sensitive).", GH_ParamAccess.list);
            pManager.AddIntegerParameter("Behavior Type", "B", "0 Static, 1 Dynamic (evades), 2 Target (attracts).", GH_ParamAccess.list);
            pManager[1].Optional = true;
            pManager[2].Optional = true;
        }

        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
            pManager.AddGenericParameter("Subject Data", "SD", "Subjects as BR_SubjectData.", GH_ParamAccess.list);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            var pts = new List<Point3d>();
            var tol = new List<double>();
            var beh = new List<int>();

            if (!DA.GetDataList(0, pts) || pts.Count == 0) return;
            DA.GetDataList(1, tol);
            DA.GetDataList(2, beh);

            if (tol.Count == 0) tol.Add(-5.0);
            if (beh.Count == 0) beh.Add(0);

            var list = new List<BR_SubjectData>(pts.Count);
            for (int i = 0; i < pts.Count; i++)
                list.Add(new BR_SubjectData(pts[i], tol[i % tol.Count], beh[i % beh.Count]));

            DA.SetDataList(0, list);
        }

        public override GH_Exposure Exposure => GH_Exposure.primary;
        protected override System.Drawing.Bitmap Icon => IconLoader.Get("subjectagent_icon");
        public override Guid ComponentGuid => new Guid("1EE98519-E04B-4ED6-B086-E21758789CDE");
    }
}
