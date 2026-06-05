using System;
using Rhino.Geometry;
using Panobticon.Core;
using Xunit;

namespace Panobticon.Tests
{
    public class PhysicsEngineTests
    {
        private readonly BR_SimulationSettings _s = BR_SimulationSettings.Default;

        [Fact]
        public void Intensity_IsZero_BeyondMaxDistance()
        {
            var g = new BR_GazeData(Point3d.Origin, new Vector3d(1, 0, 0), 1.0, 10.0, 360.0, 0.0);
            double v = BR_PhysicsEngine.CalculatePhysicalIntensity(g, new Point3d(20, 0, 0), _s);
            Assert.Equal(0.0, v, 10);
        }

        [Fact]
        public void Intensity_IsZero_OutsideFovCone()
        {
            // Looking +X, target behind at -X with a narrow 60-deg FOV.
            var g = new BR_GazeData(Point3d.Origin, new Vector3d(1, 0, 0), 1.0, 100.0, 60.0, 0.0);
            double v = BR_PhysicsEngine.CalculatePhysicalIntensity(g, new Point3d(-5, 0, 0), _s);
            Assert.Equal(0.0, v, 10);
        }

        [Fact]
        public void Intensity_DecreasesWithDistance()
        {
            var g = new BR_GazeData(Point3d.Origin, new Vector3d(1, 0, 0), 1.0, 100.0, 360.0, 0.0);
            double near = BR_PhysicsEngine.CalculatePhysicalIntensity(g, new Point3d(5, 0, 0), _s);
            double far = BR_PhysicsEngine.CalculatePhysicalIntensity(g, new Point3d(20, 0, 0), _s);
            Assert.True(near > far);
        }

        [Fact]
        public void Field_IsScaleInvariant_WhenNormalized()
        {
            // Same relative geometry, scaled x1000 -> normalized intensity ratio preserved.
            var gS = new BR_GazeData(Point3d.Origin, new Vector3d(1, 0, 0), 1.0, 10.0, 360.0, 0.0);
            var gL = new BR_GazeData(Point3d.Origin, new Vector3d(1, 0, 0), 1.0, 10000.0, 360.0, 0.0);

            double aS = BR_PhysicsEngine.CalculatePhysicalIntensity(gS, new Point3d(2, 0, 0), _s);
            double bS = BR_PhysicsEngine.CalculatePhysicalIntensity(gS, new Point3d(4, 0, 0), _s);
            double aL = BR_PhysicsEngine.CalculatePhysicalIntensity(gL, new Point3d(2000, 0, 0), _s);
            double bL = BR_PhysicsEngine.CalculatePhysicalIntensity(gL, new Point3d(4000, 0, 0), _s);

            Assert.True(Math.Abs((aS / bS) - (aL / bL)) < 1e-6);
        }

        [Fact]
        public void Pressure_IsZero_ForZeroForce()
        {
            Assert.Equal(0.0, BR_PhysicsEngine.CalculatePsychologicalPressure(0.0, -5.0, _s), 10);
        }

        [Fact]
        public void Pressure_IsBoundedInUnitInterval()
        {
            double p = BR_PhysicsEngine.CalculatePsychologicalPressure(1000.0, 0.0, _s);
            Assert.InRange(p, 0.0, 1.0);
        }
    }
}
