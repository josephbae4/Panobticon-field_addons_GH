using System;
using System.Collections.Generic;
using System.Drawing;
using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Panobticon.Components
{
    /// <summary>
    /// Disparity Field — 객관-주관 괴리장 Δ = E_field − Pressure.
    ///
    ///   Δ > 0 : 실제론 보이는데 압박 못 느낌 → 무방비 지대 (빨강, 위험)
    ///   Δ &lt; 0 : 실제론 안 보이는데 압박 느낌 → 과잉 규율 지대 (파랑, 판옵티콘)
    ///   Δ = 0 : 객관-주관 일치
    ///
    /// Foucault "규율의 내면화"를 공간적으로 정량 시각화.
    /// </summary>
    public class C06_DisparityField : GH_Component
    {
        public C06_DisparityField()
          : base("Disparity Field", "Δ-Field",
                 "Objective–subjective disparity Δ = E_field − Pressure. " +
                 "Red: undefended zone (E>P). Blue: panopticon over-discipline (E<P).",
                 "PANOBTICON FIELD", "6_Field3D") { }

        // ── Registration ──────────────────────────────────────────────────────

        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddNumberParameter("E_field",   "E",  "Actual exposure per point.",             GH_ParamAccess.list);
            p.AddNumberParameter("Pressure",  "P",  "Subjective pressure per point.",         GH_ParamAccess.list);
            p.AddPointParameter( "Points",    "Pt", "Analysis point positions (pass-through).",GH_ParamAccess.list);
            p[2].Optional = true;
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddNumberParameter("Disparity", "Δ",  "Δ = E − P per point.",                   GH_ParamAccess.list);
            p.AddColourParameter("Colors",    "C",  "Bipolar colours: red=undefended, blue=panopticon.", GH_ParamAccess.list);
            p.AddPointParameter( "Points",    "Pt", "Pass-through point positions.",           GH_ParamAccess.list);
        }

        // ── Solve ─────────────────────────────────────────────────────────────

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            var eList = new List<double>();
            var pList = new List<double>();
            var pts   = new List<Point3d>();

            if (!DA.GetDataList(0, eList)) return;
            if (!DA.GetDataList(1, pList)) return;
            DA.GetDataList(2, pts);

            int n = eList.Count;
            if (pList.Count != n)
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Error,
                    "E_field and Pressure must have equal length.");
                return;
            }

            // Compute Δ and find max absolute value for colour normalisation
            var disp   = new double[n];
            double maxAbs = 0;
            for (int i = 0; i < n; i++)
            {
                disp[i] = eList[i] - pList[i];
                double a = Math.Abs(disp[i]);
                if (a > maxAbs) maxAbs = a;
            }

            var dispList   = new List<double>(n);
            var colorList  = new List<Color>(n);
            for (int i = 0; i < n; i++)
            {
                dispList.Add(disp[i]);
                colorList.Add(BipolarColor(maxAbs > 1e-12 ? disp[i] / maxAbs : 0.0));
            }

            DA.SetDataList(0, dispList);
            DA.SetDataList(1, colorList);
            if (pts.Count == n) DA.SetDataList(2, pts);
        }

        // ── Colour mapping ────────────────────────────────────────────────────

        /// <summary>
        /// t ∈ [−1, 1]:
        ///   t = +1 → pure red   (undefended, E≫P)
        ///   t =  0 → white      (balanced)
        ///   t = −1 → pure blue  (panopticon, E≪P)
        /// </summary>
        private static Color BipolarColor(double t)
        {
            t = Math.Max(-1.0, Math.Min(1.0, t));
            if (t >= 0.0)
            {
                // white → red
                int gb = (int)((1.0 - t) * 255);
                return Color.FromArgb(255, 255, gb, gb);
            }
            else
            {
                // white → blue
                int rg = (int)((1.0 + t) * 255);   // t is negative
                return Color.FromArgb(255, rg, rg, 255);
            }
        }

        public override GH_Exposure Exposure => GH_Exposure.primary;
        protected override System.Drawing.Bitmap Icon => IconLoader.Get("disparityfield_icon");
        public override Guid ComponentGuid => new Guid("9F5A0013-A5E2-4B11-9C77-0F1E2D3C5113");
    }
}
