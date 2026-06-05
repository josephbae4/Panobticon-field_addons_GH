using System.Collections.Generic;
using Panobticon.Core;
using Xunit;

namespace Panobticon.Tests
{
    public class StatisticalMetricsTests
    {
        [Fact]
        public void Mean_And_Variance_AreCorrect()
        {
            var v = new List<double> { 2, 4, 6, 8 };
            Assert.Equal(5.0, BR_StatisticalMetrics.Mean(v), 10);
            Assert.Equal(5.0, BR_StatisticalMetrics.Variance(v), 10); // population variance
        }

        [Fact]
        public void Gini_IsZero_ForUniformValues()
        {
            var v = new List<double> { 3, 3, 3, 3 };
            Assert.Equal(0.0, BR_StatisticalMetrics.Gini(v), 6);
        }

        [Fact]
        public void Coverage_CountsAboveThreshold()
        {
            var v = new List<double> { 0.1, 0.6, 0.7, 0.2 };
            Assert.Equal(0.5, BR_StatisticalMetrics.Coverage(v, 0.5), 10);
        }

        [Fact]
        public void Pearson_IsOne_ForPerfectLinear()
        {
            var x = new List<double> { 1, 2, 3, 4 };
            var y = new List<double> { 2, 4, 6, 8 };
            Assert.Equal(1.0, BR_StatisticalMetrics.Pearson(x, y), 6);
        }
    }
}
