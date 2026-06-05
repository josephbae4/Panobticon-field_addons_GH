namespace Panobticon.Core
{
    /// <summary>
    /// Central, documented configuration for the simulation. Holding every constant
    /// here makes runs deterministic and reproducible (cf. the paper's appendix).
    /// </summary>
    public class BR_SimulationSettings
    {
        /// <summary>Singularity guard added to d^2 in the inverse-square law.</summary>
        public double Epsilon = 1e-4;

        /// <summary>
        /// Multiplicative gain (k) applied to raw force before the sigmoid.
        /// This is the tunable that controls field contrast and decouples the
        /// 0..1 mapping from absolute force magnitude.
        /// </summary>
        public double SigmoidGain = 1.0;

        /// <summary>
        /// When true the distance is divided by MaxDistance before attenuation,
        /// making the field dimensionless and invariant to model units (mm vs m).
        /// This fixes the scale-dependence of the original formulation.
        /// </summary>
        public bool NormalizeByMaxDistance = true;

        /// <summary>Intersection tolerance for occlusion ray tests.</summary>
        public double OcclusionTolerance = 1e-3;

        /// <summary>
        /// The sight line is shortened by this fraction of its length at the target
        /// end to avoid false self-intersections when the target lies on an obstacle.
        /// </summary>
        public double EndpointOffsetFraction = 0.01;

        /// <summary>Deterministic seed for any stochastic baseline (e.g. ray jitter).</summary>
        public int Seed = 12345;

        /// <summary>A shared default instance with documented defaults.</summary>
        public static BR_SimulationSettings Default => new BR_SimulationSettings();
    }
}
