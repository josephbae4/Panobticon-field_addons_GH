using System;
using System.Collections.Generic;
using Rhino.Geometry;
using Rhino.Geometry.Intersect;

namespace Panobticon.Core
{
    /// <summary>
    /// Line-of-sight analysis. Binary mode short-circuits on the first hit (fast);
    /// high-resolution mode accumulates penetration layers and applies a per-layer
    /// transmittance kappa, modelling anisotropic / semi-transparent media.
    /// </summary>
    public static class BR_OcclusionLogic
    {
        /// <summary>
        /// Returns a visibility factor in [0,1]. 1 = fully visible, 0 = fully blocked.
        /// </summary>
        public static double GetVisibilityFactor(
            Point3d observer, Point3d target,
            IList<GeometryBase> obstacles,
            bool highResLOD, double kappa,
            BR_SimulationSettings s)
        {
            if (s == null) s = BR_SimulationSettings.Default;
            if (obstacles == null || obstacles.Count == 0) return 1.0;

            Vector3d dir = target - observer;
            double len = dir.Length;
            if (len < s.OcclusionTolerance) return 1.0; // coincident points
            dir.Unitize();

            // Pull the line back from the target so a target lying ON an obstacle
            // surface does not register a false self-intersection.
            Point3d safeTarget = target - dir * (len * s.EndpointOffsetFraction);
            Line sightLine = new Line(observer, safeTarget);
            Curve sightCurve = sightLine.ToNurbsCurve(); // built once, reused below

            int totalHits = 0;
            for (int i = 0; i < obstacles.Count; i++)
            {
                GeometryBase geo = obstacles[i];
                if (geo == null) continue;

                if (geo is Brep brep)
                {
                    Curve[] overlap;
                    Point3d[] pts;
                    Intersection.CurveBrep(sightCurve, brep, s.OcclusionTolerance, out overlap, out pts);
                    if (pts != null && pts.Length > 0)
                    {
                        if (!highResLOD) return 0.0;
                        totalHits += pts.Length;
                    }
                }
                else if (geo is Mesh mesh)
                {
                    int[] faceIds;
                    Point3d[] pts = Intersection.MeshLine(mesh, sightLine, out faceIds);
                    if (pts != null && pts.Length > 0)
                    {
                        if (!highResLOD) return 0.0;
                        totalHits += pts.Length;
                    }
                }
            }

            if (highResLOD && totalHits > 0)
            {
                double k = Math.Max(0.0, Math.Min(1.0, kappa));
                return Math.Pow(k, totalHits);
            }
            return 1.0;
        }
    }
}
