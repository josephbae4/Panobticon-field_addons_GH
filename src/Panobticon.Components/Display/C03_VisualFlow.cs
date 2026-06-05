using System;
using System.Collections.Generic;
using System.Drawing;
using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Panobticon.Components
{
    /// <summary>Visualizes the field as vector lines and a blue->red pressure gradient.</summary>
    public class C03_VisualFlow : GH_Component
    {
        public C03_VisualFlow()
          : base("Visual Flow", "V-Flow",
                 "Draws flow lines and pressure-based colors.",
                 "PANOBTICON FIELD", "3_Display") { }

        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddPointParameter("Points", "P", "Sample points.", GH_ParamAccess.list);
            pManager.AddVectorParameter("Vectors", "V", "Resultant vectors.", GH_ParamAccess.list);
            pManager.AddNumberParameter("Pressure", "Pr", "Pressure values.", GH_ParamAccess.list);
            pManager.AddNumberParameter("Vector Scale", "S", "Line scale.", GH_ParamAccess.item, 1.0);
            pManager[1].Optional = true;
        }

        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
            pManager.AddLineParameter("Flow Lines", "L", "Vector lines.", GH_ParamAccess.list);
            pManager.AddColourParameter("Pressure Colors", "C", "Gradient colors.", GH_ParamAccess.list);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            var pts = new List<Point3d>();
            var vecs = new List<Vector3d>();
            var pressures = new List<double>();
            double scale = 1.0;

            if (!DA.GetDataList(0, pts)) return;
            DA.GetDataList(1, vecs);
            if (!DA.GetDataList(2, pressures)) return;
            DA.GetData(3, ref scale);

            if (pressures.Count != pts.Count)
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Points and Pressure lists must match in length.");
                return;
            }

            double minP = double.MaxValue, maxP = double.MinValue;
            foreach (double p in pressures) { if (p < minP) minP = p; if (p > maxP) maxP = p; }

            var lines = new List<Line>();
            var colors = new List<Color>();
            for (int i = 0; i < pts.Count; i++)
            {
                if (vecs.Count == pts.Count)
                    lines.Add(new Line(pts[i], pts[i] + vecs[i] * scale));

                double norm = (maxP - minP) < 1e-12 ? 0.0 : (pressures[i] - minP) / (maxP - minP);
                int r = (int)(norm * 255);
                int b = (int)((1 - norm) * 255);
                colors.Add(Color.FromArgb(255, r, 0, b));
            }

            DA.SetDataList(0, lines);
            DA.SetDataList(1, colors);
        }

        public override GH_Exposure Exposure => GH_Exposure.primary;
        protected override System.Drawing.Bitmap Icon => IconLoader.Get("visualflow_icon");
        public override Guid ComponentGuid => new Guid("77069A81-B2F6-49EA-9410-11F554B0E4DB");
    }
}
