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
    /// Visibility Field — 가시성 장을 네 가지 표현으로 계산.
    /// 좌클릭 탭으로 모드 전환:
    ///   0 Point   — 복셀 중심 이산 샘플 (빠른 프리뷰)
    ///   1 Line    — 레이트레이싱 시각화 (어디서 막혔나)
    ///   2 Surface — 2D Isovist 폴리곤 (커버리지 면적 m²)
    ///   3 Volume  — 3D 복셀 가시성 장 (층별·고도별 감시)
    /// C++ PanobticonCore.dll 사용; 로드 실패 시 C# 폴백.
    /// </summary>
    public class C06_VisibilityField : GH_Component
    {
        public int Mode = 0;
        public static readonly string[] ModeLabels = { "Point", "Line", "Surface", "Volume" };

        public C06_VisibilityField()
          : base("Visibility Field", "V-Field",
                 "Computes the 3D visibility field in four representations. Left-click tabs switch mode.",
                 "PANOBTICON FIELD", "6_Field3D") { }

        public override void CreateAttributes() => m_attributes = new VisibilityFieldAttributes(this);

        public void SetMode(int m)
        {
            if (m < 0) m = 0; if (m > 3) m = 3;
            if (Mode == m) return;
            RecordUndoEvent("VField Mode");
            Mode = m;
            ExpireSolution(true);
        }

        // ── Registration ──────────────────────────────────────────────────────

        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddPointParameter("Observers",  "O",   "Observer / CCTV positions.",                    GH_ParamAccess.list);
            p.AddGeometryParameter("Obstacles","X",   "Occluding geometry (Brep or Mesh).",            GH_ParamAccess.list);
            p.AddPointParameter("Origin",     "Org",  "Grid origin (bottom-left-front corner).",       GH_ParamAccess.item, new Point3d(0,0,0));
            p.AddNumberParameter("CellSize",  "CS",   "Voxel size for Point/Volume modes.",            GH_ParamAccess.item, 2.0);
            p.AddIntegerParameter("N",        "N",    "Grid cells per axis (NxNxN) for Point/Volume.", GH_ParamAccess.item, 5);
            p.AddNumberParameter("MaxRange",  "R",    "Maximum visibility range.",                     GH_ParamAccess.item, 30.0);
            p.AddIntegerParameter("RayCount", "RC",   "Ray count per observer for Line/Surface modes.",GH_ParamAccess.item, 360);
            p.AddNumberParameter("Threshold", "Th",   "Iso-value threshold for Volume voxel mesh.",    GH_ParamAccess.item, 0.1);
            p.AddIntegerParameter("LodFactor","LOD",  "Preview LOD: N is divided by this (1=full, 2=half, 4=quarter). Point/Volume only.", GH_ParamAccess.item, 1);
            p.AddVectorParameter("Directions","Dir",  "Viewing direction per observer (optional; default omnidirectional).",               GH_ParamAccess.list);
            p.AddNumberParameter("FovDeg",   "FOV",  "Field-of-view cone angle in degrees (default 360 = omnidirectional).",             GH_ParamAccess.item, 360.0);
            p[1].Optional = true;
            p[2].Optional = true;
            p[3].Optional = true;
            p[4].Optional = true;
            p[5].Optional = true;
            p[6].Optional = true;
            p[7].Optional = true;
            p[8].Optional = true;
            p[9].Optional = true;
            p[10].Optional = true;
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddPointParameter("Points",   "P",  "Voxel centre points [Point/Volume mode].",        GH_ParamAccess.list);
            p.AddNumberParameter("Values",  "V",  "Visibility value per point [0,1].",               GH_ParamAccess.list);
            p.AddLineParameter("Rays",      "L",  "Traced rays from observers [Line mode].",         GH_ParamAccess.list);
            p.AddPointParameter("HitPts",   "H",  "Ray hit / stop points [Line mode].",              GH_ParamAccess.list);
            p.AddMeshParameter("Mesh",      "M",  "Isovist surface [Surface] or voxel mesh [Volume].",GH_ParamAccess.item);
            p.AddGenericParameter("Field",  "F",  "BR_VisibilityField for downstream components.",   GH_ParamAccess.item);
        }

        // ── Solve ─────────────────────────────────────────────────────────────

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            var observers = new List<Point3d>();
            var obstaclesGoo = new List<IGH_Goo>();
            var origin = new Point3d(0, 0, 0);
            double cellSize = 2.0;
            int n = 5;
            double maxRange = 30.0;
            int rayCount = 360;
            double threshold = 0.1;
            int lodFactor = 1;
            var directions = new List<Vector3d>();
            double fovDeg = 360.0;

            if (!DA.GetDataList(0, observers) || observers.Count == 0) return;
            DA.GetDataList(1, obstaclesGoo);
            DA.GetData(2, ref origin);
            DA.GetData(3, ref cellSize);
            DA.GetData(4, ref n);
            DA.GetData(5, ref maxRange);
            DA.GetData(6, ref rayCount);
            DA.GetData(7, ref threshold);
            DA.GetData(8, ref lodFactor);
            DA.GetDataList(9, directions);
            DA.GetData(10, ref fovDeg);

            if (cellSize <= 0) cellSize = 1.0;
            if (n < 1) n = 1;
            if (maxRange <= 0) maxRange = 10.0;
            if (rayCount < 4) rayCount = 4;
            if (lodFactor < 1) lodFactor = 1;

            int effectiveN = Math.Max(1, n / lodFactor);
            if (lodFactor > 1)
                AddRuntimeMessage(GH_RuntimeMessageLevel.Warning,
                    $"Preview LOD {lodFactor}: N {n}→{effectiveN}. Set LodFactor=1 for full resolution.");

            var obstacles = AsymUtil.ToGeometry(obstaclesGoo);

            // Clear all outputs first
            DA.SetDataList(0, null);
            DA.SetDataList(1, null);
            DA.SetDataList(2, null);
            DA.SetDataList(3, null);
            DA.SetData(4, null);
            DA.SetData(5, null);

            switch (Mode)
            {
                case 0: SolvePoint(DA, observers, directions, obstacles, origin, cellSize, effectiveN, maxRange, fovDeg); break;
                case 1: SolveLine(DA, observers, obstacles, maxRange, rayCount); break;
                case 2: SolveSurface(DA, observers, obstacles, maxRange, rayCount); break;
                case 3: SolveVolume(DA, observers, directions, obstacles, origin, cellSize, effectiveN, maxRange, threshold, fovDeg); break;
            }
        }

        // ── Mode 0: Point ─────────────────────────────────────────────────────

        private void SolvePoint(IGH_DataAccess DA,
            List<Point3d> observers, List<Vector3d> directions, List<GeometryBase> obstacles,
            Point3d origin, double cellSize, int n, double maxRange, double fovDeg)
        {
            int nx = n, ny = n, nz = n;
            double[] obsArr  = FieldUtil.FlattenObservers(observers, directions);
            double[] triArr  = FieldUtil.FlattenTris(obstacles);
            double[] field   = new double[nx * ny * nz];

            if (PanobticonCoreBridge.IsAvailable)
            {
                field = PanobticonCoreBridge.CallComputeVisibilityField(
                    obsArr, observers.Count,
                    triArr, triArr.Length / 9,
                    origin.X, origin.Y, origin.Z,
                    cellSize, nx, ny, nz, maxRange, fovDeg);
            }
            else
            {
                field = CSharpVisibilityFallback(
                    observers, obstacles, origin, cellSize, nx, ny, nz, maxRange);
            }

            var pts = new List<Point3d>(nx * ny * nz);
            var vals = new List<double>(nx * ny * nz);
            for (int iz = 0; iz < nz; iz++)
            for (int iy = 0; iy < ny; iy++)
            for (int ix = 0; ix < nx; ix++)
            {
                pts.Add(new Point3d(
                    origin.X + (ix + 0.5) * cellSize,
                    origin.Y + (iy + 0.5) * cellSize,
                    origin.Z + (iz + 0.5) * cellSize));
                vals.Add(field[(iz * ny + iy) * nx + ix]);
            }

            DA.SetDataList(0, pts);
            DA.SetDataList(1, vals);

            var vf = new BR_VisibilityField(origin, cellSize, nx, ny, nz);
            vf.Field = field;
            vf.ComputeStats();
            DA.SetData(5, vf);
        }

        // ── Mode 1: Line ──────────────────────────────────────────────────────

        private void SolveLine(IGH_DataAccess DA,
            List<Point3d> observers, List<GeometryBase> obstacles,
            double maxRange, int rayCount)
        {
            var dirs   = FieldUtil.FibonacciSphere(rayCount);
            var rays   = new List<Line>(observers.Count * dirs.Length);
            var hits   = new List<Point3d>(observers.Count * dirs.Length);

            if (PanobticonCoreBridge.IsAvailable)
            {
                // Flatten dirs to double[] once; C++ BVH builds once per observer call
                double[] triArr  = FieldUtil.FlattenTris(obstacles);
                int      nTri    = triArr.Length / 9;
                double[] dirsArr = new double[dirs.Length * 3];
                for (int i = 0; i < dirs.Length; i++)
                {
                    dirsArr[i * 3]     = dirs[i].X;
                    dirsArr[i * 3 + 1] = dirs[i].Y;
                    dirsArr[i * 3 + 2] = dirs[i].Z;
                }
                foreach (var obs in observers)
                {
                    double[] hitArr = PanobticonCoreBridge.CallTraceRays(
                        obs.X, obs.Y, obs.Z, dirsArr, triArr, nTri, maxRange);
                    for (int i = 0; i < dirs.Length; i++)
                    {
                        var hitPt = new Point3d(hitArr[i*3], hitArr[i*3+1], hitArr[i*3+2]);
                        rays.Add(new Line(obs, hitPt));
                        hits.Add(hitPt);
                    }
                }
            }
            else
            {
                var obsMesh = FieldUtil.MergeObstacleMesh(obstacles);
                foreach (var obs in observers)
                    foreach (var dir in dirs)
                    {
                        Point3d hitPt = FieldUtil.FirstHit(obs, dir, obsMesh, maxRange);
                        rays.Add(new Line(obs, hitPt));
                        hits.Add(hitPt);
                    }
            }

            DA.SetDataList(2, rays);
            DA.SetDataList(3, hits);
        }

        // ── Mode 2: Surface (2D Isovist) ──────────────────────────────────────

        private void SolveSurface(IGH_DataAccess DA,
            List<Point3d> observers, List<GeometryBase> obstacles,
            double maxRange, int rayCount)
        {
            var allMeshes = new List<Mesh>(observers.Count);

            if (PanobticonCoreBridge.IsAvailable)
            {
                double[] triArr = FieldUtil.FlattenTris(obstacles);
                int      nTri   = triArr.Length / 9;
                foreach (var obs in observers)
                {
                    double[] bndArr = PanobticonCoreBridge.CallComputeIsovist2D(
                        obs.X, obs.Y, obs.Z, rayCount, triArr, nTri, maxRange);
                    var boundary = new List<Point3d>(rayCount);
                    for (int i = 0; i < rayCount; i++)
                        boundary.Add(new Point3d(bndArr[i*3], bndArr[i*3+1], bndArr[i*3+2]));
                    Mesh iso = FieldUtil.IsovistMesh(obs, boundary);
                    if (iso != null) allMeshes.Add(iso);
                }
            }
            else
            {
                var obsMesh = FieldUtil.MergeObstacleMesh(obstacles);
                var dirs2D  = FieldUtil.Radial2D(rayCount);
                foreach (var obs in observers)
                {
                    var boundary = new List<Point3d>(rayCount);
                    foreach (var dir in dirs2D)
                    {
                        var dir3d = new Vector3d(dir.X, dir.Y, 0);
                        boundary.Add(FieldUtil.FirstHit(obs, dir3d, obsMesh, maxRange));
                    }
                    Mesh iso = FieldUtil.IsovistMesh(obs, boundary);
                    if (iso != null) allMeshes.Add(iso);
                }
            }

            if (allMeshes.Count == 0) return;
            var merged = new Mesh();
            foreach (var m in allMeshes) merged.Append(m);
            merged.Compact();
            DA.SetData(4, merged);
        }

        // ── Mode 3: Volume ────────────────────────────────────────────────────

        private void SolveVolume(IGH_DataAccess DA,
            List<Point3d> observers, List<Vector3d> directions, List<GeometryBase> obstacles,
            Point3d origin, double cellSize, int n, double maxRange, double threshold, double fovDeg)
        {
            int nx = n, ny = n, nz = n;
            double[] obsArr = FieldUtil.FlattenObservers(observers, directions);
            double[] triArr = FieldUtil.FlattenTris(obstacles);
            double[] field;

            if (PanobticonCoreBridge.IsAvailable)
            {
                field = PanobticonCoreBridge.CallComputeVisibilityField(
                    obsArr, observers.Count,
                    triArr, triArr.Length / 9,
                    origin.X, origin.Y, origin.Z,
                    cellSize, nx, ny, nz, maxRange, fovDeg);
            }
            else
            {
                field = CSharpVisibilityFallback(
                    observers, obstacles, origin, cellSize, nx, ny, nz, maxRange);
            }

            // Output voxel centre points + values (same as Point mode, for DisplayConductor)
            var pts  = new List<Point3d>(nx * ny * nz);
            var vals = new List<double>(nx * ny * nz);
            for (int iz = 0; iz < nz; iz++)
            for (int iy = 0; iy < ny; iy++)
            for (int ix = 0; ix < nx; ix++)
            {
                pts.Add(new Point3d(
                    origin.X + (ix + 0.5) * cellSize,
                    origin.Y + (iy + 0.5) * cellSize,
                    origin.Z + (iz + 0.5) * cellSize));
                vals.Add(field[(iz * ny + iy) * nx + ix]);
            }
            DA.SetDataList(0, pts);
            DA.SetDataList(1, vals);

            // Box mesh for visible voxels
            Mesh vmesh = FieldUtil.VoxelBoxMesh(
                field, origin.X, origin.Y, origin.Z, cellSize, nx, ny, nz, threshold);
            if (vmesh != null) DA.SetData(4, vmesh);

            // Field object for downstream
            var vf = new BR_VisibilityField(origin, cellSize, nx, ny, nz);
            vf.Field = field;
            vf.ComputeStats();
            DA.SetData(5, vf);
        }

        // ── C# fallback (no DLL) ─────────────────────────────────────────────

        private static double[] CSharpVisibilityFallback(
            List<Point3d> observers, List<GeometryBase> obstacles,
            Point3d origin, double cellSize, int nx, int ny, int nz, double maxRange)
        {
            var accel = Panobticon.Core.BR_SpatialAccelerator.GetOrCreate(obstacles);
            double maxR2 = maxRange * maxRange;
            int total = nx * ny * nz;
            var field = new double[total];

            for (int vi = 0; vi < total; vi++)
            {
                int iz = vi / (nx * ny), rem = vi % (nx * ny);
                int iy = rem / nx, ix = rem % nx;
                var vox = new Point3d(
                    origin.X + (ix + 0.5) * cellSize,
                    origin.Y + (iy + 0.5) * cellSize,
                    origin.Z + (iz + 0.5) * cellSize);

                int visible = 0;
                foreach (var obs in observers)
                {
                    if (obs.DistanceToSquared(vox) > maxR2) continue;
                    double vis = (accel != null)
                        ? (accel.IsBlocked(obs, vox) ? 0.0 : 1.0)
                        : AsymUtil.Visibility(obs, vox, obstacles);
                    if (vis > 0.5) visible++;
                }
                field[vi] = (double)visible / observers.Count;
            }
            return field;
        }

        // ── Persistence ───────────────────────────────────────────────────────

        public override bool Write(GH_IWriter writer)
        {
            writer.SetInt32("VFieldMode", Mode);
            return base.Write(writer);
        }
        public override bool Read(GH_IReader reader)
        {
            if (reader.ItemExists("VFieldMode")) Mode = reader.GetInt32("VFieldMode");
            return base.Read(reader);
        }

        public override GH_Exposure Exposure => GH_Exposure.primary;
        protected override System.Drawing.Bitmap Icon => IconLoader.Get("visibilityfield_icon");
        public override Guid ComponentGuid => new Guid("9F5A0010-A5E2-4B11-9C77-0F1E2D3C5110");
    }
}
