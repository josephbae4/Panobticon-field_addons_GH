using Rhino.Geometry;

namespace Panobticon.Core
{
    /// <summary>
    /// One analysis point carrying the full asymmetry quartet.
    /// Exposure (being-seen) and Gaze (seeing-back) are both normalized to [0,1]
    /// so that their difference is meaningful.
    /// </summary>
    public struct BR_AsymmetrySample
    {
        public Point3d Point;
        public double  Exposure;   // E(p): how much p is seen by observers
        public double  Gaze;       // G(p): how much p can see observers back
        public double  Asymmetry;  // E - G  (>0 = panoptic / watched-but-blind)
        public double  Power;      // G - E  (>0 = observer-like / sees-unseen)

        public BR_AsymmetrySample(Point3d pt, double e, double g)
        {
            Point = pt;
            Exposure = e;
            Gaze = g;
            Asymmetry = e - g;
            Power = g - e;
        }
    }
}
