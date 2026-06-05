using System.Collections.Generic;
using System.Threading.Tasks;
using Rhino.Geometry;

namespace Panobticon.Core
{
    /// <summary>
    /// Central, parallelized evaluator of the surveillance field. All heavy
    /// observer x sample loops live here so the Grasshopper components stay thin
    /// and every consumer shares one verified implementation.
    /// </summary>
    public static class BR_FieldSolver
    {
        /// <summary>Per-point evaluation result shared by the formation components.</summary>
        public struct PointResult
        {
            /// <summary>Raw accumulated force at the point.</summary>
            public double RawForce;
            /// <summary>Escape direction = sum of unit(point - observer) * force (points away).</summary>
            public Vector3d Escape;
        }

        /// <summary>
        /// Evaluate raw force and escape vector at a single point. Convention:
        /// the escape vector points AWAY from observers (toward safety).
        /// </summary>
        public static PointResult EvaluatePoint(
            Point3d point,
            IList<BR_GazeData> gazes,
            IList<GeometryBase> obstacles,
            bool highResLOD, double kappa,
            BR_SimulationSettings s)
        {
            if (s == null) s = BR_SimulationSettings.Default;

            double forceSum = 0.0;
            Vector3d escape = Vector3d.Zero;

            for (int j = 0; j < gazes.Count; j++)
            {
                BR_GazeData gaze = gazes[j];

                // Cull by distance / FOV BEFORE the expensive occlusion test.
                double intensity = BR_PhysicsEngine.CalculatePhysicalIntensity(gaze, point, s);
                if (intensity <= 0.0) continue;

                double vis = BR_OcclusionLogic.GetVisibilityFactor(
                    gaze.ObserverPos, point, obstacles, highResLOD, kappa, s);
                if (vis <= 0.0) continue;

                double force = intensity * vis;
                forceSum += force;

                Vector3d away = point - gaze.ObserverPos;
                if (away.Length > 1e-12)
                {
                    away.Unitize();
                    escape += away * force;
                }
            }

            return new PointResult { RawForce = forceSum, Escape = escape };
        }

        /// <summary>
        /// Solve the full field for a list of subjects (parallel over subjects).
        /// Behaviour mapping: Static -> zero vector; Dynamic -> escape (away);
        /// Target -> reversed (toward observers).
        /// </summary>
        public static BR_FieldSample[] SolveField(
            IList<BR_SubjectData> subjects,
            IList<BR_GazeData> gazes,
            IList<GeometryBase> obstacles,
            bool highResLOD, double kappa,
            BR_SimulationSettings s,
            bool parallel = true)
        {
            if (s == null) s = BR_SimulationSettings.Default;
            var results = new BR_FieldSample[subjects.Count];

            void Body(int i)
            {
                BR_SubjectData subj = subjects[i];
                PointResult pr = EvaluatePoint(subj.Position, gazes, obstacles, highResLOD, kappa, s);

                double pressure = BR_PhysicsEngine.CalculatePsychologicalPressure(pr.RawForce, subj.Tolerance, s);

                Vector3d v = pr.Escape;
                switch (subj.BehaviorType)
                {
                    case (int)BR_Behavior.Static:
                        v = Vector3d.Zero;
                        break;
                    case (int)BR_Behavior.Target:
                        v.Reverse(); // attracted: point toward observers
                        break;
                    // Dynamic (1) keeps the escape (away) vector as-is.
                }

                results[i] = new BR_FieldSample(subj.Position, pressure, pr.RawForce, v);
            }

            if (parallel && subjects.Count > 64)
                Parallel.For(0, subjects.Count, Body);
            else
                for (int i = 0; i < subjects.Count; i++) Body(i);

            return results;
        }
    }
}
