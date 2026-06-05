using System;
using System.Collections.Generic;
using Grasshopper.Kernel;
using Rhino.Geometry;
using Panobticon.Core;

namespace Panobticon.Components
{
    /// <summary>Defines observer agents (CCTV, guards): position, direction, FOV, range, decay.</summary>
    public class C00_ObserverAgent : GH_Component
    {
        public C00_ObserverAgent()
          : base("Observer Agent", "Obs-Agent",
                 "Defines the optical limits (FOV, range, decay) of observer agents.",
                 "PANOBTICON FIELD", "0_Agents") { }

        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddPointParameter("Positions", "P", "Observer positions.", GH_ParamAccess.list);
            pManager.AddVectorParameter("Directions", "D", "Looking directions.", GH_ParamAccess.list);
            pManager.AddNumberParameter("Power", "Pw", "Source intensity of the gaze.", GH_ParamAccess.list);
            pManager.AddNumberParameter("Max Distance", "MD", "Absolute sight range.", GH_ParamAccess.item, 100.0);
            pManager.AddNumberParameter("FOV Angle", "FOV", "Full field-of-view in degrees (360 = omni).", GH_ParamAccess.item, 120.0);
            pManager.AddNumberParameter("Beta Decay", "B", "Atmospheric decay over normalized distance.", GH_ParamAccess.item, 0.0);
            pManager[1].Optional = true;
            pManager[2].Optional = true;
        }

        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
            pManager.AddGenericParameter("Gaze Data", "GD", "Observer agents as BR_GazeData.", GH_ParamAccess.list);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            var pts = new List<Point3d>();
            var dirs = new List<Vector3d>();
            var powers = new List<double>();
            double maxDist = 100, fov = 120, beta = 0;

            if (!DA.GetDataList(0, pts) || pts.Count == 0) return;
            DA.GetDataList(1, dirs);
            DA.GetDataList(2, powers);
            DA.GetData(3, ref maxDist);
            DA.GetData(4, ref fov);
            DA.GetData(5, ref beta);

            if (dirs.Count == 0) dirs.Add(new Vector3d(0, 0, -1));
            if (powers.Count == 0) powers.Add(1.0);

            // One observer per position; cycle optional lists.
            var list = new List<BR_GazeData>(pts.Count);
            for (int i = 0; i < pts.Count; i++)
            {
                list.Add(new BR_GazeData(
                    pts[i],
                    dirs[i % dirs.Count],
                    powers[i % powers.Count],
                    maxDist, fov, beta));
            }
            DA.SetDataList(0, list);
        }

        public override GH_Exposure Exposure => GH_Exposure.primary;
        protected override System.Drawing.Bitmap Icon => IconLoader.Get("observeragent_icon");
        public override Guid ComponentGuid => new Guid("AF012F85-FF10-41D5-83D0-0B21F6857EDB");
    }
}
