using System;
using System.Collections.Generic;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Types;
using Rhino.Geometry;
using Panobticon.Core;

namespace Panobticon.Components
{
    /// <summary>
    /// Field Validation — V3 가시성 장을 고전 Isovist 베이스라인과 대조 검증.
    ///
    /// 각 복셀 중심에서 고전 Isovist 면적(2D 팬 방사)을 계산하고
    /// V3 VisibilityField 값과의 Pearson r을 구한다.
    ///   r ≈ 1  : V3 ≈ Isovist (기존 방법과 일치 — 기본 검증 통과)
    ///   r &lt; 0.8: V3가 Isovist 너머의 무언가(3D, 차폐 정밀도, 다중 관찰자)를 포착
    ///
    /// 논문 기준: VGA/Isovist를 baseline으로 V3 장의 타당성(validity)을 보임.
    /// </summary>
    public class C06_FieldValidation : GH_Component
    {
        public C06_FieldValidation()
          : base("Field Validation", "F-Valid",
                 "Validates V3 VisibilityField against classical Isovist baseline. " +
                 "Computes Pearson r between V3 field values and isovist area per voxel.",
                 "PANOBTICON FIELD", "6_Field3D") { }

        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddGenericParameter("Field",      "F",   "BR_VisibilityField from C06_VisibilityField.",              GH_ParamAccess.item);
            p.AddGeometryParameter("Obstacles", "X",   "Occluding geometry (same as used for field computation).",  GH_ParamAccess.list);
            p.AddIntegerParameter( "RayCount",  "RC",  "Isovist fan rays per voxel (default 64, >64 = slower).",   GH_ParamAccess.item, 64);
            p.AddNumberParameter(  "MaxRadius", "Rad", "Isovist maximum radius (should match MaxRange).",           GH_ParamAccess.item, 50.0);
            p[1].Optional = true;
            p[2].Optional = true;
            p[3].Optional = true;
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddNumberParameter("Pearson r",       "r",  "Pearson correlation r between V3 field and isovist.",        GH_ParamAccess.item);
            p.AddNumberParameter("R Squared",       "r2", "Coefficient of determination r².",                           GH_ParamAccess.item);
            p.AddNumberParameter("FieldValues",     "FV", "V3 visibility per voxel [0,1].",                             GH_ParamAccess.list);
            p.AddNumberParameter("BaselineValues",  "BV", "Isovist area per voxel, normalised to [0,1].",               GH_ParamAccess.list);
            p.AddTextParameter(  "Stats",           "St", "Summary: n / r / r² / isovist range.",                       GH_ParamAccess.item);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            IGH_Goo fieldGoo = null;
            var obstaclesGoo = new List<IGH_Goo>();
            int rayCount   = 64;
            double maxRadius = 50.0;

            if (!DA.GetData(0, ref fieldGoo)) return;
            DA.GetDataList(1, obstaclesGoo);
            DA.GetData(2, ref rayCount);
            DA.GetData(3, ref maxRadius);

            BR_VisibilityField vf = null;
            if (fieldGoo == null || !fieldGoo.CastTo(out vf) || vf == null)
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Could not read BR_VisibilityField from Field input.");
                return;
            }

            if (rayCount < 8) rayCount = 8;
            if (maxRadius <= 0) maxRadius = 10.0;

            var obstacles = AsymUtil.ToGeometry(obstaclesGoo);

            int total = vf.NX * vf.NY * vf.NZ;
            if (total > 5000)
                AddRuntimeMessage(GH_RuntimeMessageLevel.Warning,
                    $"Computing Isovist for {total} voxels (NX×NY×NZ={vf.NX}×{vf.NY}×{vf.NZ}). " +
                    "Large grids may be slow — reduce N or increase LodFactor.");

            // Compute isovist area per voxel centre
            double[] isoAreas;
            double   isoMax;

            if (PanobticonCoreBridge.IsAvailable)
            {
                // Build flat voxel-centre array, call C++ batch isovist (BVH built once, OpenMP parallel)
                double[] ptsArr = new double[total * 3];
                for (int vi = 0; vi < total; vi++)
                {
                    int iz = vi / (vf.NX * vf.NY), rem = vi % (vf.NX * vf.NY);
                    int iy = rem / vf.NX,           ix  = rem % vf.NX;
                    Point3d ctr = vf.VoxelCenter(ix, iy, iz);
                    ptsArr[vi*3] = ctr.X; ptsArr[vi*3+1] = ctr.Y; ptsArr[vi*3+2] = ctr.Z;
                }
                double[] triArr = FieldUtil.FlattenTris(obstacles);
                isoAreas = PanobticonCoreBridge.CallComputeIsovistAreas(
                    ptsArr, total, rayCount, triArr, triArr.Length / 9, maxRadius);
                isoMax = 0;
                foreach (var a in isoAreas) if (a > isoMax) isoMax = a;
            }
            else
            {
                var s = BR_SimulationSettings.Default;
                isoAreas = new double[total];
                isoMax   = 0;
                for (int vi = 0; vi < total; vi++)
                {
                    int iz = vi / (vf.NX * vf.NY), rem = vi % (vf.NX * vf.NY);
                    int iy = rem / vf.NX,           ix  = rem % vf.NX;
                    Point3d ctr = vf.VoxelCenter(ix, iy, iz);
                    double area = BR_IsovistBaseline.IsovistArea2D(ctr, obstacles, rayCount, maxRadius, s);
                    isoAreas[vi] = area;
                    if (area > isoMax) isoMax = area;
                }
            }

            // Normalise isovist areas to [0,1]
            var baselineNorm = new List<double>(total);
            for (int vi = 0; vi < total; vi++)
                baselineNorm.Add(isoMax > 1e-12 ? isoAreas[vi] / isoMax : 0.0);

            // V3 field values (already [0,1])
            var fieldVals = new List<double>(total);
            for (int vi = 0; vi < total; vi++)
                fieldVals.Add(vf.Field[vi]);

            double r  = BR_StatisticalMetrics.Pearson(fieldVals, baselineNorm);
            double r2 = r * r;

            string stats = $"n={total}  r={r:F4}  r²={r2:F4}" +
                           $"  isovist_max={isoMax:F1}m²" +
                           $"  field_mean={BR_StatisticalMetrics.Mean(fieldVals):F3}";

            DA.SetData(0, r);
            DA.SetData(1, r2);
            DA.SetDataList(2, fieldVals);
            DA.SetDataList(3, baselineNorm);
            DA.SetData(4, stats);
        }

        public override GH_Exposure Exposure => GH_Exposure.secondary;
        protected override System.Drawing.Bitmap Icon => IconLoader.Get("fieldvalidation_icon");
        public override Guid ComponentGuid => new Guid("9F5A0014-A5E2-4B11-9C77-0F1E2D3C5114");
    }
}
