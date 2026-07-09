using System;
using System.Collections.Generic;
using GH_IO.Serialization;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Types;
using Rhino.Geometry;
using Panobticon.Core;

namespace Panobticon.Components
{
    /// <summary>
    /// GAZE field G(p): how much each point can SEE THE OBSERVERS BACK.
    /// Direction: point -> observer (no FOV — the subject can look any way).
    /// Three modes via left-click tabs on the component body:
    ///   0 Geometric — optical visibility weighted by apparent angular size (size/d), occlusion-aware.
    ///   1 Cognitive — pure distance awareness exp(-d / cognRange), ignores occlusion.
    ///   2 Blend     — geometric mean  Geo^alpha * Cog^(1-alpha)   (alpha input active only here).
    /// Output normalized to [0,1].
    /// </summary>
    public class C01_Gaze : GH_Component
    {
        public int Mode = 2; // 0 Geo, 1 Cog, 2 Blend
        public static readonly string[] ModeLabels = { "Geo", "Cog", "Blend" };

        public C01_Gaze()
          : base("Gaze", "Gaze",
                 "Gaze field G(p): how much each point can see the observers back (point->observer). Left-click tabs switch mode.",
                 "PANOBTICON FIELD", "1_Field") { }

        public override void CreateAttributes()
        {
            m_attributes = new GazeAttributes(this);
        }

        public void SetMode(int m)
        {
            if (m < 0) m = 0; if (m > 2) m = 2;
            if (Mode == m) return;
            RecordUndoEvent("Gaze Mode");
            Mode = m;
            ExpireSolution(true);
        }

        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddPointParameter("Points",    "P", "Analysis points.",                              GH_ParamAccess.list);
            p.AddPointParameter("Observers", "O", "Observer (CCTV) positions.",                    GH_ParamAccess.list);
            p.AddGeometryParameter("Obstacles","X","Occluding geometry (used by Geometric/Blend).",GH_ParamAccess.list);
            p.AddGenericParameter("Settings","S",  "Panobticon settings (optional, else default).", GH_ParamAccess.item);
            p[2].Optional = true;
            p[3].Optional = true;
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddNumberParameter("Gaze", "G", "Normalized gaze value per point [0,1].", GH_ParamAccess.list);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            var pts = new List<Point3d>();
            var obs = new List<Point3d>();
            var obstaclesRaw = new List<IGH_Goo>();
            GH_PanobticonSettings sg = null;

            if (!DA.GetDataList(0, pts)) return;
            if (!DA.GetDataList(1, obs)) return;
            DA.GetDataList(2, obstaclesRaw);
            DA.GetData(3, ref sg);
            var S = sg?.Value ?? Panobticon.Core.BR_PanobticonSettings.Default;
            double range = S.Range, size = S.ObsSize, alpha = S.Alpha;
            if (range <= 0) range = 30.0;
            if (alpha < 0) alpha = 0; if (alpha > 1) alpha = 1;

            var obstacles = AsymUtil.ToGeometry(obstaclesRaw);
            var accel = Panobticon.Core.BR_SpatialAccelerator.GetOrCreate(obstacles);
            int n = pts.Count;

            // Geometric raw (apparent angular size, occlusion-aware)
            double[] geoRaw = new double[n];
            // Cognitive raw (distance awareness, no occlusion)
            double[] cogRaw = new double[n];

            bool needGeo = (Mode == 0 || Mode == 2);
            bool needCog = (Mode == 1 || Mode == 2);

            for (int i = 0; i < n; i++)
            {
                double gs = 0.0, cs = 0.0;
                for (int j = 0; j < obs.Count; j++)
                {
                    double d = pts[i].DistanceTo(obs[j]);
                    if (d > range) continue;
                    if (d < 1e-9) { gs += 1.0; cs += 1.0; continue; }

                    if (needGeo)
                    {
                        double vis = AsymUtil.Visibility(pts[i], obs[j], obstacles, accel);
                        if (vis > 0.0) gs += vis * (size / d); // apparent angular size
                    }
                    if (needCog)
                        cs += Math.Exp(-d / range); // distance awareness
                }
                geoRaw[i] = gs;
                cogRaw[i] = cs;
            }

            List<double> geoN = needGeo ? AsymUtil.Normalize(geoRaw) : null;
            List<double> cogN = needCog ? AsymUtil.Normalize(cogRaw) : null;

            var outG = new List<double>(n);
            for (int i = 0; i < n; i++)
            {
                double g;
                if (Mode == 0) g = geoN[i];
                else if (Mode == 1) g = cogN[i];
                else // Blend: geometric mean Geo^alpha * Cog^(1-alpha)
                    g = Math.Pow(Math.Max(geoN[i], 0.0), alpha) * Math.Pow(Math.Max(cogN[i], 0.0), 1.0 - alpha);
                outG.Add(g);
            }

            DA.SetDataList(0, outG);
        }

        // persist mode across file save/open
        public override bool Write(GH_IWriter writer)
        {
            writer.SetInt32("GazeMode", Mode);
            return base.Write(writer);
        }
        public override bool Read(GH_IReader reader)
        {
            if (reader.ItemExists("GazeMode")) Mode = reader.GetInt32("GazeMode");
            return base.Read(reader);
        }

        public override GH_Exposure Exposure => GH_Exposure.primary;
        protected override System.Drawing.Bitmap Icon => null; // TODO: IconLoader.Get("gaze_icon")
        public override Guid ComponentGuid => new Guid("9F5A0002-A5E2-4B11-9C77-0F1E2D3C5102");
    }
}
