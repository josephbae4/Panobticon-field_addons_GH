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
    /// Temporal Overlay — 시간축 가시성 장 누적.
    /// 관찰자가 PatrolPath를 따라 이동하거나 시퀀스로 주어질 때
    /// 각 스냅샷 V_t를 누적해 "한 번이라도 보임 / 항상 보임 / 누적 노출 / 곱셈 증폭"을 계산.
    ///
    /// 좌클릭 탭 모드:
    ///   0 Union     — V∪(x) = max_t V_t(x)           전체 커버리지
    ///   1 Intersect — V∩(x) = min_t V_t(x)           지속 감시
    ///   2 Sum       — VΣ(x) = Σ_t V_t(x)             누적 노출 (>1 가능)
    ///   3 Product   — V×(x) = Π_t(1+V_t(x)) − 1      강도 곱셈 증폭
    /// </summary>
    public class C06_TemporalOverlay : GH_Component
    {
        public int Mode = 0;
        public static readonly string[] ModeLabels = { "Union", "Intersect", "Sum", "Product" };

        public C06_TemporalOverlay()
          : base("Temporal Overlay", "T-Overlay",
                 "Accumulates the visibility field over time. Left-click tabs switch accumulation mode.",
                 "PANOBTICON FIELD", "6_Field3D") { }

        public override void CreateAttributes() => m_attributes = new TemporalOverlayAttributes(this);

        public void SetMode(int m)
        {
            if (m < 0) m = 0; if (m > 3) m = 3;
            if (Mode == m) return;
            RecordUndoEvent("TOverlay Mode");
            Mode = m;
            ExpireSolution(true);
        }

        // ── Registration ──────────────────────────────────────────────────────

        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddCurveParameter("PatrolPath",  "Path", "Single observer patrol path (curve).",                  GH_ParamAccess.item);
            p.AddPointParameter("Observers",   "O",    "Static observers (used if no PatrolPath).",             GH_ParamAccess.list);
            p.AddIntegerParameter("TimeSteps", "T",    "Number of time samples along the path.",                GH_ParamAccess.item, 10);
            p.AddGeometryParameter("Obstacles","X",    "Occluding geometry (Brep or Mesh).",                    GH_ParamAccess.list);
            p.AddPointParameter("Origin",      "Org",  "Grid origin.",                                          GH_ParamAccess.item, new Point3d(0,0,0));
            p.AddNumberParameter("CellSize",   "CS",   "Voxel size.",                                           GH_ParamAccess.item, 2.0);
            p.AddIntegerParameter("N",         "N",    "Grid cells per axis (NxNxN).",                          GH_ParamAccess.item, 5);
            p.AddNumberParameter("MaxRange",   "R",    "Maximum visibility range.",                             GH_ParamAccess.item, 30.0);
            p.AddVectorParameter("Directions", "Dir",  "Viewing direction per observer (optional; default omnidirectional).", GH_ParamAccess.list);
            p.AddNumberParameter("FovDeg",    "FOV",  "Field-of-view cone angle in degrees (default 360 = omnidirectional).", GH_ParamAccess.item, 360.0);
            p[0].Optional = true;
            p[1].Optional = true;
            p[3].Optional = true;
            p[4].Optional = true;
            p[5].Optional = true;
            p[6].Optional = true;
            p[7].Optional = true;
            p[8].Optional = true;
            p[9].Optional = true;
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddPointParameter("Points",      "P",  "Voxel centre points.",                                GH_ParamAccess.list);
            p.AddNumberParameter("Values",     "V",  "Accumulated visibility per voxel.",                   GH_ParamAccess.list);
            p.AddNumberParameter("LongestBlind","LB","Longest consecutive invisible steps per voxel.",      GH_ParamAccess.list);
            p.AddGenericParameter("Field",     "F",  "BR_VisibilityField for downstream components.",       GH_ParamAccess.item);
        }

        // ── Solve ─────────────────────────────────────────────────────────────

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            Curve  path      = null;
            var    observers = new List<Point3d>();
            int    nSteps    = 10;
            var    obsGoo    = new List<IGH_Goo>();
            var    origin    = new Point3d(0, 0, 0);
            double cellSize  = 2.0;
            int    n         = 5;
            double maxRange  = 30.0;
            var    directions = new List<Vector3d>();
            double fovDeg    = 360.0;

            DA.GetData(0, ref path);
            DA.GetDataList(1, observers);
            DA.GetData(2, ref nSteps);
            DA.GetDataList(3, obsGoo);
            DA.GetData(4, ref origin);
            DA.GetData(5, ref cellSize);
            DA.GetData(6, ref n);
            DA.GetData(7, ref maxRange);
            DA.GetDataList(8, directions);
            DA.GetData(9, ref fovDeg);

            if (path == null && observers.Count == 0)
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Warning,
                    "Provide either PatrolPath or Observers.");
                return;
            }

            if (cellSize <= 0) cellSize = 1.0;
            if (n < 1) n = 1;
            if (nSteps < 1) nSteps = 1;
            if (maxRange <= 0) maxRange = 10.0;

            var obstacles = AsymUtil.ToGeometry(obsGoo);
            int nx = n, ny = n, nz = n;

            // Build observer sequence: [nSteps × nObs × 6]
            int nObs;
            double[] observerSeq;
            if (path != null)
                (observerSeq, nObs) = SamplePath(path, nSteps);
            else
                (observerSeq, nObs) = RepeatObservers(observers, directions, nSteps);

            // Compute temporal field
            double[] field, blind;
            if (PanobticonCoreBridge.IsAvailable)
            {
                double[] triArr = FieldUtil.FlattenTris(obstacles);
                (field, blind) = PanobticonCoreBridge.CallComputeTemporalField(
                    observerSeq, nSteps, nObs,
                    triArr, triArr.Length / 9,
                    origin.X, origin.Y, origin.Z,
                    cellSize, nx, ny, nz,
                    maxRange, Mode, fovDeg);
            }
            else
            {
                (field, blind) = CSharpTemporalFallback(
                    observerSeq, nSteps, nObs, obstacles,
                    origin, cellSize, nx, ny, nz, maxRange, Mode);
            }

            // Outputs
            int total = nx * ny * nz;
            var pts  = new List<Point3d>(total);
            var vals = new List<double>(total);
            var blds = new List<double>(total);

            for (int iz = 0; iz < nz; iz++)
            for (int iy = 0; iy < ny; iy++)
            for (int ix = 0; ix < nx; ix++)
            {
                int vi = (iz * ny + iy) * nx + ix;
                pts.Add(new Point3d(
                    origin.X + (ix + 0.5) * cellSize,
                    origin.Y + (iy + 0.5) * cellSize,
                    origin.Z + (iz + 0.5) * cellSize));
                vals.Add(field[vi]);
                blds.Add(blind[vi]);
            }

            DA.SetDataList(0, pts);
            DA.SetDataList(1, vals);
            DA.SetDataList(2, blds);

            var vf = new BR_VisibilityField(origin, cellSize, nx, ny, nz);
            vf.Field = field;
            vf.ComputeStats();
            DA.SetData(3, vf);
        }

        // ── Observer sequence builders ─────────────────────────────────────────

        private static (double[] seq, int nObs) SamplePath(Curve path, int nSteps)
        {
            // nObs=1 (single patrol observer); use curve tangent as viewing direction
            var seq = new double[nSteps * 6];
            for (int t = 0; t < nSteps; t++)
            {
                double u = (nSteps == 1) ? 0.0 : (double)t / (nSteps - 1);
                double param;
                path.NormalizedLengthParameter(u, out param);
                Point3d  pt  = path.PointAt(param);
                Vector3d tan = path.TangentAt(param);
                seq[t * 6]     = pt.X;
                seq[t * 6 + 1] = pt.Y;
                seq[t * 6 + 2] = pt.Z;
                seq[t * 6 + 3] = tan.X;
                seq[t * 6 + 4] = tan.Y;
                seq[t * 6 + 5] = tan.Z;
            }
            return (seq, 1);
        }

        private static (double[] seq, int nObs) RepeatObservers(List<Point3d> obs, List<Vector3d> dirs, int nSteps)
        {
            int nObs = obs.Count;
            var seq  = new double[nSteps * nObs * 6];
            for (int t = 0; t < nSteps; t++)
            for (int i = 0; i < nObs; i++)
            {
                int idx = (t * nObs + i) * 6;
                seq[idx]     = obs[i].X;
                seq[idx + 1] = obs[i].Y;
                seq[idx + 2] = obs[i].Z;
                if (dirs != null && i < dirs.Count)
                {
                    seq[idx + 3] = dirs[i].X;
                    seq[idx + 4] = dirs[i].Y;
                    seq[idx + 5] = dirs[i].Z;
                }
                // else dx=dy=dz=0.0 (omnidirectional)
            }
            return (seq, nObs);
        }

        // ── C# fallback (no DLL) ─────────────────────────────────────────────

        private static (double[] field, double[] blind) CSharpTemporalFallback(
            double[] observerSeq, int nSteps, int nObs,
            List<GeometryBase> obstacles,
            Point3d origin, double cellSize, int nx, int ny, int nz,
            double maxRange, int mode)
        {
            int total = nx * ny * nz;
            double initVal = (mode == 1 || mode == 3) ? 1.0 : 0.0;
            var field = new double[total];
            var blind = new double[total];
            var curBlind = new int[total];
            for (int i = 0; i < total; i++) field[i] = initVal;

            var accel = BR_SpatialAccelerator.GetOrCreate(obstacles);
            double maxR2 = maxRange * maxRange;
            var step = new double[total];

            for (int t = 0; t < nSteps; t++)
            {
                // Compute snapshot
                for (int vi = 0; vi < total; vi++)
                {
                    int iz = vi / (nx * ny), rem = vi % (nx * ny), iy = rem / nx, ix = rem % nx;
                    var vox = new Point3d(
                        origin.X + (ix + 0.5) * cellSize,
                        origin.Y + (iy + 0.5) * cellSize,
                        origin.Z + (iz + 0.5) * cellSize);
                    int vis = 0;
                    for (int oi = 0; oi < nObs; oi++)
                    {
                        int bIdx = (t * nObs + oi) * 6;
                        var obs = new Point3d(observerSeq[bIdx], observerSeq[bIdx+1], observerSeq[bIdx+2]);
                        if (obs.DistanceToSquared(vox) > maxR2) continue;
                        bool blocked = accel != null ? accel.IsBlocked(obs, vox)
                                                     : AsymUtil.Visibility(obs, vox, obstacles) < 0.5;
                        if (!blocked) vis++;
                    }
                    step[vi] = nObs > 0 ? (double)vis / nObs : 0.0;
                }

                // Accumulate
                for (int vi = 0; vi < total; vi++)
                {
                    double v = step[vi];
                    if (v < 1e-9) { curBlind[vi]++; if (curBlind[vi] > blind[vi]) blind[vi] = curBlind[vi]; }
                    else { curBlind[vi] = 0; }

                    switch (mode)
                    {
                        case 0: if (v > field[vi]) field[vi] = v; break;
                        case 1: if (v < field[vi]) field[vi] = v; break;
                        case 2: field[vi] += v; break;
                        default: field[vi] *= (1.0 + v); break;
                    }
                }
            }

            if (mode == 3) for (int vi = 0; vi < total; vi++) field[vi] -= 1.0;
            if (nSteps == 0) Array.Clear(field, 0, total);
            return (field, blind);
        }

        // ── Persistence ───────────────────────────────────────────────────────

        public override bool Write(GH_IWriter writer)
        {
            writer.SetInt32("TOverlayMode", Mode);
            return base.Write(writer);
        }
        public override bool Read(GH_IReader reader)
        {
            if (reader.ItemExists("TOverlayMode")) Mode = reader.GetInt32("TOverlayMode");
            return base.Read(reader);
        }

        public override GH_Exposure Exposure => GH_Exposure.primary;
        protected override System.Drawing.Bitmap Icon => IconLoader.Get("temporaloverlay_icon");
        public override Guid ComponentGuid => new Guid("9F5A0011-A5E2-4B11-9C77-0F1E2D3C5111");
    }
}
