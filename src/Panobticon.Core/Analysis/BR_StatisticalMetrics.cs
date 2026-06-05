using System;
using System.Collections.Generic;

namespace Panobticon.Core
{
    /// <summary>
    /// Reusable statistics shared by the Grasshopper metrics components and the
    /// headless validation harness, guaranteeing identical numbers in both paths.
    /// </summary>
    public static class BR_StatisticalMetrics
    {
        public static double Mean(IList<double> v)
        {
            if (v == null || v.Count == 0) return 0.0;
            double s = 0.0;
            for (int i = 0; i < v.Count; i++) s += v[i];
            return s / v.Count;
        }

        public static double Variance(IList<double> v)
        {
            if (v == null || v.Count == 0) return 0.0;
            double m = Mean(v), s = 0.0;
            for (int i = 0; i < v.Count; i++) { double d = v[i] - m; s += d * d; }
            return s / v.Count;
        }

        public static double StdDev(IList<double> v) => Math.Sqrt(Variance(v));

        /// <summary>Fraction of values at or above a threshold (coverage / exposure ratio).</summary>
        public static double Coverage(IList<double> v, double threshold)
        {
            if (v == null || v.Count == 0) return 0.0;
            int c = 0;
            for (int i = 0; i < v.Count; i++) if (v[i] >= threshold) c++;
            return (double)c / v.Count;
        }

        /// <summary>
        /// Gini coefficient of inequality in [0,1]. A spatially even surveillance
        /// burden tends to 0; a few hyper-exposed points push it toward 1.
        /// </summary>
        public static double Gini(IList<double> v)
        {
            if (v == null || v.Count == 0) return 0.0;
            var a = new List<double>(v);
            a.Sort();
            int n = a.Count;
            double cum = 0.0, total = 0.0;
            for (int i = 0; i < n; i++) { cum += (i + 1) * a[i]; total += a[i]; }
            if (total <= 1e-12) return 0.0;
            return (2.0 * cum) / (n * total) - (n + 1.0) / n;
        }

        /// <summary>Pearson correlation coefficient r between two equal-length series.</summary>
        public static double Pearson(IList<double> x, IList<double> y)
        {
            int n = Math.Min(x.Count, y.Count);
            if (n < 2) return 0.0;
            double mx = 0, my = 0;
            for (int i = 0; i < n; i++) { mx += x[i]; my += y[i]; }
            mx /= n; my /= n;
            double sxy = 0, sxx = 0, syy = 0;
            for (int i = 0; i < n; i++)
            {
                double dx = x[i] - mx, dy = y[i] - my;
                sxy += dx * dy; sxx += dx * dx; syy += dy * dy;
            }
            double denom = Math.Sqrt(sxx * syy);
            return denom < 1e-12 ? 0.0 : sxy / denom;
        }

        /// <summary>Coefficient of determination r^2.</summary>
        public static double RSquared(IList<double> x, IList<double> y)
        {
            double r = Pearson(x, y);
            return r * r;
        }
    }
}
