using System.Collections.Generic;
using Rhino.Geometry;
using Panobticon.Core;
using Xunit;

namespace Panobticon.Tests
{
    public class FieldSolverTests
    {
        private readonly BR_SimulationSettings _s = BR_SimulationSettings.Default;

        [Fact]
        public void EscapeVector_PointsAwayFromObserver()
        {
            var gazes = new List<BR_GazeData>
            {
                new BR_GazeData(new Point3d(0,0,0), new Vector3d(1,0,0), 1.0, 100.0, 360.0, 0.0)
            };
            var pr = BR_FieldSolver.EvaluatePoint(new Point3d(5, 0, 0), gazes, null, false, 0.0, _s);
            Assert.True(pr.Escape.X > 0); // away from observer at origin -> +X
        }

        [Fact]
        public void StaticBehavior_ZeroesVector()
        {
            var gazes = new List<BR_GazeData>
            {
                new BR_GazeData(new Point3d(0,0,0), new Vector3d(1,0,0), 1.0, 100.0, 360.0, 0.0)
            };
            var subjects = new List<BR_SubjectData> { new BR_SubjectData(new Point3d(5,0,0), -5.0, 0) };
            var field = BR_FieldSolver.SolveField(subjects, gazes, null, false, 0.0, _s, parallel: false);
            Assert.Equal(0.0, field[0].Resultant.Length, 10);
        }

        [Fact]
        public void Serial_And_Parallel_AgreeOnPressure()
        {
            var gazes = new List<BR_GazeData>
            {
                new BR_GazeData(new Point3d(0,0,5), new Vector3d(0,0,-1), 1.0, 200.0, 360.0, 0.0)
            };
            var subjects = new List<BR_SubjectData>();
            for (int x = 0; x < 100; x++) subjects.Add(new BR_SubjectData(new Point3d(x, 0, 0), -5.0, 1));

            var a = BR_FieldSolver.SolveField(subjects, gazes, null, false, 0.0, _s, parallel: false);
            var b = BR_FieldSolver.SolveField(subjects, gazes, null, false, 0.0, _s, parallel: true);

            for (int i = 0; i < a.Length; i++)
                Assert.Equal(a[i].Pressure, b[i].Pressure, 10);
        }
    }
}
