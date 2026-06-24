using System;
using System.Collections.Generic;
using Grasshopper.Kernel.Types;
using Rhino.Geometry;
using Rhino.Geometry.Intersect;

namespace Panobticon.Components
{
    /// <summary>Shared helpers for the asymmetry (Exposure / Gaze) components.</summary>
    internal static class AsymUtil
    {
        /// <summary>Unwrap GH geometry goo into a flat GeometryBase list (Brep/Mesh/Surface).</summary>
        public static List<GeometryBase> ToGeometry(List<IGH_Goo> goos)
        {
            var list = new List<GeometryBase>();
            if (goos == null) return list;
            foreach (var g in goos)
            {
                if (g == null) continue;
                GeometryBase geo = null;
                if (g is GH_Brep gb) geo = gb.Value;
                else if (g is GH_Mesh gm) geo = gm.Value;
                else if (g is GH_Surface gs && gs.Value != null) geo = gs.Value.ToBrep();
                else { var gen = g as IGH_GeometricGoo; if (gen != null) geo = GH_Convert.ToGeometryBase(g); }
                if (geo != null) list.Add(geo);
            }
            return list;
        }

        /// <summary>
        /// Binary line-of-sight: 1.0 if a clear, 0.0 if blocked by any obstacle.
        /// Pulls the endpoint back slightly to avoid false self-hits on surfaces.
        /// </summary>
        public static double Visibility(Point3d a, Point3d b, List<GeometryBase> obstacles)
        {
            if (obstacles == null || obstacles.Count == 0) return 1.0;
            Vector3d dir = b - a;
            double len = dir.Length;
            if (len < 1e-6) return 1.0;
            dir.Unitize();
            Point3d safeB = b - dir * (len * 0.01);
            var line = new Line(a, safeB);
            var curve = line.ToNurbsCurve();

            foreach (var geo in obstacles)
            {
                if (geo is Brep brep)
                {
                    Curve[] ov; Point3d[] pts;
                    Intersection.CurveBrep(curve, brep, 0.01, out ov, out pts);
                    if (pts != null && pts.Length > 0) return 0.0;
                }
                else if (geo is Mesh mesh)
                {
                    int[] f; Point3d[] pts = Intersection.MeshLine(mesh, line, out f);
                    if (pts != null && pts.Length > 0) return 0.0;
                }
            }
            return 1.0;
        }

        /// <summary>Normalize a raw array to [0,1] by its max.</summary>
        public static List<double> Normalize(double[] raw)
        {
            double max = 0.0;
            for (int i = 0; i < raw.Length; i++) if (raw[i] > max) max = raw[i];
            var outv = new List<double>(raw.Length);
            for (int i = 0; i < raw.Length; i++) outv.Add(max > 1e-9 ? raw[i] / max : 0.0);
            return outv;
        }
    }
}
