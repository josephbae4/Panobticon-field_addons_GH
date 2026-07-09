using System;
using System.Collections.Generic;
using System.Linq;
using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Panobticon.Components
{
    /// <summary>
    /// Red(grade=0) 건물점들을 Union-Find로 클러스터링 → 취약 구역 폴리라인 및 요약.
    /// </summary>
    public class C05_DeadZoneFinder : GH_Component
    {
        public C05_DeadZoneFinder()
          : base("Dead Zone Finder", "DeadZone",
                 "Cluster Red-grade building points into dead zones and output bounding polygons.",
                 "PANOBTICON FIELD", "5_Audit") { }

        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddPointParameter("Building Pts",  "P", "All building sample points.",          GH_ParamAccess.list);
            p.AddIntegerParameter("Grade",       "G", "Grade list from VulnerabilityGrade.",  GH_ParamAccess.list);
            p.AddNumberParameter("Cluster Dist", "D", "Max distance to merge into cluster.",  GH_ParamAccess.item, 25.0);
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddPointParameter("Cluster Centers",  "CC", "Center of each dead-zone cluster.", GH_ParamAccess.list);
            p.AddIntegerParameter("Cluster Sizes",  "CS", "Number of Red points per cluster.", GH_ParamAccess.list);
            p.AddCurveParameter("Dead Zone Polygons","DZ","Circular polyline per cluster.",    GH_ParamAccess.list);
            p.AddTextParameter("Summary",           "Su", "Analysis summary text.",            GH_ParamAccess.item);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            var buildingPts  = new List<Point3d>();
            var grade        = new List<int>();
            double clusterDist = 25.0;

            if (!DA.GetDataList(0, buildingPts)) return;
            if (!DA.GetDataList(1, grade))       return;
            DA.GetData(2, ref clusterDist);

            // Red 건물만 추출
            var redPts = new List<Point3d>();
            for (int i = 0; i < Math.Min(buildingPts.Count, grade.Count); i++)
                if (grade[i] == 0) redPts.Add(buildingPts[i]);

            int nr = redPts.Count;
            int[] parent = new int[nr];
            for (int i = 0; i < nr; i++) parent[i] = i;

            Func<int, int> find = null;
            find = x => { if (parent[x] != x) parent[x] = find(parent[x]); return parent[x]; };

            for (int i = 0; i < nr; i++)
                for (int j = i + 1; j < nr; j++)
                    if (redPts[i].DistanceTo(redPts[j]) < clusterDist)
                    {
                        int pi = find(i), pj = find(j);
                        if (pi != pj) parent[pi] = pj;
                    }

            var clusters = new Dictionary<int, List<int>>();
            for (int i = 0; i < nr; i++)
            {
                int root = find(i);
                if (!clusters.ContainsKey(root)) clusters[root] = new List<int>();
                clusters[root].Add(i);
            }

            var centerOut  = new List<Point3d>();
            var sizeOut    = new List<int>();
            var polyOut    = new List<Curve>();

            foreach (var kv in clusters)
            {
                var pts = kv.Value;
                double cx = 0, cy = 0, cz = 0;
                foreach (int idx in pts) { cx += redPts[idx].X; cy += redPts[idx].Y; cz += redPts[idx].Z; }
                int cnt = pts.Count;
                var cen = new Point3d(cx / cnt, cy / cnt, cz / cnt);
                centerOut.Add(cen);
                sizeOut.Add(cnt);

                double maxR = 0.0;
                foreach (int idx in pts) maxR = Math.Max(maxR, cen.DistanceTo(redPts[idx]));
                double r = Math.Max(maxR + 5.0, 8.0);
                var circlePts = new List<Point3d>();
                const int seg = 16;
                for (int s = 0; s <= seg; s++)
                {
                    double ang = 2.0 * Math.PI * s / seg;
                    circlePts.Add(new Point3d(cen.X + r * Math.Cos(ang), cen.Y + r * Math.Sin(ang), cen.Z));
                }
                polyOut.Add(new Polyline(circlePts).ToNurbsCurve());
            }

            int total  = buildingPts.Count;
            int redCnt = redPts.Count;
            string summary = "=== 취약 구역 분석 결과 ===\n"
                + "전체 건물: " + total.ToString() + "동\n"
                + "Red(사각): " + redCnt.ToString() + " (" + (total > 0 ? (100.0 * redCnt / total).ToString("F1") : "0.0") + "%)\n"
                + "클러스터 수: " + clusters.Count.ToString() + "개\n"
                + "최대 클러스터: " + (sizeOut.Count > 0 ? sizeOut.Max().ToString() : "0") + "동";

            DA.SetDataList(0, centerOut);
            DA.SetDataList(1, sizeOut);
            DA.SetDataList(2, polyOut);
            DA.SetData(3, summary);
        }

        public override GH_Exposure Exposure => GH_Exposure.primary;
        protected override System.Drawing.Bitmap Icon => IconLoader.Get("deadzonefinder_icon");
        public override Guid ComponentGuid => new Guid("9F5A0009-A5E2-4B11-9C77-0F1E2D3C5109");
    }
}
