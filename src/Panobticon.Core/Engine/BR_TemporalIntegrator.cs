using System.Collections.Generic;
using Rhino.Geometry;

namespace Panobticon.Core
{
    /// <summary>
    /// Time-domain analysis of moving observers (patrols / sweeping cameras).
    /// Provides instantaneous sampling and the time-integrated exposure field,
    /// which is the genuinely novel measure relative to static isovist analysis.
    /// </summary>
    public static class BR_TemporalIntegrator
    {
        /// <summary>Sample an observer's position and direction along a patrol path at normalized time t in [0,1].</summary>
        public static BR_GazeData SampleAlongPath(
            Curve path, double t,
            double power, double maxDist, double fov, double beta,
            Point3d? lookAt = null)
        {
            Interval dom = path.Domain;
            double p = dom.ParameterAt(t < 0 ? 0 : (t > 1 ? 1 : t));
            Point3d pos = path.PointAt(p);

            Vector3d dir;
            if (lookAt.HasValue) dir = lookAt.Value - pos;
            else dir = path.TangentAt(p);
            if (dir.Length > 1e-12) dir.Unitize();

            return new BR_GazeData(pos, dir, power, maxDist, fov, beta);
        }

        /// <summary>
        /// Time-averaged psychological pressure at each sample point over a patrol
        /// cycle discretized into <paramref name="steps"/> time slices.
        /// Static observers (if any) are added at every slice.
        /// </summary>
        public static double[] TimeIntegratedExposure(
            IList<Point3d> samplePoints,
            Curve patrolPath, int steps,
            double power, double maxDist, double fov, double beta, Point3d? lookAt,
            IList<BR_GazeData> staticGazes,
            IList<GeometryBase> obstacles,
            bool highResLOD, double kappa,
            BR_SimulationSettings s)
        {
            if (s == null) s = BR_SimulationSettings.Default;
            if (steps < 1) steps = 1;

            var accum = new double[samplePoints.Count];

            for (int k = 0; k < steps; k++)
            {
                double t = steps == 1 ? 0.0 : (double)k / (steps - 1);

                var gazes = new List<BR_GazeData>();
                if (staticGazes != null) gazes.AddRange(staticGazes);
                if (patrolPath != null)
                    gazes.Add(SampleAlongPath(patrolPath, t, power, maxDist, fov, beta, lookAt));

                for (int i = 0; i < samplePoints.Count; i++)
                {
                    var pr = BR_FieldSolver.EvaluatePoint(samplePoints[i], gazes, obstacles, highResLOD, kappa, s);
                    accum[i] += BR_PhysicsEngine.CalculatePsychologicalPressure(pr.RawForce, 0.0, s);
                }
            }

            for (int i = 0; i < accum.Length; i++) accum[i] /= steps;
            return accum;
        }
    
        /// <summary>
        /// Time-RESOLVED exposure: preserves E(p,t) for every slice instead of averaging.
        /// This is the engine behind dynamic surveillance (3a) — temporal blind intervals,
        /// flicker, first-seen time. Static observers are added at every slice.
        /// </summary>
        public static BR_TemporalSeries TimeSeriesExposure(
            IList<Point3d> samplePoints,
            Curve patrolPath, int steps,
            double power, double maxDist, double fov, double beta, Point3d? lookAt,
            IList<BR_GazeData> staticGazes,
            IList<GeometryBase> obstacles,
            bool highResLOD, double kappa, double threshold,
            BR_SimulationSettings s)
        {
            if (s == null) s = BR_SimulationSettings.Default;
            if (steps < 1) steps = 1;

            var series = new BR_TemporalSeries(steps, samplePoints);
            double maxV = 0.0;

            for (int k = 0; k < steps; k++)
            {
                double t = steps == 1 ? 0.0 : (double)k / (steps - 1);

                var gazes = new List<BR_GazeData>();
                if (staticGazes != null) gazes.AddRange(staticGazes);
                if (patrolPath != null)
                    gazes.Add(SampleAlongPath(patrolPath, t, power, maxDist, fov, beta, lookAt));

                for (int i = 0; i < samplePoints.Count; i++)
                {
                    var pr = BR_FieldSolver.EvaluatePoint(samplePoints[i], gazes, obstacles, highResLOD, kappa, s);
                    double e = BR_PhysicsEngine.CalculatePsychologicalPressure(pr.RawForce, 0.0, s);
                    series.Exposure[i][k] = e;
                    if (e > maxV) maxV = e;
                }
            }

            // normalize to [0,1] across the whole field, then derive measures
            if (maxV > 1e-9)
                for (int i = 0; i < series.Exposure.Length; i++)
                    for (int k = 0; k < steps; k++)
                        series.Exposure[i][k] /= maxV;

            series.ComputeMeasures(threshold);
            return series;
        }

