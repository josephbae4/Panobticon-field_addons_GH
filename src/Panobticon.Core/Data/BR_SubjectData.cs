using Rhino.Geometry;

namespace Panobticon.Core
{
    /// <summary>Behavioural response of a subject to the surveillance field.</summary>
    public enum BR_Behavior
    {
        /// <summary>No movement; vector is zeroed.</summary>
        Static = 0,
        /// <summary>Evades surveillance; resultant points along the escape (away) direction.</summary>
        Dynamic = 1,
        /// <summary>Attracted to surveillance; resultant points toward observers.</summary>
        Target = 2
    }

    /// <summary>Specification of a single watched subject / evaluation point.</summary>
    public struct BR_SubjectData
    {
        /// <summary>World position of the subject.</summary>
        public Point3d Position;

        /// <summary>Psychological threshold (Eta). Lower = more sensitive to being watched.</summary>
        public double Tolerance;

        /// <summary>Behavioural response type.</summary>
        public int BehaviorType;

        public BR_SubjectData(Point3d pos, double tolerance = -5.0, int behavior = 0)
        {
            Position = pos;
            Tolerance = tolerance;
            BehaviorType = behavior;
        }
    }
}
