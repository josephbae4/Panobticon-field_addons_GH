using System;
using System.Collections.Generic;
using Grasshopper.Kernel;
using Rhino.Geometry;
using Panobticon.Core;

namespace Panobticon.Components
{
    /// <summary>1D escape streamlines integrated through the surveillance vector field.</summary>
    public class C02_FlowTectonics : GH_Component
    {
        public C02_FlowTectonics()
          : base("Flow Tectonics", "Flow-T",
                 "Generates escape paths by streamline integration of the power field.",
                 "PANOBTICON FIELD", "2_Formation") { }

        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddPointParameter("Start Points", "SP", "Seed positions.", GH_ParamAccess.list);
            pManager.AddGenericParameter("Gaze Data", "GD", "Observer agents.", GH_ParamAccess.list);
            pManager.AddGeometryParameter("Obstacles", "O", "Contextual obstacles.", GH_ParamAccess.list);
            pManager.AddNumberParameter("Step Size", "S", "Distance per integration step.", GH_ParamAccess.item, 1.0);
            pManager.AddIntegerParameter("Max Steps", "M", "Max steps per path.", GH_ParamAccess.item, 100);
            pManager.AddBooleanParameter("Orthogonal Mode", "Mode", "True: lock to grid axes; False: organic.", GH_ParamAccess.item, false);
            pManager[2].Optional = true;
        }

        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
            pManager.AddCurveParameter("Flow Paths", "Paths", "Generated escape polylines.", GH_ParamAccess.list);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            var startPts = new List<Point3d>();
            var rawGaze = new List<object>();
            var obstacles = new List<GeometryBase>();
            double step = 1.0; int maxSteps = 100; bool ortho = false;

            if (!DA.GetDataList(0, startPts)) return;
            if (!DA.GetDataList(1, rawGaze)) return;
            DA.GetDataList(2, obstacles);
            DA.GetData(3, ref step);
            DA.GetData(4, ref maxSteps);
            DA.GetData(5, ref ortho);

            var gazes = C01_PowerAnalyst.Unwrap<BR_GazeData>(rawGaze);
            var settings = BR_SimulationSettings.Default;
            var paths = new List<PolylineCurve>();

            foreach (Point3d sp in startPts)
            {
                var poly = new Polyline { sp };
                Point3d cur = sp;

                for (int i = 0; i < maxSteps; i++)
                {
                    var pr = BR_FieldSolver.EvaluatePoint(cur, gazes, obstacles, false, 0.5, settings);
                    Vector3d move = pr.Escape;
                    if (move.Length < 1e-3) break;
                    move.Unitize();

                    if (ortho)
                    {
                        move = Math.Abs(move.X) > Math.Abs(move.Y)
                            ? new Vector3d(Math.Sign(move.X), 0, 0)
                            : new Vector3d(0, Math.Sign(move.Y), 0);
                    }

                    cur += move * step;
                    poly.Add(cur);
                }

                if (poly.Count > 1) paths.Add(new PolylineCurve(poly));
            }

            DA.SetDataList(0, paths);
        }

        public override GH_Exposure Exposure => GH_Exposure.primary;
        protected override System.Drawing.Bitmap Icon => IconLoader.Get("flowtectonics_icon");
        public override Guid ComponentGuid => new Guid("B8258B92-0637-4E47-BBEE-966098250804");
    }
}
