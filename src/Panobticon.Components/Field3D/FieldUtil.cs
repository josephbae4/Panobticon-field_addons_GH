using System;
using System.Collections.Generic;
using Grasshopper.Kernel.Types;
using Rhino.Geometry;
using Rhino.Geometry.Intersect;

namespace Panobticon.Components
{
    /// <summary>
    /// Shared helpers for 6_Field3D components:
    ///  - Obstacle geometry → merged Mesh (for fast MeshLine ray tests)
    ///  - Obstacle geometry → flat double[] of triangle vertices (for C++ DLL)
    ///  - Uniform sphere / 2-D radial direction generation
    /// </summary>
    internal static class FieldUtil
    {
        // ── Obstacle → Mesh ───────────────────────────────────────────────────

        /// <summary>
        /// Converts a list of GeometryBase (Brep / Mesh) into a single merged Mesh.
        /// Returns null when obstacles is empty or conversion yields nothing.
        /// </summary>
        public static Mesh MergeObstacleMesh(IList<GeometryBase> obstacles)
        {
            if (obstacles == null || obstacles.Count == 0) return null;
            var merged = new Mesh();
            var mp = MeshingParameters.FastRenderMesh;
            foreach (var geo in obstacles)
            {
                if (geo is Mesh m)
                {
                    merged.Append(m);
                }
                else if (geo is Brep b)
                {
                    Mesh[] ms = Mesh.CreateFromBrep(b, mp);
                    if (ms == null) continue;
                    foreach (var bm in ms) merged.Append(bm);
                }
            }
            if (merged.Faces.Count == 0) return null;
            merged.Compact();
            return merged;
        }

        // ── Observer flat array (for C++ DLL) ────────────────────────────────

        /// <summary>
        /// Flattens observer positions + directions to double[nObs*6]: [x,y,z,dx,dy,dz,...].
        /// When dirs is null or shorter than pts, missing entries use (0,0,0) = omnidirectional.
        /// </summary>
        public static double[] FlattenObservers(IList<Point3d> pts, IList<Vector3d> dirs)
        {
            int n = pts.Count;
            var arr = new double[n * 6];
            for (int i = 0; i < n; i++)
            {
                arr[i * 6]     = pts[i].X;
                arr[i * 6 + 1] = pts[i].Y;
                arr[i * 6 + 2] = pts[i].Z;
                if (dirs != null && i < dirs.Count)
                {
                    arr[i * 6 + 3] = dirs[i].X;
                    arr[i * 6 + 4] = dirs[i].Y;
                    arr[i * 6 + 5] = dirs[i].Z;
                }
                // else dx=dy=dz=0.0 (omnidirectional)
            }
            return arr;
        }

        // ── Obstacle → triangle flat array (for C++ DLL) ─────────────────────

        /// <summary>
        /// Flattens obstacles to a double[] of triangle vertices [v0x,v0y,v0z, v1x,v1y,v1z, v2x,v2y,v2z, ...].
        /// </summary>
        public static double[] FlattenTris(IList<GeometryBase> obstacles)
        {
            var tris = new List<double>();
            var mp = MeshingParameters.FastRenderMesh;
            foreach (var geo in obstacles)
            {
                Mesh m = geo as Mesh;
                if (m == null && geo is Brep b)
                {
                    Mesh[] ms = Mesh.CreateFromBrep(b, mp);
                    if (ms == null) continue;
                    foreach (var bm in ms) AppendMeshTris(bm, tris);
                    continue;
                }
                if (m != null) AppendMeshTris(m, tris);
            }
            return tris.ToArray();
        }

        private static void AppendMeshTris(Mesh m, List<double> tris)
        {
            var v = m.Vertices;
            foreach (var f in m.Faces)
            {
                var a = v[f.A]; var b2 = v[f.B]; var c = v[f.C];
                tris.Add(a.X); tris.Add(a.Y); tris.Add(a.Z);
                tris.Add(b2.X); tris.Add(b2.Y); tris.Add(b2.Z);
                tris.Add(c.X); tris.Add(c.Y); tris.Add(c.Z);
                if (f.IsQuad)
                {
                    var d = v[f.D];
                    tris.Add(a.X); tris.Add(a.Y); tris.Add(a.Z);
                    tris.Add(c.X); tris.Add(c.Y); tris.Add(c.Z);
                    tris.Add(d.X); tris.Add(d.Y); tris.Add(d.Z);
                }
            }
        }

