using Rhino.Geometry;

namespace Panobticon.Core
{
    /// <summary>
    /// Specification of a single observer (e.g. CCTV, guard) in the gaze field.
    /// Value type: kept as a struct so large observer arrays stay on the stack
    /// inside the solver's inner loops and avoid GC pressure.
    /// </summary>
    public struct BR_GazeData
    {
        /// <summary>World position of the observer (origin of the gaze).</summary>
        public Point3d ObserverPos;

        /// <summary>Primary line-of-sight direction (need not be unitized).</summary>
        public Vector3d Direction;

        /// <summary>Source intensity ("power") of the gaze before attenuation.</summary>
        public double Power;

        /// <summary>Absolute physical sight limit; beyond this, intensity is zero.</summary>
        public double MaxDistance;

        /// <summary>Field-of-view full angle in degrees (e.g. 120 human, 360 omni-cam).</summary>
        public double FOV;

        /// <summary>Atmospheric decay coefficient (Beta) applied over normalized distance.</summary>
        public double Beta;

        public BR_GazeData(Point3d pos, Vector3d dir, double power, double maxDist, double fov, double beta = 0.0)
        {
            ObserverPos = pos;
            Direction = dir;
            Power = power;
            MaxDistance = maxDist;
            FOV = fov;
            Beta = beta;
        }
    }
}
