using Rhino.Geometry;

namespace Panobticon.Core
{
    /// <summary>
    /// Result record for one evaluated point of the surveillance field.
    /// Carries both the normalized pressure (for display/thresholds) and the
    /// raw accumulated force + resultant vector (for morphogenesis).
    /// </summary>
    public struct BR_FieldSample
    {
        public Point3d Position;

        /// <summary>Normalized psychological pressure in [0,1].</summary>
        public double Pressure;

        /// <summary>Raw accumulated physical force (unbounded, pre-sigmoid).</summary>
        public double RawForce;

        /// <summary>Behaviour-adjusted resultant direction (escape/attraction).</summary>
        public Vector3d Resultant;

        public BR_FieldSample(Point3d position, double pressure, double rawForce, Vector3d resultant)
        {
            Position = position;
            Pressure = pressure;
            RawForce = rawForce;
            Resultant = resultant;
        }
    }
}
