using System;
using System.Collections.Generic;
using Rhino.Geometry;
using Rhino.Geometry.Intersect;

namespace Panobticon.Core
{
    /// <summary>
    /// AABB 격자 버킷 기반 공간 가속 구조.
    /// 장애물 전수 차폐 검사를 근처 버킷 내 후보로 한정해 ~50-100배 가속.
    /// 컴포넌트는 GetOrCreate만 호출하면 됨 — 캐싱/생성은 투명하게 처리.
    /// </summary>
    public class BR_SpatialAccelerator
    {
        private static readonly Dictionary<int, BR_SpatialAccelerator> _cache = new Dictionary<int, BR_SpatialAccelerator>();

        private readonly List<GeometryBase> _obstacles;
        private readonly Dictionary<long, List<int>> _buckets = new Dictionary<long, List<int>>();
        private readonly double _cellSize;

        // ---- public API ----

        /// <summary>캐시 키: Count + 첫/중간/끝 장애물 bbox 중심 해시.</summary>
        public static int ComputeCacheKey(IList<GeometryBase> obstacles)
        {
            if (obstacles == null || obstacles.Count == 0) return 0;
            int n = obstacles.Count;
            int h = n;
            int[] idx = { 0, n / 2, n - 1 };
            foreach (int i in idx)
            {
                var bb = obstacles[i].GetBoundingBox(false);
                var c = bb.Center;
                unchecked
                {
                    h = h * 31 + (int)(c.X * 100);
                    h = h * 31 + (int)(c.Y * 100);
                    h = h * 31 + (int)(c.Z * 100);
                }
            }
            return h;
        }

        /// <summary>진입점: 컴포넌트는 이것만 호출. 기존 accel이 있으면 재사용, 없으면 생성.</summary>
        public static BR_SpatialAccelerator GetOrCreate(IList<GeometryBase> obstacles, double cellSize = 0)
        {
            if (obstacles == null || obstacles.Count == 0) return null;
            int key = ComputeCacheKey(obstacles);
            if (_cache.TryGetValue(key, out var existing)) return existing;
            if (cellSize <= 0) cellSize = AutoCellSize(obstacles);
            var accel = new BR_SpatialAccelerator(obstacles, cellSize);
            _cache[key] = accel;
            return accel;
        }

        /// <summary>레이 근처 후보 장애물 (bbox 걸치는 버킷에서 수집, HashSet 중복 제거).</summary>
        public List<GeometryBase> Query(Point3d a, Point3d b)
        {
            var bb = new BoundingBox(a, b);
            int x0 = (int)Math.Floor(bb.Min.X / _cellSize);
            int y0 = (int)Math.Floor(bb.Min.Y / _cellSize);
            int z0 = (int)Math.Floor(bb.Min.Z / _cellSize);
            int x1 = (int)Math.Floor(bb.Max.X / _cellSize);
            int y1 = (int)Math.Floor(bb.Max.Y / _cellSize);
            int z1 = (int)Math.Floor(bb.Max.Z / _cellSize);

            var seen = new HashSet<int>();
            for (int xi = x0; xi <= x1; xi++)
            for (int yi = y0; yi <= y1; yi++)
            for (int zi = z0; zi <= z1; zi++)
            {
                long k = BucketKey(xi, yi, zi);
                if (_buckets.TryGetValue(k, out var list))
                    foreach (int idx in list) seen.Add(idx);
            }

            var result = new List<GeometryBase>(seen.Count);
            foreach (int idx in seen) result.Add(_obstacles[idx]);
            return result;
        }

        /// <summary>차폐 여부 (Query + 교차검사, AsymUtil과 동일 로직).</summary>
        public bool IsBlocked(Point3d a, Point3d b)
        {
            var candidates = Query(a, b);
            Vector3d dir = b - a;
            double len = dir.Length;
            if (len < 1e-6) return false;
            dir.Unitize();
            Point3d safeB = b - dir * (len * 0.01);
            var line = new Line(a, safeB);
            var curve = line.ToNurbsCurve();
            foreach (var geo in candidates)
            {
                if (geo is Brep brep)
                {
                    Curve[] ov; Point3d[] pts;
                    Intersection.CurveBrep(curve, brep, 0.01, out ov, out pts);
                    if (pts != null && pts.Length > 0) return true;
                }
                else if (geo is Mesh mesh)
                {
                    int[] f; Point3d[] pts = Intersection.MeshLine(mesh, line, out f);
                    if (pts != null && pts.Length > 0) return true;
                }
            }
            return false;
        }

        /// <summary>자동 셀 크기: 장애물 평균 대각선 * 1.5 (앞 50개 샘플).</summary>
        public static double AutoCellSize(IList<GeometryBase> obstacles)
        {
            int sampleCount = Math.Min(50, obstacles.Count);
            double sum = 0.0;
            for (int i = 0; i < sampleCount; i++)
            {
                var bb = obstacles[i].GetBoundingBox(false);
                Vector3d diag = bb.Max - bb.Min;
                sum += diag.Length;
            }
            double avg = sampleCount > 0 ? sum / sampleCount : 10.0;
            return Math.Max(avg * 1.5, 1.0);
        }

        // ---- private ----

        private BR_SpatialAccelerator(IList<GeometryBase> obstacles, double cellSize)
        {
            _cellSize = cellSize;
            _obstacles = new List<GeometryBase>(obstacles);
            for (int i = 0; i < _obstacles.Count; i++)
            {
                var bb = _obstacles[i].GetBoundingBox(false);
                bb.Inflate(cellSize * 0.1);
                int x0 = (int)Math.Floor(bb.Min.X / cellSize);
                int y0 = (int)Math.Floor(bb.Min.Y / cellSize);
                int z0 = (int)Math.Floor(bb.Min.Z / cellSize);
                int x1 = (int)Math.Floor(bb.Max.X / cellSize);
                int y1 = (int)Math.Floor(bb.Max.Y / cellSize);
                int z1 = (int)Math.Floor(bb.Max.Z / cellSize);
                for (int xi = x0; xi <= x1; xi++)
                for (int yi = y0; yi <= y1; yi++)
                for (int zi = z0; zi <= z1; zi++)
                {
                    long k = BucketKey(xi, yi, zi);
                    if (!_buckets.TryGetValue(k, out var list))
                        _buckets[k] = list = new List<int>();
                    list.Add(i);
                }
            }
        }

        private static long BucketKey(int x, int y, int z)
        {
            unchecked { return (long)x * 1299709L ^ (long)y * 999983L ^ (long)z * 104729L; }
        }
    }
}
