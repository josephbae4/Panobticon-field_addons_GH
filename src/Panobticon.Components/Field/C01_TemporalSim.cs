using System;
using System.Collections.Generic;
using Grasshopper.Kernel;
using Rhino.Geometry;
using Panobticon.Core;

namespace Panobticon.Components
{
    /// <summary>Time-domain analysis: instantaneous sampling and time-integrated exposure of a patrol.</summary>
    public class C01_TemporalSim : GH_Component
    {
        public C01_TemporalSim()
          : base("Temporal Sim", "T-Sim",
                 "Samples a moving observer over time and integrates exposure across a patrol cycle.",
                 "PANOBTICON FIELD", "1_Field") { }

        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddCurveParameter("Patrol Path", "C", "Curve for the observer to follow.", GH_ParamAccess.item);
            pManager.AddPointParameter("Sample Points", "P", "Points for time-integrated exposure.", GH_ParamAccess.list);
            pManager.AddIntegerParameter("Time Steps", "N", "Number of discretized time slices.", GH_ParamAccess.item, 24);
            pManager.AddNumberParameter("Power", "Pw", "Observer power.", GH_ParamAccess.item, 1.0);
            pManager.AddNumberParameter("Max Distance", "MD", "Sight range.", GH_ParamAccess.item, 100.0);
            pManager.AddNumberParameter("FOV", "FOV", "Field of view (deg).", GH_ParamAccess.item, 120.0);
            pManager.AddPointParameter("Look At", "L", "Optional fixed target the observer faces.", GH_ParamAccess.item);
            pManager.AddGeometryParameter("Obstacles", "O", "Blocking geometry.", GH_ParamAccess.list);
            pManager[1].Optional = true;
            pManager[6].Optional = true;
            pManager[7].Optional = true;
        }

        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
            pManager.AddNumberParameter("Time-Integrated Exposure", "Ex", "Mean pressure per point over the cycle.", GH_ParamAccess.list);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            Curve path = null;
            var pts = new List<Point3d>();
            int steps = 24;
            double power = 1.0, maxDist = 100.0, fov = 120.0;
            Point3d look = Point3d.Unset;
            var obstacles = new List<GeometryBase>();

            if (!DA.GetData(0, ref path) || path == null) return;
            DA.GetDataList(1, pts);
            DA.GetData(2, ref steps);
            DA.GetData(3, ref power);
            DA.GetData(4, ref maxDist);
            DA.GetData(5, ref fov);
            DA.GetData(6, ref look);
            DA.GetDataList(7, obstacles);
            if (pts.Count == 0) return;

            Point3d? lookAt = look != Point3d.Unset ? look : (Point3d?)null;

            double[] exposure = BR_TemporalIntegrator.TimeIntegratedExposure(
                pts, path, steps, power, maxDist, fov, 0.0, lookAt,
                null, obstacles, false, 0.5, BR_SimulationSettings.Default);

            DA.SetDataList(0, new List<double>(exposure));
        }

        public override GH_Exposure Exposure => GH_Exposure.primary;
        protected override System.Drawing.Bitmap Icon => IconLoader.Get("temporalsim_icon");
        public override Guid ComponentGuid => new Guid("DB8931AE-3ACD-4A6A-818C-2981DFD14E1F");
    }
}
