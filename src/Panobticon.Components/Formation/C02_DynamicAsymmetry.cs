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
    /// DYNAMIC ASYMMETRY.
    ///
    /// V2 (tree) mode : E(p,t) and G(p,t) data trees → per-point temporal stats.
    ///   MeanAsymmetry  — average A(p) over the cycle
    ///   AsymVolatility — std-dev of A(p,t) over time
    ///   PeakPanoptic   — max A(p) over the cycle
    ///
    /// V3 (field) mode : two BR_VisibilityField objects (E_Field, G_Field) from TemporalOverlay.
    ///   A(x) = E_field(x) - G_field(x) per voxel.
    ///   MeanAsymmetry  — A(x) list per voxel
    ///   AsymVolatility — [spatial std of A across field] single value
    ///   PeakPanoptic   — [max A across field] single value
    ///   Field          — BR_VisibilityField with A values
    ///
    /// Connect Field to DisplayConductor [Bipolar] for surveillance-power visualization.
    /// </summary>
    public class C02_DynamicAsymmetry : GH_Component
    {
        public C02_DynamicAsymmetry()
          : base("Dynamic Asymmetry", "DynAsym",
                 "Asymmetry A=E-G. V2: tree mode (temporal per point). V3: field mode (BR_VisibilityField).",
                 "PANOBTICON FIELD", "2_Formation") { }

        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddNumberParameter("Exposure Series", "ES", "E(p,t) tree from Dynamic Exposure (V2 mode).",  GH_ParamAccess.tree);
            p.AddNumberParameter("Gaze Series",     "GS", "G(p,t) tree from Dynamic Gaze (V2 mode).",     GH_ParamAccess.tree);
            p.AddGenericParameter("E_Field",        "EF", "Exposure BR_VisibilityField (V3 field mode). Overrides tree inputs.", GH_ParamAccess.item);
            p.AddGenericParameter("G_Field",        "GF", "Gaze BR_VisibilityField (V3 field mode). Overrides tree inputs.",    GH_ParamAccess.item);
            p[0].Optional = true;
            p[1].Optional = true;
            p[2].Optional = true;
            p[3].Optional = true;
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddNumberParameter("Mean Asymmetry",  "MA", "V2: avg E-G per point. V3: A(x) list per voxel.",      GH_ParamAccess.list);
            p.AddNumberParameter("Asym Volatility", "AV", "V2: temporal std per point. V3: spatial std of A(x).", GH_ParamAccess.list);
            p.AddNumberParameter("Peak Panoptic",   "PP", "V2: max A per point. V3: max A across field.",         GH_ParamAccess.list);
            p.AddNumberParameter("Asym Series",     "AS", "V2: A(p,t) tree. V3: A(x) per voxel (flat list).",    GH_ParamAccess.tree);
            p.AddGenericParameter("Field",          "F",  "BR_VisibilityField storing A(x) per voxel (V3 mode).", GH_ParamAccess.item);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            // ── V3 field mode detection ───────────────────────────────────────
            IGH_Goo efGoo = null, gfGoo = null;
            DA.GetData(2, ref efGoo);
            DA.GetData(3, ref gfGoo);

            BR_VisibilityField eField = null, gField = null;
            efGoo?.CastTo(out eField);
            gfGoo?.CastTo(out gField);

            if (eField != null && gField != null)
            {
                SolveFieldMode(DA, eField, gField);
                return;
            }

            // ── V2 tree mode ──────────────────────────────────────────────────
            GH_Structure<GH_Number> eTree = null, gTree = null;
            bool hasE = DA.GetDataTree(0, out eTree);
            bool hasG = DA.GetDataTree(1, out gTree);
            if (!hasE && !hasG)
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Warning,
                    "Provide either E_Field+G_Field (V3) or Exposure/Gaze Series trees (V2).");
                return;
            }
            if (eTree == null) eTree = new GH_Structure<GH_Number>();
            if (gTree == null) gTree = new GH_Structure<GH_Number>();

            var meanA    = new List<double>();
            var volA     = new List<double>();
            var peakA    = new List<double>();
            var asymTree = new GH_Structure<GH_Number>();

            int branchCount = eTree.PathCount;
            for (int bi = 0; bi < branchCount; bi++)
            {
                var ePath   = eTree.get_Path(bi);
                var eBranch = eTree.get_Branch(ePath);
                System.Collections.IList gBranch = bi < gTree.PathCount
                    ? gTree.get_Branch(gTree.get_Path(bi)) : null;

                int steps = eBranch.Count;
                double sum = 0, sumSq = 0, peak = double.NegativeInfinity;
                var outPath = new GH_Path(bi);

                for (int k = 0; k < steps; k++)
                {
                    double e = ((GH_Number)eBranch[k]).Value;
                    double g = (gBranch != null && k < gBranch.Count)
                               ? ((GH_Number)gBranch[k]).Value : 0.0;
                    double a = e - g;
                    sum   += a;
                    sumSq += a * a;
                    if (a > peak) peak = a;
                    asymTree.Append(new GH_Number(a), outPath);
                }

                double mean = steps > 0 ? sum / steps : 0.0;
                double vol  = steps > 0 ? Math.Sqrt(Math.Max(0.0, sumSq / steps - mean * mean)) : 0.0;
                meanA.Add(mean);
                volA.Add(vol);
                peakA.Add(peak == double.NegativeInfinity ? 0.0 : peak);
            }

            DA.SetDataList(0, meanA);
            DA.SetDataList(1, volA);
            DA.SetDataList(2, peakA);
            DA.SetDataTree(3, asymTree);
            // Field stays null in V2 mode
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

            var aArr  = new double[total];
            var aList = new List<double>(total);
            double sum = 0, sumSq = 0, peak = double.NegativeInfinity;

            for (int vi = 0; vi < total; vi++)
            {
                double a = eF.Field[vi] - gF.Field[vi];
                aArr[vi] = a;
                aList.Add(a);
                sum   += a;
                sumSq += a * a;
                if (a > peak) peak = a;
            }

            double mean = total > 0 ? sum / total : 0.0;
            double vol  = total > 0
                ? Math.Sqrt(Math.Max(0.0, sumSq / total - mean * mean)) : 0.0;

            // MA = per-voxel A values (most useful for visualization)
            DA.SetDataList(0, aList);
            // AV = single value: spatial std of A
            DA.SetDataList(1, new List<double> { vol });
            // PP = single value: peak asymmetry in field
            DA.SetDataList(2, new List<double> { peak == double.NegativeInfinity ? 0.0 : peak });

            // AS tree: one branch with all voxel A values
            var asymTree = new GH_Structure<GH_Number>();
            var branch0  = new GH_Path(0);
            foreach (double a in aList) asymTree.Append(new GH_Number(a), branch0);
            DA.SetDataTree(3, asymTree);

            var outField = new BR_VisibilityField(eF.Origin, eF.CellSize, nx, ny, nz);
            outField.Field = aArr;
            outField.ComputeStats();
            DA.SetData(4, outField);
        }

        public override GH_Exposure Exposure => GH_Exposure.secondary;
        protected override System.Drawing.Bitmap Icon => IconLoader.Get("dynamicasymmetry_icon");
        public override Guid ComponentGuid => new Guid("9F5A0006-A5E2-4B11-9C77-0F1E2D3C5106");
    }
}
