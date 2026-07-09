using System;
using System.Collections.Generic;
using System.Drawing;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Types;
using Rhino.Geometry;
using Panobticon.Core;

namespace Panobticon.Components
{
    /// <summary>
    /// ASYMMETRY = E - G, POWER = G - E.
    ///
    /// V2 (list) mode  : Exposure[] and Gaze[] per analysis point.
    /// V3 (field) mode : E_Field and G_Field BR_VisibilityField objects.
    ///   A(x) = E_field(x) - G_field(x) per voxel.
    ///   > 0 : watched-but-blind (panoptic subject).  red.
    ///   &lt; 0 : sees-but-unseen  (observer position). blue.
    ///
    /// Connect Field output to DisplayConductor [Bipolar] for full visualization.
    /// </summary>
    public class C02_Asymmetry : GH_Component
    {
        public C02_Asymmetry()
          : base("Asymmetry", "Asym",
                 "Computes Asymmetry A=E-G. " +
                 "V2: point lists. V3: BR_VisibilityField E_Field/G_Field inputs → voxel field.",
                 "PANOBTICON FIELD", "2_Formation") { }

        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddPointParameter( "Points",   "P",  "Analysis points (V2 list mode).",                         GH_ParamAccess.list);
            p.AddNumberParameter("Exposure", "E",  "Exposure values per point (V2 list mode).",               GH_ParamAccess.list);
            p.AddNumberParameter("Gaze",     "G",  "Gaze values per point (V2 list mode).",                   GH_ParamAccess.list);
            p.AddGenericParameter("E_Field", "EF", "Exposure BR_VisibilityField (V3 field mode). Overrides list inputs.", GH_ParamAccess.item);
            p.AddGenericParameter("G_Field", "GF", "Gaze BR_VisibilityField (V3 field mode). Overrides list inputs.",    GH_ParamAccess.item);
            p[0].Optional = true;
            p[1].Optional = true;
            p[2].Optional = true;
            p[3].Optional = true;
            p[4].Optional = true;
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddNumberParameter("Asymmetry", "A",  "E - G per point/voxel (>0 panoptic).",              GH_ParamAccess.list);
            p.AddNumberParameter("Power",     "Pw", "G - E per point/voxel (>0 observer-like).",         GH_ParamAccess.list);
            p.AddColourParameter("Colors",    "C",  "Bipolar color: red=panoptic, grey=0, blue=watcher.", GH_ParamAccess.list);
            p.AddGenericParameter("Samples",  "S",  "BR_AsymmetrySample list (V2 mode only).",           GH_ParamAccess.list);
            p.AddGenericParameter("Field",    "F",  "BR_VisibilityField storing A(x) per voxel (V3 mode). Feed to DisplayConductor [Bipolar].", GH_ParamAccess.item);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            // ── V3 field mode detection ───────────────────────────────────────
            IGH_Goo efGoo = null, gfGoo = null;
            DA.GetData(3, ref efGoo);
            DA.GetData(4, ref gfGoo);

            BR_VisibilityField eField = null, gField = null;
            efGoo?.CastTo(out eField);
            gfGoo?.CastTo(out gField);

            if (eField != null && gField != null)
            {
                SolveFieldMode(DA, eField, gField);
                return;
            }

            // ── V2 list mode ─────────────────────────────────────────────────
            var pts = new List<Point3d>();
            var E   = new List<double>();
            var G   = new List<double>();
            DA.GetDataList(0, pts);
            if (!DA.GetDataList(1, E)) return;
            if (!DA.GetDataList(2, G)) return;

            int n = Math.Min(E.Count, G.Count);
            var asym    = new List<double>(n);
            var power   = new List<double>(n);
            var cols    = new List<Color>(n);
            var samples = new List<BR_AsymmetrySample>(n);

            for (int i = 0; i < n; i++)
            {
                double a = E[i] - G[i];
                asym.Add(a);
                power.Add(-a);
                cols.Add(BipolarColor(a));
                if (i < pts.Count) samples.Add(new BR_AsymmetrySample(pts[i], E[i], G[i]));
            }

            DA.SetDataList(0, asym);
            DA.SetDataList(1, power);
            DA.SetDataList(2, cols);
            DA.SetDataList(3, samples);
            // Field output stays null in V2 mode
        }

        private void SolveFieldMode(IGH_DataAccess DA, BR_VisibilityField eF, BR_VisibilityField gF)
        {
            int nx = eF.NX, ny = eF.NY, nz = eF.NZ;
            int total = nx * ny * nz;

            if (gF.NX != nx || gF.NY != ny || gF.NZ != nz)
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Error,
                    $"E_Field ({nx}×{ny}×{nz}) and G_Field ({gF.NX}×{gF.NY}×{gF.NZ}) must have identical grid dimensions.");
                return;
            }

            var asym  = new List<double>(total);
            var power = new List<double>(total);
            var cols  = new List<Color>(total);
            var aArr  = new double[total];

            for (int vi = 0; vi < total; vi++)
            {
                double a = eF.Field[vi] - gF.Field[vi];
                aArr[vi] = a;
                asym.Add(a);
                power.Add(-a);
                cols.Add(BipolarColor(a));
            }

            var outField = new BR_VisibilityField(eF.Origin, eF.CellSize, nx, ny, nz);
            outField.Field = aArr;
            outField.ComputeStats();

            DA.SetDataList(0, asym);
            DA.SetDataList(1, power);
            DA.SetDataList(2, cols);
            DA.SetDataList(3, new List<BR_AsymmetrySample>()); // not applicable in field mode
            DA.SetData(4, outField);
        }

        // blue (−1) → grey (0) → red (+1)
        private static Color BipolarColor(double a)
        {
            double t = Math.Max(-1.0, Math.Min(1.0, a));
            if (t >= 0)
            {
                int r  = 150 + (int)(105 * t);
                int gb = (int)(150 * (1 - t));
                return Color.FromArgb(r, gb, gb);
            }
            else
            {
                double m  = -t;
                int b  = 150 + (int)(105 * m);
                int rg = (int)(150 * (1 - m));
                return Color.FromArgb(rg, rg, b);
            }
        }

        public override GH_Exposure Exposure => GH_Exposure.secondary;
        protected override System.Drawing.Bitmap Icon => IconLoader.Get("asymmetry_icon");
        public override Guid ComponentGuid => new Guid("9F5A0003-A5E2-4B11-9C77-0F1E2D3C5103");
    }
}
