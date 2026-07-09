using System;
using System.Collections.Generic;
using System.Linq;
using Grasshopper.Kernel;
using Rhino.Geometry;
using Panobticon.Core;

namespace Panobticon.Components
{
    /// <summary>
    /// 취약 클러스터 기반 신규 CCTV 최적 후보 위치 추천.
    /// </summary>
    public class C05_PlacementOptimizer : GH_Component
    {
        public C05_PlacementOptimizer()
          : base("Placement Optimizer", "PlaceOpt",
                 "Suggest optimal new CCTV positions to cover dead zones.",
                 "PANOBTICON FIELD", "5_Audit") { }

        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddPointParameter("Cluster Centers",    "CC", "Cluster centers from DeadZoneFinder.",  GH_ParamAccess.list);
            p.AddIntegerParameter("Cluster Sizes",    "CS", "Cluster sizes from DeadZoneFinder.",     GH_ParamAccess.list);
            p.AddPointParameter("Building Pts",       "P",  "All building sample points.",            GH_ParamAccess.list);
            p.AddIntegerParameter("Grade",            "G",  "Grade per building point.",              GH_ParamAccess.list);
            p.AddPointParameter("Existing Observers", "O",  "Existing CCTV positions.",               GH_ParamAccess.list);
            p.AddGenericParameter("Settings",         "S",  "Panobticon settings (optional).",        GH_ParamAccess.item);
            p.AddIntegerParameter("Top N",            "N",  "Number of candidates to return.",        GH_ParamAccess.item, 5);
            p[4].Optional = true;
            p[5].Optional = true;
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddPointParameter("Candidate Pts",    "CP", "Recommended CCTV positions.",         GH_ParamAccess.list);
            p.AddNumberParameter("Candidate Scores","CS", "Coverage score per candidate.",        GH_ParamAccess.list);
            p.AddTextParameter("Placement Info",    "PI", "Placement detail per candidate.",      GH_ParamAccess.list);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            var clusterCenters  = new List<Point3d>();
            var clusterSizes    = new List<int>();
            var buildingPts     = new List<Point3d>();
            var grade           = new List<int>();
            var existingCCTV    = new List<Point3d>();
            GH_PanobticonSettings sg = null;
            int topN = 5;

            if (!DA.GetDataList(0, clusterCenters)) return;
            if (!DA.GetDataList(1, clusterSizes))   return;
            if (!DA.GetDataList(2, buildingPts))    return;
            if (!DA.GetDataList(3, grade))          return;
            DA.GetDataList(4, existingCCTV);
            DA.GetData(5, ref sg);
            DA.GetData(6, ref topN);
            if (topN < 1) topN = 1;

            var S = sg?.Value ?? BR_PanobticonSettings.Default;
            double newRng = S.Range;

            // 후보 생성: 클러스터 중심 + 8방향
            var candidates = new List<Point3d>();
            double offset = newRng * 0.4;
            foreach (Point3d cen in clusterCenters)
            {
                candidates.Add(cen);
                for (int d = 0; d < 8; d++)
                {
                    double ang = Math.PI * d / 4.0;
                    candidates.Add(new Point3d(
                        cen.X + offset * Math.Cos(ang),
                        cen.Y + offset * Math.Sin(ang),
                        cen.Z + 3.0));
                }
            }

            // 각 후보 점수 계산
            var scores = new List<double>();
            int nBld = Math.Min(buildingPts.Count, grade.Count);
            foreach (Point3d cand in candidates)
            {
                double score = 0.0;
                for (int i = 0; i < nBld; i++)
                {
                    if (grade[i] > 1) continue; // Red/Orange만
                    double d = cand.DistanceTo(buildingPts[i]);
                    if (d < newRng)
                    {
                        double existCover = 0.0;
                        foreach (Point3d ex in existingCCTV)
                            if (buildingPts[i].DistanceTo(ex) < newRng) existCover++;
                        score += (1.0 / (1.0 + existCover)) * Math.Exp(-d / newRng);
                    }
                }
                double clusterBonus = 0.0;
                for (int c = 0; c < clusterCenters.Count && c < clusterSizes.Count; c++)
                {
                    double dc = cand.DistanceTo(clusterCenters[c]);
                    if (dc < newRng) clusterBonus += clusterSizes[c] * Math.Exp(-dc / newRng);
                }
                scores.Add(score + clusterBonus * 0.3);
            }

            // Top N 선택 (이격 조건)
            var sortedIdx = Enumerable.Range(0, candidates.Count)
                .OrderByDescending(i => scores[i]).ToList();

            var candidatePts    = new List<Point3d>();
            var candidateScores = new List<double>();
            var placementInfo   = new List<string>();

            int added = 0;
            foreach (int idx in sortedIdx)
            {
                if (added >= topN) break;
                Point3d cand = candidates[idx];
                bool tooClose = false;
                foreach (Point3d already in candidatePts)
                    if (cand.DistanceTo(already) < 20.0) { tooClose = true; break; }
                if (!tooClose)
                    foreach (Point3d ex in existingCCTV)
                        if (cand.DistanceTo(ex) < 15.0) { tooClose = true; break; }
                if (tooClose) continue;

                var pt = new Point3d(cand.X, cand.Y, cand.Z + 3.0);
                candidatePts.Add(pt);
                candidateScores.Add(Math.Round(scores[idx], 2));
                placementInfo.Add("후보 " + (added + 1)
                    + " | 점수: " + scores[idx].ToString("F1")
                    + " | 위치: (" + cand.X.ToString("F0") + ", " + cand.Y.ToString("F0") + ")");
                added++;
            }

            DA.SetDataList(0, candidatePts);
            DA.SetDataList(1, candidateScores);
            DA.SetDataList(2, placementInfo);
        }

        public override GH_Exposure Exposure => GH_Exposure.primary;
        protected override System.Drawing.Bitmap Icon => IconLoader.Get("placementoptimizer_icon");
        public override Guid ComponentGuid => new Guid("9F5A000A-A5E2-4B11-9C77-0F1E2D3C510A");
    }
}
