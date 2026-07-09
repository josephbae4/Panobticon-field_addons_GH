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
    /// DYNAMIC ASYMMETRY (3b): from time-resolved E(p,t) and G(p,t), computes the
    /// asymmetry series A(p,t) = E - G and its dynamic descriptors:
    ///   MeanAsymmetry  — average over the cycle
    ///   AsymVolatility — std-dev over time (how unstable the power relation is)
    ///   PeakPanoptic   — max A over the cycle (most watched-but-blind instant)
    /// Inputs are the data trees emitted by Dynamic Exposure (TS) and Dynamic Gaze (GS).
    /// </summary>
    public class C02_DynamicAsymmetry : GH_Component
    {
        public C02_DynamicAsymmetry()
          : base("Dynamic Asymmetry", "DynAsym",
                 "Asymmetry over time A(p,t)=E-G: mean, volatility, peak panoptic instant.",
                 "PANOBTICON FIELD", "2_Formation") { }

        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddNumberParameter("Exposure Series", "ES", "E(p,t) tree from Dynamic Exposure (TS).", GH_ParamAccess.tree);
            p.AddNumberParameter("Gaze Series", "GS", "G(p,t) tree from Dynamic Gaze (GS).", GH_ParamAccess.tree);
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddNumberParameter("Mean Asymmetry", "MA", "Average E-G over the cycle per point.", GH_ParamAccess.list);
            p.AddNumberParameter("Asym Volatility", "AV", "Std-dev of E-G over time per point.", GH_ParamAccess.list);
            p.AddNumberParameter("Peak Panoptic", "PP", "Maximum E-G over the cycle per point.", GH_ParamAccess.list);
            p.AddNumberParameter("Asym Series", "AS", "A(p,t) tree: one branch per point, items = slices.", GH_ParamAccess.tree);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            GH_Structure<GH_Number> eTree, gTree;
            if (!DA.GetDataTree(0, out eTree)) return;
            if (!DA.GetDataTree(1, out gTree)) return;

            var meanA = new List<double>();
            var volA  = new List<double>();
            var peakA = new List<double>();
            var asymTree = new GH_Structure<GH_Number>();

            int branchCount = eTree.PathCount;
            for (int bi = 0; bi < branchCount; bi++)
            {
                var ePath = eTree.get_Path(bi);
                var eBranch = eTree.get_Branch(ePath);
                // match gaze branch by index (same point ordering)
                System.Collections.IList gBranch = bi < gTree.PathCount ? gTree.get_Branch(gTree.get_Path(bi)) : null;

                int steps = eBranch.Count;
                double sum = 0.0, sumSq = 0.0, peak = double.NegativeInfinity;
                var outPath = new GH_Path(bi);

                for (int k = 0; k < steps; k++)
                {
                    double e = ((GH_Number)eBranch[k]).Value;
                    double g = 0.0;
                    if (gBranch != null && k < gBranch.Count) g = ((GH_Number)gBranch[k]).Value;
                    double a = e - g;

                    sum += a;
                    sumSq += a * a;
                    if (a > peak) peak = a;
                    asymTree.Append(new GH_Number(a), outPath);
                }

                double mean = steps > 0 ? sum / steps : 0.0;
                double var = steps > 0 ? Math.Max(0.0, sumSq / steps - mean * mean) : 0.0;
                meanA.Add(mean);
                volA.Add(Math.Sqrt(var));
                peakA.Add(peak == double.NegativeInfinity ? 0.0 : peak);
            }

            DA.SetDataList(0, meanA);
            DA.SetDataList(1, volA);
            DA.SetDataList(2, peakA);
            DA.SetDataTree(3, asymTree);
        }

        public override GH_Exposure Exposure => GH_Exposure.secondary;
        protected override System.Drawing.Bitmap Icon => null; // TODO: IconLoader.Get("dynasym_icon")
        public override Guid ComponentGuid => new Guid("9F5A0006-A5E2-4B11-9C77-0F1E2D3C5106");
    }
}
