using System;
using System.Collections.Generic;
using Grasshopper.Kernel;
using Rhino.Geometry;
using Panobticon.Core;

namespace Panobticon.Components
{
    /// <summary>3D voxel erosion: voxels exceeding a pressure threshold are removed.</summary>
    public class C02_VolumeModulator : GH_Component
    {
        public C02_VolumeModulator()
          : base("Volume Modulator", "Vol-M",
                 "Erodes a voxelized massing where surveillance pressure exceeds a threshold.",
                 "PANOBTICON FIELD", "2_Formation") { }

        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddBrepParameter("Boundary", "B", "Bounding volume.", GH_ParamAccess.item);
            pManager.AddNumberParameter("Voxel Size", "S", "Grid resolution.", GH_ParamAccess.item, 2.0);
            pManager.AddGenericParameter("Gaze Data", "GD", "Observer agents.", GH_ParamAccess.list);
            pManager.AddGeometryParameter("Obstacles", "O", "Contextual obstacles.", GH_ParamAccess.list);
            pManager.AddNumberParameter("Threshold", "Th", "Pressure limit; above this is eroded.", GH_ParamAccess.item, 0.5);
            pManager.AddBooleanParameter("Voxel Mode", "Mode", "True: solid voxels; False: points+pressure.", GH_ParamAccess.item, true);
            pManager[3].Optional = true;
        }

        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
            pManager.AddMeshParameter("Voxels", "V", "Surviving solid voxels.", GH_ParamAccess.list);
            pManager.AddPointParameter("Points", "P", "Voxel centers (point mode).", GH_ParamAccess.list);
            pManager.AddNumberParameter("Pressures", "Pr", "Pressure per center.", GH_ParamAccess.list);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            Brep boundary = null;
            double voxel = 2.0, threshold = 0.5;
            var rawGaze = new List<object>();
            var obstacles = new List<GeometryBase>();
            bool voxelMode = true;

            if (!DA.GetData(0, ref boundary) || boundary == null) return;
            if (!DA.GetData(1, ref voxel)) return;
            if (!DA.GetDataList(2, rawGaze)) return;
            DA.GetDataList(3, obstacles);
            if (!DA.GetData(4, ref threshold)) return;
            if (!DA.GetData(5, ref voxelMode)) return;
            if (voxel <= 0) voxel = 1.0;

            var gazes = C01_PowerAnalyst.Unwrap<BR_GazeData>(rawGaze);
            var settings = BR_SimulationSettings.Default;

            var voxels = new List<Mesh>();
            var pts = new List<Point3d>();
            var pressures = new List<double>();

            BoundingBox bb = boundary.GetBoundingBox(true);
            int nx = (int)Math.Ceiling((bb.Max.X - bb.Min.X) / voxel);
            int ny = (int)Math.Ceiling((bb.Max.Y - bb.Min.Y) / voxel);
            int nz = (int)Math.Ceiling((bb.Max.Z - bb.Min.Z) / voxel);

            for (int x = 0; x < nx; x++)
                for (int y = 0; y < ny; y++)
                    for (int z = 0; z < nz; z++)
                    {
                        var c = new Point3d(
                            bb.Min.X + (x + 0.5) * voxel,
                            bb.Min.Y + (y + 0.5) * voxel,
                            bb.Min.Z + (z + 0.5) * voxel);
                        if (!boundary.IsPointInside(c, 0.01, true)) continue;

                        var pr = BR_FieldSolver.EvaluatePoint(c, gazes, obstacles, false, 0.5, settings);
                        double pressure = BR_PhysicsEngine.CalculatePsychologicalPressure(pr.RawForce, 0.0, settings);

                        if (voxelMode)
                        {
                            if (pressure <= threshold)
                            {
                                var box = new Box(Plane.WorldXY,
                                    new Interval(c.X - voxel / 2, c.X + voxel / 2),
                                    new Interval(c.Y - voxel / 2, c.Y + voxel / 2),
                                    new Interval(c.Z - voxel / 2, c.Z + voxel / 2));
                                voxels.Add(Mesh.CreateFromBox(box, 1, 1, 1));
                            }
                        }
                        else { pts.Add(c); pressures.Add(pressure); }
                    }

            DA.SetDataList(0, voxels);
            DA.SetDataList(1, pts);
            DA.SetDataList(2, pressures);
        }

        public override GH_Exposure Exposure => GH_Exposure.primary;
        protected override System.Drawing.Bitmap Icon => IconLoader.Get("volumemodulator_icon");
        public override Guid ComponentGuid => new Guid("380BD658-C4F6-47B3-B7CC-D637A19B3C1B");
    }
}