        // ── Direction generators ──────────────────────────────────────────────

        /// <summary>Fibonacci-sphere uniform directions in 3D (unit vectors).</summary>
        public static Vector3d[] FibonacciSphere(int n)
        {
            const double golden = 2.39996322972865332;  // 2π / φ
            var dirs = new Vector3d[n];
            for (int i = 0; i < n; i++)
            {
                double phi   = Math.Acos(1 - 2.0 * (i + 0.5) / n);
                double theta = golden * i;
                dirs[i] = new Vector3d(
                    Math.Sin(phi) * Math.Cos(theta),
                    Math.Sin(phi) * Math.Sin(theta),
                    Math.Cos(phi));
            }
            return dirs;
        }

        /// <summary>Radial 2D directions in XY plane (unit vectors, n evenly spaced).</summary>
        public static Vector3d[] Radial2D(int n)
        {
            var dirs = new Vector3d[n];
            for (int i = 0; i < n; i++)
            {
                double a = 2 * Math.PI * i / n;
                dirs[i] = new Vector3d(Math.Cos(a), Math.Sin(a), 0);
            }
            return dirs;
        }

        // ── Ray casting helpers ───────────────────────────────────────────────

        /// <summary>
        /// First intersection of (origin + t*dir) with the merged obstacle mesh.
        /// Returns hit point, or origin + dir*maxRange when no hit.
        /// dir need not be unit-length.
        /// </summary>
        public static Point3d FirstHit(Point3d origin, Vector3d dir, Mesh obsMesh, double maxRange)
        {
            Point3d endPt = origin + dir * maxRange;
            if (obsMesh == null) return endPt;

            var line = new Line(origin, endPt);
            int[] faceIds;
            Point3d[] hits = Intersection.MeshLine(obsMesh, line, out faceIds);
            if (hits == null || hits.Length == 0) return endPt;

            // Pick closest hit to origin
            Point3d best = hits[0];
            double bestD = origin.DistanceTo(best);
            for (int i = 1; i < hits.Length; i++)
            {
                double d = origin.DistanceTo(hits[i]);
                if (d < bestD) { bestD = d; best = hits[i]; }
            }
            return best;
        }

        // ── Volume mesh builder ───────────────────────────────────────────────

        /// <summary>
        /// Creates a merged box mesh for every voxel with vis >= threshold.
        /// Returns null when no voxels qualify.
        /// </summary>
        public static Mesh VoxelBoxMesh(
            double[] field, double originX, double originY, double originZ,
            double cellSize, int nx, int ny, int nz, double threshold)
        {
            var mesh = new Mesh();
            double h = cellSize * 0.5;
            for (int iz = 0; iz < nz; iz++)
            for (int iy = 0; iy < ny; iy++)
            for (int ix = 0; ix < nx; ix++)
            {
                if (field[(iz * ny + iy) * nx + ix] < threshold) continue;
                var center = new Point3d(
                    originX + (ix + 0.5) * cellSize,
                    originY + (iy + 0.5) * cellSize,
                    originZ + (iz + 0.5) * cellSize);
                var box = new Box(Plane.WorldXY,
                    new Interval(center.X - h, center.X + h),
                    new Interval(center.Y - h, center.Y + h),
                    new Interval(center.Z - h, center.Z + h));
                mesh.Append(Mesh.CreateFromBox(box, 1, 1, 1));
            }
            if (mesh.Faces.Count == 0) return null;
            mesh.Compact();
            return mesh;
        }

        // ── Isovist mesh (Surface mode) ───────────────────────────────────────

        /// <summary>
        /// Builds a 2D isovist mesh in the XY plane from pre-computed boundary points.
        /// Fan triangulation with observer at centre.
        /// </summary>
        public static Mesh IsovistMesh(Point3d observer, IList<Point3d> boundary)
        {
            if (boundary == null || boundary.Count < 2) return null;
            var mesh = new Mesh();
            int n = boundary.Count;
            mesh.Vertices.Add(observer);              // index 0 = centre
            for (int i = 0; i < n; i++)
                mesh.Vertices.Add(boundary[i]);       // indices 1..n
            for (int i = 0; i < n; i++)
                mesh.Faces.AddFace(0, i + 1, (i + 1) % n + 1);
            mesh.Normals.ComputeNormals();
            mesh.Compact();
            return mesh;
        }
    }
}
