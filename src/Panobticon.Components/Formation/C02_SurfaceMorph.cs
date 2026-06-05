using System;
using System.Collections.Generic;
using Grasshopper.Kernel;
using Rhino.Geometry;
using Panobticon.Core;

namespace Panobticon.Components
{
    /// <summary>2D mesh deformation: vertices retreat along their normals under surveillance pressure.</summary>
    public class C02_SurfaceMorph : GH_Component
    {
        public C02_SurfaceMorph()
          : base("Surface Morph", "Surf-M",
                 "Deforms a mesh along vertex normals by the projected power vector.",
                 "PANOBTICON FIELD", "2_Formation") { }

        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddMeshParameter("Base Mesh", "M", "Mesh to deform.", GH_ParamAccess.item);
            pManager.AddGenericParameter("Gaze Data", "GD", "Observer agents.", GH_ParamAccess.list);
            pManager.AddGeometryParameter("Obstacles", "O", "Contextual obstacles.", GH_ParamAccess.list);
            pManager.AddNumberParameter("Amplitude", "Amp", "Deformation multiplier.", GH_ParamAccess.item, 5.0);
            pManager.AddBooleanParameter("Discrete Mode", "Mode", "True: stepped; False: smooth.", GH_ParamAccess.item, false);
            pManager.AddNumberParameter("Step Size", "Step", "Quantized step for discrete mode.", GH_ParamAccess.item, 1.0);
            pManager[2].Optional = true;
        }

        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
            pManager.AddMeshParameter("Deformed Mesh", "Out-M", "Deformed mesh.", GH_ParamAccess.item);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            Mesh baseMesh = null;
            var rawGaze = new List<object>();
            var obstacles = new List<GeometryBase>();
            double amp = 5.0; bool discrete = false; double step = 1.0;

            if (!DA.GetData(0, ref baseMesh) || baseMesh == null) return;
            if (!DA.GetDataList(1, rawGaze)) return;
            DA.GetDataList(2, obstacles);
            DA.GetData(3, ref amp);
            DA.GetData(4, ref discrete);
            DA.GetData(5, ref step);

            var gazes = C01_PowerAnalyst.Unwrap<BR_GazeData>(rawGaze);
            var settings = BR_SimulationSettings.Default;

            Mesh outMesh = baseMesh.DuplicateMesh();
            outMesh.Normals.ComputeNormals();

            for (int i = 0; i < outMesh.Vertices.Count; i++)
            {
                Point3d pt = outMesh.Vertices[i];
                Vector3d n = outMesh.Normals[i];
                var pr = BR_FieldSolver.EvaluatePoint(pt, gazes, obstacles, false, 0.5, settings);

                double push = (pr.Escape * n) * amp; // dot of escape with normal
                if (discrete && step > 0) push = Math.Round(push / step) * step;

                outMesh.Vertices[i] = new Point3f(
                    (float)(pt.X + n.X * push),
                    (float)(pt.Y + n.Y * push),
                    (float)(pt.Z + n.Z * push));
            }

            outMesh.Normals.ComputeNormals();
            DA.SetData(0, outMesh);
        }

        public override GH_Exposure Exposure => GH_Exposure.primary;
        protected override System.Drawing.Bitmap Icon => IconLoader.Get("surfacemorph_icon");
        public override Guid ComponentGuid => new Guid("2887D078-9221-474D-AE1A-72EA419E2C0E");
    }
}
