using System;
using System.Collections.Generic;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Data;
using Grasshopper.Kernel.Types;
using Rhino.Geometry;
using Panobticon.Core;

namespace Panobticon.Components
{
    /// <summary>
    /// DYNAMIC EXPOSURE (3a): time-resolved exposure of a patrol over the cycle.
    /// Beyond the averaged TemporalSim, this exposes the per-slice series and the
    /// dynamic measures — cumulative exposure, longest temporal blind interval,
    /// flicker frequency — that static analysis cannot produce.
    /// </summary>
    public class C01_DynamicExposure : GH_Component
    {
        public C01_DynamicExposure()
          : base("Dynamic Exposure", "DynExp",
                 "Time-resolved exposure E(p,t) of a patrol: cumulative, temporal blind interval, flicker.",
                 "PANOBTICON FIELD", "1_Field") { }

        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddCurveParameter("Patrol Path",   "C",  "Curve the observer follows.",                    GH_ParamAccess.item);
            p.AddPointParameter("Sample Points", "P",  "Points to analyze.",                             GH_ParamAccess.list);
            p.AddIntegerParameter("Time Steps",  "N",  "Number of time slices.",                         GH_ParamAccess.item, 24);
            p.AddNumberParameter("Power",        "Pw", "Observer power.",                                GH_ParamAccess.item, 1.0);
            p.AddPointParameter("Look At",       "L",  "Optional fixed target the observer faces.",      GH_ParamAccess.item);
            p.AddGeometryParameter("Obstacles",  "X",  "Blocking geometry.",                             GH_ParamAccess.list);
            p.AddGenericParameter("Settings",    "S",  "Panobticon settings (optional, else default).",  GH_ParamAccess.item);
            p[4].Optional = true;
            p[5].Optional = true;
            p[6].Optional = true;
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddNumberParameter("Cumulative", "Cu", "Total exposure over the cycle per point.", GH_ParamAccess.list);
            p.AddNumberParameter("Longest Blind", "LB", "Longest consecutive unseen interval (slices) per point.", GH_ParamAccess.list);
            p.AddNumberParameter("Flicker", "Fl", "Number of exposure on/off transitions per point.", GH_ParamAccess.list);
            p.AddNumberParameter("First Seen", "FS", "First slice index the point is seen (-1 = never).", GH_ParamAccess.list);
            p.AddNumberParameter("Time Series", "TS", "E(p,t) tree: one branch per point, items = slices.", GH_ParamAccess.tree);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            Curve path = null;
            var pts = new List<Point3d>();
            int steps = 24;
            double power = 1.0;
            Point3d look = Point3d.Unset;
            var obstaclesRaw = new List<IGH_Goo>();
            GH_PanobticonSettings sg = null;

            if (!DA.GetData(0, ref path) || path == null) return;
            if (!DA.GetDataList(1, pts)) return;
            DA.GetData(2, ref steps);
            DA.GetData(3, ref power);
            DA.GetData(4, ref look);
            DA.GetDataList(5, obstaclesRaw);
            DA.GetData(6, ref sg);
            if (pts.Count == 0) return;

            var S = sg?.Value ?? Panobticon.Core.BR_PanobticonSettings.Default;
            double maxDist = S.Range, fov = S.FOV, threshold = S.Threshold;
            Point3d? lookAt = look != Point3d.Unset ? look : (Point3d?)null;
            var obstacles = AsymUtil.ToGeometry(obstaclesRaw);

            BR_TemporalSeries series = BR_TemporalIntegrator.TimeSeriesExposure(
                pts, path, steps, power, maxDist, fov, 0.0, lookAt,
                null, obstacles, false, 0.5, threshold, BR_SimulationSettings.Default);

            DA.SetDataList(0, new List<double>(series.Cumulative));
            DA.SetDataList(1, new List<double>(series.LongestBlind));
            DA.SetDataList(2, new List<double>(series.Flicker));
            DA.SetDataList(3, new List<double>(series.FirstSeen));

            var tree = new GH_Structure<GH_Number>();
            for (int i = 0; i < series.Exposure.Length; i++)
            {
                var path_i = new GH_Path(i);
                for (int k = 0; k < series.Exposure[i].Length; k++)
                    tree.Append(new GH_Number(series.Exposure[i][k]), path_i);
            }
            DA.SetDataTree(4, tree);
        }

        public override GH_Exposure Exposure => GH_Exposure.primary;
        protected override System.Drawing.Bitmap Icon => null; // TODO: IconLoader.Get("dynexp_icon")
        public override Guid ComponentGuid => new Guid("9F5A0004-A5E2-4B11-9C77-0F1E2D3C5104");
    }
}
