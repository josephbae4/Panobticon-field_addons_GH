using System.Collections.Generic;
using Rhino.Geometry;

namespace Panobticon.Core
{
    /// <summary>
    /// Time-resolved exposure/gaze data for a set of points over a patrol cycle.
    /// Unlike BR_TemporalIntegrator's averaged output, this preserves the per-slice
    /// time series E(p,t) (and optionally G(p,t)), enabling dynamic measures that
    /// static isovist/VGA analysis structurally cannot produce.
    /// </summary>
    public class BR_TemporalSeries
    {
        public int Steps;
        public List<Point3d> Points = new List<Point3d>();

        /// <summary>Exposure[i][k] = E at point i, time slice k (normalized 0..1 across all points/slices).</summary>
        public double[][] Exposure;

        /// <summary>Gaze[i][k] = G at point i, time slice k. May be null if not computed.</summary>
        public double[][] Gaze;

        // ----- Derived dynamic measures (computed from the binarized series) -----

        /// <summary>Sum of exposure over the cycle = total "amount seen".</summary>
        public double[] Cumulative;

        /// <summary>Longest run of consecutive slices below threshold = temporal blind interval (slices).</summary>
        public double[] LongestBlind;

        /// <summary>Number of 0/1 transitions = exposure flicker frequency.</summary>
        public double[] Flicker;

        /// <summary>First slice index where exposure crosses threshold (-1 = never seen).</summary>
        public double[] FirstSeen;

        public BR_TemporalSeries() { }

        public BR_TemporalSeries(int steps, IList<Point3d> pts)
        {
            Steps = steps < 1 ? 1 : steps;
            Points = new List<Point3d>(pts);
            int n = Points.Count;
            Exposure   = new double[n][];
            Cumulative   = new double[n];
            LongestBlind = new double[n];
            Flicker      = new double[n];
            FirstSeen    = new double[n];
            for (int i = 0; i < n; i++) Exposure[i] = new double[Steps];
        }

        /// <summary>
        /// Fill the derived measures from the Exposure series, binarizing at the given threshold.
        /// </summary>
        public void ComputeMeasures(double threshold)
        {
            if (Exposure == null) return;
            int n = Exposure.Length;
            for (int i = 0; i < n; i++)
            {
                double[] series = Exposure[i];
                double cum = 0.0;
                int curBlind = 0, maxBlind = 0, transitions = 0, firstSeen = -1;
                int prevBit = -1;

                for (int k = 0; k < series.Length; k++)
                {
                    double v = series[k];
                    cum += v;
                    int bit = v >= threshold ? 1 : 0;

                    if (bit == 0) { curBlind++; if (curBlind > maxBlind) maxBlind = curBlind; }
                    else { curBlind = 0; if (firstSeen < 0) firstSeen = k; }

                    if (prevBit >= 0 && bit != prevBit) transitions++;
                    prevBit = bit;
                }

                Cumulative[i]   = cum;
                LongestBlind[i] = maxBlind;
                Flicker[i]      = transitions;
                FirstSeen[i]    = firstSeen;
            }
        }
    }
}