        /// <summary>
        /// Time-RESOLVED gaze G(p,t): at each slice, how much each point can see the moving
        /// observer(s) back. Geometric term = apparent angular size (size/d) with occlusion;
        /// cognitive term = exp(-d/range). Mode: 0 Geo, 1 Cog, 2 Blend (Geo^a * Cog^(1-a)).
        /// Returns a jagged [point][step] array, normalized to [0,1] across the field.
        /// </summary>
        public static double[][] TimeSeriesGaze(
            IList<Point3d> samplePoints,
            Curve patrolPath, int steps,
            double range, double obsSize, int mode, double alpha,
            IList<Point3d> staticObservers,
            IList<GeometryBase> obstacles,
            BR_SpatialAccelerator accel = null)
        {
            if (steps < 1) steps = 1;
            if (alpha < 0) alpha = 0; if (alpha > 1) alpha = 1;

            int n = samplePoints.Count;
            var geo = new double[n][];
            var cog = new double[n][];
            for (int i = 0; i < n; i++) { geo[i] = new double[steps]; cog[i] = new double[steps]; }

            bool needGeo = (mode == 0 || mode == 2);
            bool needCog = (mode == 1 || mode == 2);

            for (int k = 0; k < steps; k++)
            {
                double t = steps == 1 ? 0.0 : (double)k / (steps - 1);

                var obs = new List<Point3d>();
                if (staticObservers != null) obs.AddRange(staticObservers);
                if (patrolPath != null)
                {
                    Interval dom = patrolPath.Domain;
                    obs.Add(patrolPath.PointAt(dom.ParameterAt(t)));
                }

                for (int i = 0; i < n; i++)
                {
                    double gs = 0.0, cs = 0.0;
                    for (int j = 0; j < obs.Count; j++)
                    {
                        double d = samplePoints[i].DistanceTo(obs[j]);
                        if (d > range) continue;
                        if (d < 1e-9) { gs += 1.0; cs += 1.0; continue; }
                        if (needGeo)
                        {
                            double vis = AsymVisibility(samplePoints[i], obs[j], obstacles, accel);
                            if (vis > 0.0) gs += vis * (obsSize / d);
                        }
                        if (needCog) cs += System.Math.Exp(-d / range);
                    }
                    geo[i][k] = gs;
                    cog[i][k] = cs;
                }
            }

            NormalizeJagged(geo);
            NormalizeJagged(cog);

            var outG = new double[n][];
            for (int i = 0; i < n; i++)
            {
                outG[i] = new double[steps];
                for (int k = 0; k < steps; k++)
                {
                    if (mode == 0) outG[i][k] = geo[i][k];
                    else if (mode == 1) outG[i][k] = cog[i][k];
                    else outG[i][k] = System.Math.Pow(System.Math.Max(geo[i][k], 0.0), alpha)
                                    * System.Math.Pow(System.Math.Max(cog[i][k], 0.0), 1.0 - alpha);
                }
            }
            return outG;
        }

        // local binary line-of-sight (kept independent of the Components AsymUtil)
        private static double AsymVisibility(Point3d a, Point3d b, IList<GeometryBase> obstacles,
            BR_SpatialAccelerator accel = null)
        {
            if (obstacles == null || obstacles.Count == 0) return 1.0;
            IList<GeometryBase> candidates = accel != null ? accel.Query(a, b) : obstacles;
            Vector3d dir = b - a;
            double len = dir.Length;
            if (len < 1e-6) return 1.0;
            dir.Unitize();
            Point3d safeB = b - dir * (len * 0.01);
            var line = new Line(a, safeB);
            var curve = line.ToNurbsCurve();
            foreach (var g in candidates)
            {
                var brep = g as Brep;
                if (brep != null)
                {
                    Curve[] ov; Point3d[] pts;
                    Rhino.Geometry.Intersect.Intersection.CurveBrep(curve, brep, 0.01, out ov, out pts);
                    if (pts != null && pts.Length > 0) return 0.0;
                    continue;
                }
                var mesh = g as Mesh;
                if (mesh != null)
                {
                    int[] f; Point3d[] pts = Rhino.Geometry.Intersect.Intersection.MeshLine(mesh, line, out f);
                    if (pts != null && pts.Length > 0) return 0.0;
                }
            }
            return 1.0;
        }

        private static void NormalizeJagged(double[][] arr)
        {
            double max = 0.0;
            for (int i = 0; i < arr.Length; i++)
                for (int k = 0; k < arr[i].Length; k++)
                    if (arr[i][k] > max) max = arr[i][k];
            if (max <= 1e-9) return;
            for (int i = 0; i < arr.Length; i++)
                for (int k = 0; k < arr[i].Length; k++)
                    arr[i][k] /= max;
        }

    }
}
