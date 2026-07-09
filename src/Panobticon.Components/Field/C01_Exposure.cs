using System;
using System.Collections.Generic;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Types;
using Rhino.Geometry;
using Panobticon.Core;

namespace Panobticon.Components
{
    /// <summary>
    /// EXPOSURE field E(p): how strongly each analysis point is SEEN by the observers.
    /// Direction: observer -> point. Respects observer FOV cone and occlusion.
    /// Always geometric (being-seen is an optical fact). Output normalized to [0,1].
    /// </summary>
    public class C01_Exposure : GH_Component
    {
        public C01_Exposure()
          : base("Exposure", "Expose",
                 "Exposure field E(p): how much each point is seen by observers (observer->point, with FOV + occlusion).",
                 "PANOBTICON FIELD", "1_Field") { }

        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddPointParameter("Points",     "P", "Analysis points.",                               GH_ParamAccess.list);
            p.AddPointParameter("Observers",  "O", "Observer (CCTV) positions.",                     GH_ParamAccess.list);
            p.AddVectorParameter("Directions","D", "Observer look directions (optional; omni if empty).", GH_ParamAccess.list);
            p.AddGeometryParameter("Obstacles","X","Occluding geometry (optional).",                 GH_ParamAccess.list);
            p.AddGenericParameter("Settings", "S", "Panobticon settings (optional, else default).",  GH_ParamAccess.item);
            p[2].Optional = true;
            p[3].Optional = true;
            p[4].Optional = true;
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddNumberParameter("Exposure", "E", "Normalized exposure value per point [0,1].", GH_ParamAccess.list);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            var pts = new List<Point3d>();
            var obs = new List<Point3d>();
            var dirs = new List<Vector3d>();
            var obstaclesRaw = new List<IGH_Goo>();
            GH_PanobticonSettings sg = null;

            if (!DA.GetDataList(0, pts)) return;
            if (!DA.GetDataList(1, obs)) return;
            DA.GetDataList(2, dirs);
            DA.GetDataList(3, obstaclesRaw);
            DA.GetData(4, ref sg);
            var S = sg?.Value ?? Panobticon.Core.BR_PanobticonSettings.Default;
            double range = S.Range, beta = S.Beta, fov = S.FOV;
            if (range <= 0) range = 30.0;

            var obstacles = AsymUtil.ToGeometry(obstaclesRaw);
            var accel = Panobticon.Core.BR_SpatialAccelerator.GetOrCreate(obstacles);
            double halfFov = Math.Max(0.0, Math.Min(360.0, fov)) * 0.5 * Math.PI / 180.0;
            bool useFov = fov < 359.999 && dirs.Count == obs.Count && dirs.Count > 0;

            var raw = new double[pts.Count];
            double maxV = 0.0;

            for (int i = 0; i < pts.Count; i++)
            {
                double s = 0.0;
                for (int j = 0; j < obs.Count; j++)
                {
                    Vector3d toP = pts[i] - obs[j];
                    double d = toP.Length;
                    if (d > range || d < 1e-9) { if (d < 1e-9) s += 1.0; continue; }

                    if (useFov)
                    {
                        Vector3d look = dirs[j];
                        if (look.Length > 1e-9)
                        {
                            look.Unitize();
                            Vector3d tp = toP; tp.Unitize();
                            double ang = Math.Acos(Math.Max(-1.0, Math.Min(1.0, look * tp)));
                            if (ang > halfFov) continue; // outside observer FOV cone
                        }
                    }

                    double vis = AsymUtil.Visibility(obs[j], pts[i], obstacles, accel);
                    if (vis <= 0.0) continue;

                    s += vis * Math.Exp(-beta * d / range);
                }
                raw[i] = s;
                if (s > maxV) maxV = s;
            }

            var outE = new List<double>(pts.Count);
            for (int i = 0; i < pts.Count; i++)
                outE.Add(maxV > 1e-9 ? raw[i] / maxV : 0.0);

            DA.SetDataList(0, outE);
        }

        public override GH_Exposure Exposure => GH_Exposure.primary;
        protected override System.Drawing.Bitmap Icon => null; // TODO: IconLoader.Get("exposure_icon")
        public override Guid ComponentGuid => new Guid("9F5A0001-A5E2-4B11-9C77-0F1E2D3C5101");
    }
}
