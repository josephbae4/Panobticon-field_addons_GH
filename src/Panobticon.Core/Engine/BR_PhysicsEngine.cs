using System;
using Rhino.Geometry;

namespace Panobticon.Core
{
    /// <summary>
    /// Phenomenological gaze physics: inverse-square attenuation with atmospheric
    /// decay, FOV culling, and a sigmoid mapping to psychological pressure.
    /// All scale-sensitive terms are made dimensionless via BR_SimulationSettings.
    /// </summary>
    public static class BR_PhysicsEngine
    {
        /// <summary>
        /// Raw physical intensity of a single gaze at a target point.
        /// Returns 0 outside MaxDistance or the FOV cone.
        /// </summary>
        public static double CalculatePhysicalIntensity(BR_GazeData gaze, Point3d targetPos, BR_SimulationSettings s)
        {
            if (s == null) s = BR_SimulationSettings.Default;

            double d = gaze.ObserverPos.DistanceTo(targetPos);
            if (d > gaze.MaxDistance) return 0.0;

            // FOV culling. A zero/invalid direction disables the cone test (omni).
            Vector3d toTarget = targetPos - gaze.ObserverPos;
            if (toTarget.IsValid && toTarget.Length > 1e-12 && gaze.Direction.Length > 1e-12)
            {
                double angleDeg = Vector3d.VectorAngle(gaze.Direction, toTarget) * (180.0 / Math.PI);
                if (angleDeg > gaze.FOV * 0.5) return 0.0;
            }

            // Dimensionless distance keeps the field invariant to model units.
            double dEff = s.NormalizeByMaxDistance && gaze.MaxDistance > 1e-9
                ? d / gaze.MaxDistance
                : d;

            double attenuation = Math.Exp(-gaze.Beta * dEff) / (dEff * dEff + s.Epsilon);
            return gaze.Power * attenuation;
        }

        /// <summary>
        /// Maps accumulated raw force to a normalized pressure in [0,1] via a
        /// gained sigmoid: 1 / (1 + e^-(gain*force + eta)).
        /// </summary>
        public static double CalculatePsychologicalPressure(double rawForce, double toleranceEta, BR_SimulationSettings s)
        {
            if (rawForce <= 0.0) return 0.0;
            if (s == null) s = BR_SimulationSettings.Default;
            double x = s.SigmoidGain * rawForce + toleranceEta;
            return 1.0 / (1.0 + Math.Exp(-x));
        }
    }
}
