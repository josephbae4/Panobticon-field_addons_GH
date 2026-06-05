using System;
using System.Collections.Generic;
using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Panobticon.Components
{
    /// <summary>Generates an analysis point grid by projecting a grid down onto a Brep boundary.</summary>
    public class C01_SpatialProbe : GH_Component
    {
        public C01_SpatialProbe()
          : base("Spatial Probe", "S-Probe",
                 "Samples a boundary surface/Brep into an analysis point grid.",
                 "PANOBTICON FIELD", "1_Field") { }

        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddBrepParameter("Boundary", "B", "Surface or Brep to sample.", GH_ParamAccess.item);
            pManager.AddNumberParameter("Spacing", "S", "Grid spacing.", GH_ParamAccess.item, 1.0);
        }

        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
            pManager.AddPointParameter("Sample Points", "P", "Generated point grid on the boundary.", GH_ParamAccess.list);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            Brep boundary = null;
            double spacing = 1.0;
            if (!DA.GetData(0, ref boundary) || boundary == null) return;
            if (!DA.GetData(1, ref spacing)) return;
            if (spacing <= 0) spacing = 0.1;

            var pts = new List<Point3d>();
            BoundingBox bbox = boundary.GetBoundingBox(true);
            var geo = new GeometryBase[] { boundary };

            for (double x = bbox.Min.X; x <= bbox.Max.X; x += spacing)
                for (double y = bbox.Min.Y; y <= bbox.Max.Y; y += spacing)
                {
                    var start = new Point3d(x, y, bbox.Max.Z + 10.0);
                    var ray = new Ray3d(start, -Vector3d.ZAxis);
                    Point3d[] hits = Rhino.Geometry.Intersect.Intersection.RayShoot(ray, geo, 1);
                    if (hits != null && hits.Length > 0) pts.Add(hits[0]);
                }

            DA.SetDataList(0, pts);
        }

        public override GH_Exposure Exposure => GH_Exposure.primary;
        protected override System.Drawing.Bitmap Icon => IconLoader.Get("spatialprobe_icon");
        public override Guid ComponentGuid => new Guid("4CC612D2-1D3C-4F93-8658-DDD90AEBDB92");
    }
}
