using System;
using System.Collections.Generic;
using System.Drawing;
using Grasshopper.Kernel;
using Rhino.Geometry;
using Rhino.Display;
using Panobticon.Core;

namespace Panobticon.Components
{
    /// <summary>
    /// ASYMMETRY = E - G, POWER = G - E.
    /// Pure arithmetic over the Exposure and Gaze fields (both already in [0,1]).
    ///   Asymmetry > 0 : watched-but-blind (panoptic subject position) — drawn red.
    ///   Asymmetry < 0 : sees-but-unseen   (observer position)         — drawn blue.
    /// Also emits per-point colors and the BR_AsymmetrySample list.
    /// </summary>
    public class C02_Asymmetry : GH_Component
    {
        public C02_Asymmetry()
          : base("Asymmetry", "Asym",
                 "Computes Asymmetry (E-G) and Power (G-E) from Exposure and Gaze fields.",
                 "PANOBTICON FIELD", "2_Formation") { }

        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddPointParameter("Points", "P", "Analysis points.", GH_ParamAccess.list);
            p.AddNumberParameter("Exposure", "E", "Exposure field [0,1].", GH_ParamAccess.list);
            p.AddNumberParameter("Gaze", "G", "Gaze field [0,1].", GH_ParamAccess.list);
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddNumberParameter("Asymmetry", "A", "E - G per point (>0 panoptic).", GH_ParamAccess.list);
            p.AddNumberParameter("Power", "Pw", "G - E per point (>0 observer-like).", GH_ParamAccess.list);
            p.AddColourParameter("Colors", "C", "Per-point color (red=watched, blue=watcher).", GH_ParamAccess.list);
            p.AddGenericParameter("Samples", "S", "BR_AsymmetrySample list.", GH_ParamAccess.list);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            var pts = new List<Point3d>();
            var E = new List<double>();
            var G = new List<double>();
            if (!DA.GetDataList(0, pts)) return;
            if (!DA.GetDataList(1, E)) return;
            if (!DA.GetDataList(2, G)) return;

            int n = Math.Min(pts.Count, Math.Min(E.Count, G.Count));
            var asym = new List<double>(n);
            var power = new List<double>(n);
            var cols = new List<Color>(n);
            var samples = new List<BR_AsymmetrySample>(n);

            for (int i = 0; i < n; i++)
            {
                double a = E[i] - G[i];      // -1 .. 1
                asym.Add(a);
                power.Add(-a);
                cols.Add(BipolarColor(a));
                samples.Add(new BR_AsymmetrySample(pts[i], E[i], G[i]));
            }

            DA.SetDataList(0, asym);
            DA.SetDataList(1, power);
            DA.SetDataList(2, cols);
            DA.SetDataList(3, samples);
        }

        /// <summary>Blue (negative / watcher) -> grey (0) -> red (positive / watched).</summary>
        private static Color BipolarColor(double a)
        {
            double t = Math.Max(-1.0, Math.Min(1.0, a));
            if (t >= 0)
            {
                int r = 150 + (int)(105 * t);
                int gb = (int)(150 * (1 - t));
                return Color.FromArgb(r, gb, gb);
            }
            else
            {
                double m = -t;
                int b = 150 + (int)(105 * m);
                int rg = (int)(150 * (1 - m));
                return Color.FromArgb(rg, rg, b);
            }
        }

        public override GH_Exposure Exposure => GH_Exposure.secondary;
        protected override System.Drawing.Bitmap Icon => null; // TODO: IconLoader.Get("asymmetry_icon")
        public override Guid ComponentGuid => new Guid("9F5A0003-A5E2-4B11-9C77-0F1E2D3C5103");
    }
}
