using System;
using System.Collections.Generic;
using GH_IO.Serialization;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Data;
using Grasshopper.Kernel.Types;
using Rhino.Geometry;
using Panobticon.Core;

namespace Panobticon.Components
{
    /// <summary>
    /// DYNAMIC GAZE (3b): time-resolved G(p,t) — how much each point can see the
    /// moving observer back at each slice. Left-click tabs switch mode [Geo][Cog][Blend],
    /// reusing the GazeAttributes UI (DynamicGazeAttributes wraps it).
    /// </summary>
    public class C01_DynamicGaze : GH_Component
    {
        public int Mode = 2; // 0 Geo, 1 Cog, 2 Blend
        public static readonly string[] ModeLabels = { "Geo", "Cog", "Blend" };

        public C01_DynamicGaze()
          : base("Dynamic Gaze", "DynGaze",
                 "Time-resolved gaze G(p,t): how much each point sees the moving observer back. Left-click tabs switch mode.",
                 "PANOBTICON FIELD", "1_Field") { }

        public override void CreateAttributes()
        {
            m_attributes = new DynamicGazeAttributes(this);
        }

        public void SetMode(int m)
        {
            if (m < 0) m = 0; if (m > 2) m = 2;
            if (Mode == m) return;
            RecordUndoEvent("Dynamic Gaze Mode");
            Mode = m;
            ExpireSolution(true);
        }

        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddCurveParameter("Patrol Path",   "C", "Curve the observer follows.",                    GH_ParamAccess.item);
            p.AddPointParameter("Sample Points", "P", "Points to analyze.",                             GH_ParamAccess.list);
            p.AddIntegerParameter("Time Steps",  "N", "Number of time slices.",                         GH_ParamAccess.item, 24);
            p.AddGeometryParameter("Obstacles",  "X", "Blocking geometry (Geometric/Blend).",           GH_ParamAccess.list);
            p.AddGenericParameter("Settings",    "S", "Panobticon settings (optional, else default).",  GH_ParamAccess.item);
            p[3].Optional = true;
            p[4].Optional = true;
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddNumberParameter("Gaze Cumulative", "Gc", "Total gaze over the cycle per point.", GH_ParamAccess.list);
            p.AddNumberParameter("Gaze Series", "GS", "G(p,t) tree: one branch per point, items = slices.", GH_ParamAccess.tree);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            Curve path = null;
            var pts = new List<Point3d>();
            int steps = 24;
            var obstaclesRaw = new List<IGH_Goo>();
            GH_PanobticonSettings sg = null;

            if (!DA.GetData(0, ref path) || path == null) return;
            if (!DA.GetDataList(1, pts)) return;
            DA.GetData(2, ref steps);
            DA.GetDataList(3, obstaclesRaw);
            DA.GetData(4, ref sg);
            if (pts.Count == 0) return;

            var S = sg?.Value ?? Panobticon.Core.BR_PanobticonSettings.Default;
            double range = S.Range, size = S.ObsSize, alpha = S.Alpha;
            var obstacles = AsymUtil.ToGeometry(obstaclesRaw);
            var accel = Panobticon.Core.BR_SpatialAccelerator.GetOrCreate(obstacles);

            double[][] g = BR_TemporalIntegrator.TimeSeriesGaze(
                pts, path, steps, range, size, Mode, alpha, null, obstacles, accel);

            var cumulative = new List<double>(pts.Count);
            var tree = new GH_Structure<GH_Number>();
            for (int i = 0; i < g.Length; i++)
            {
                double sum = 0.0;
                var path_i = new GH_Path(i);
                for (int k = 0; k < g[i].Length; k++)
                {
                    sum += g[i][k];
                    tree.Append(new GH_Number(g[i][k]), path_i);
                }
                cumulative.Add(sum);
            }

            DA.SetDataList(0, cumulative);
            DA.SetDataTree(1, tree);
        }

        public override bool Write(GH_IWriter writer)
        {
            writer.SetInt32("DynGazeMode", Mode);
            return base.Write(writer);
        }
        public override bool Read(GH_IReader reader)
        {
            if (reader.ItemExists("DynGazeMode")) Mode = reader.GetInt32("DynGazeMode");
            return base.Read(reader);
        }

        public override GH_Exposure Exposure => GH_Exposure.primary;
        protected override System.Drawing.Bitmap Icon => null; // TODO: IconLoader.Get("dyngaze_icon")
        public override Guid ComponentGuid => new Guid("9F5A0005-A5E2-4B11-9C77-0F1E2D3C5105");
    }
}
