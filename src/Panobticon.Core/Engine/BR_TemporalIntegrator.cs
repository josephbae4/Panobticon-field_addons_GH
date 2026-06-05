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
    }
}
