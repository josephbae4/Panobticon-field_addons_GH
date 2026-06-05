using System.Collections.Generic;
using Rhino.Geometry;
using Panobticon.Core;
using Xunit;

namespace Panobticon.Tests
{
    public class OcclusionLogicTests
    {
        // These avoid native intersection (empty obstacle list) so they run without
        // a full Rhino core. Geometry-based occlusion is exercised by the harness.
        [Fact]
        public void Visibility_IsFull_WithNoObstacles()
        {
            double v = BR_OcclusionLogic.GetVisibilityFactor(
                Point3d.Origin, new Point3d(10, 0, 0),
                new List<GeometryBase>(), false, 0.5, BR_SimulationSettings.Default);
            Assert.Equal(1.0, v, 10);
        }

        [Fact]
        public void Visibility_IsFull_ForCoincidentPoints()
        {
            double v = BR_OcclusionLogic.GetVisibilityFactor(
                Point3d.Origin, Point3d.Origin,
                null, false, 0.5, BR_SimulationSettings.Default);
            Assert.Equal(1.0, v, 10);
        }
    }
}
