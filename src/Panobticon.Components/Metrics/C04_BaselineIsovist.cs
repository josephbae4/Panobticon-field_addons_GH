using System;
using System.Collections.Generic;
using Grasshopper.Kernel;
using Rhino.Geometry;
using Panobticon.Core;

namespace Panobticon.Components
{
    /// <summary>Classical visibility baselines: isovist area + naive multi-observer viewshed count.</summary>
    public class C04_BaselineIsovist : GH_Component
    {
        public C04_BaselineIsovist()
          : base("Baseline Isovist", "B-Isovist",
                 "Isovist area and binary viewshed counts for validation against the gaze field.",
                 "PANOBTICON FIELD", "4_Metrics") { }

        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddPointParameter("Points", "P", "Points to evaluate.", GH_ParamAccess.list);
            pManager.AddGenericParameter("Gaze Data", "GD", "Observer agents (for viewshed count).", GH_ParamAccess.list);
            pManager.AddGeometryParameter("Obstacles", "O", "Blocking geometry.", GH_ParamAccess.list);
            pManager.AddIntegerParameter("Ray Count", "R", "Rays per isovist fan.", GH_ParamAccess.item, 64);
            pManager.AddNumberParameter("Max Radius", "Rad", "Isovist max radius.", GH_ParamAccess.item, 100.0);
            pManager[1].Optional = true;
            pManager[2].Optional = true;
        }

        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
            pManager.AddNumberParameter("Isovist Area", "A", "Approx. planar isovist area per point.", GH_ParamAccess.list);
            pManager.AddIntegerParameter("Viewshed Count", "VC", "Number of observers seeing each point.", GH_ParamAccess.list);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            var pts = new List<Point3d>();
            var rawGaze = new List<object>();
            var obstacles = new List<GeometryBase>();
            int rays = 64; double radius = 100.0;

            if (!DA.GetDataList(0, pts)) return;
            DA.GetDataList(1, rawGaze);
            DA.GetDataList(2, obstacles);
            DA.GetData(3, ref rays);
            DA.GetData(4, ref radius);

            var gazes = C01_PowerAnalyst.Unwrap<BR_GazeData>(rawGaze);
            var s = BR_SimulationSettings.Default;

            var area = new List<double>(pts.Count);
            var vcount = new List<int>(pts.Count);
            foreach (Point3d p in pts)
            {
                area.Add(BR_IsovistBaseline.IsovistArea2D(p, obstacles, rays, radius, s));
                vcount.Add(gazes.Count > 0 ? BR_IsovistBaseline.BinaryVisibilityCount(p, gazes, obstacles, s) : 0);
            }

            DA.SetDataList(0, area);
            DA.SetDataList(1, vcount);
        }

        public override GH_Exposure Exposure => GH_Exposure.primary;
        protected override System.Drawing.Bitmap Icon => IconLoader.Get("baselineisovist_icon");
        public override Guid ComponentGuid => new Guid("C0402002-2222-4A02-9002-A1B2C3D40002");
    }
}
