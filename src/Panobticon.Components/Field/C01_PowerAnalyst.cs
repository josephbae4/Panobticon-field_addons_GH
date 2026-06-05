using System;
using System.Collections.Generic;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Types;
using Rhino.Geometry;
using Panobticon.Core;

namespace Panobticon.Components
{
    /// <summary>Core engine node: computes normalized pressure + resultant vectors via the parallel solver.</summary>
    public class C01_PowerAnalyst : GH_Component
    {
        public C01_PowerAnalyst()
          : base("Power Analyst", "P-Analyst",
                 "Computes psychological pressure and resultant vectors for subjects.",
                 "PANOBTICON FIELD", "1_Field") { }

        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddGenericParameter("Gaze Data", "GD", "Observer agents.", GH_ParamAccess.list);
            pManager.AddGenericParameter("Subject Data", "SD", "Subject agents.", GH_ParamAccess.list);
            pManager.AddGeometryParameter("Obstacles", "O", "Geometry blocking the gaze.", GH_ParamAccess.list);
            pManager.AddBooleanParameter("High-Res LOD", "LOD", "True: material penetration (kappa); False: binary occlusion.", GH_ParamAccess.item, false);
            pManager.AddNumberParameter("Obstacle Kappa", "K", "Per-layer transmittance (0 solid .. 1 air).", GH_ParamAccess.item, 0.5);
            pManager.AddNumberParameter("Sigmoid Gain", "G", "Gain k applied before the sigmoid (field contrast).", GH_ParamAccess.item, 1.0);
            pManager[2].Optional = true;
        }

        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
            pManager.AddNumberParameter("Psychological Pressure", "Pr", "Normalized pressure (0..1).", GH_ParamAccess.list);
            pManager.AddVectorParameter("Resultant Vector", "V", "Behaviour-adjusted directional pull.", GH_ParamAccess.list);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            var rawGaze = new List<object>();
            var rawSubj = new List<object>();
            var obstacles = new List<GeometryBase>();
            bool lod = false; double kappa = 0.5, gain = 1.0;

            if (!DA.GetDataList(0, rawGaze)) return;
            if (!DA.GetDataList(1, rawSubj)) return;
            DA.GetDataList(2, obstacles);
            DA.GetData(3, ref lod);
            DA.GetData(4, ref kappa);
            DA.GetData(5, ref gain);

            var gazes = Unwrap<BR_GazeData>(rawGaze);
            var subjects = Unwrap<BR_SubjectData>(rawSubj);
            if (gazes.Count == 0 || subjects.Count == 0) return;

            var settings = BR_SimulationSettings.Default;
            settings.SigmoidGain = gain;

            BR_FieldSample[] field = BR_FieldSolver.SolveField(subjects, gazes, obstacles, lod, kappa, settings);

            var pressures = new List<double>(field.Length);
            var vectors = new List<Vector3d>(field.Length);
            foreach (var f in field) { pressures.Add(f.Pressure); vectors.Add(f.Resultant); }

            DA.SetDataList(0, pressures);
            DA.SetDataList(1, vectors);
        }

        internal static List<T> Unwrap<T>(List<object> raw)
        {
            var outv = new List<T>();
            foreach (var item in raw)
            {
                if (item is T direct) { outv.Add(direct); continue; }
                if (item is GH_ObjectWrapper w && w.Value is T val) outv.Add(val);
            }
            return outv;
        }

        public override GH_Exposure Exposure => GH_Exposure.primary;
        protected override System.Drawing.Bitmap Icon => IconLoader.Get("poweranalyst_icon");
        public override Guid ComponentGuid => new Guid("E5A50BB3-787E-47FB-BD75-F1C48B3E2629");
    }
}
