using System;
using Grasshopper.Kernel;
using Panobticon.Core;

namespace Panobticon.Components
{
    /// <summary>
    /// Settings 컴포넌트: 공통 물리 파라미터 6개를 하나의 Goo로 묶어 다른 컴포넌트에 공급.
    /// </summary>
    public class C_Settings : GH_Component
    {
        public C_Settings()
          : base("Panobticon Settings", "Settings",
                 "Pack common simulation parameters (Range/Beta/FOV/ObsSize/Alpha/Threshold) into a single Settings object.",
                 "PANOBTICON FIELD", "0_Agents") { }

        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddNumberParameter("Range",     "R",  "Observer sight range.",                          GH_ParamAccess.item, 30.0);
            p.AddNumberParameter("Beta",      "B",  "Distance decay coefficient.",                    GH_ParamAccess.item, 1.5);
            p.AddNumberParameter("FOV",       "F",  "Observer field-of-view full angle (deg).",       GH_ParamAccess.item, 120.0);
            p.AddNumberParameter("Obs Size",  "S",  "Observer apparent size (Gaze geometric term).",  GH_ParamAccess.item, 1.0);
            p.AddNumberParameter("Alpha",     "a",  "Gaze blend weight (1=Geo, 0=Cog).",              GH_ParamAccess.item, 0.5);
            p.AddNumberParameter("Threshold", "T",  "Exposure binarization threshold [0,1].",         GH_ParamAccess.item, 0.05);
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddGenericParameter("Settings", "S", "PanobticonSettings Goo.", GH_ParamAccess.item);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            double range = 30.0, beta = 1.5, fov = 120.0, size = 1.0, alpha = 0.5, threshold = 0.05;
            DA.GetData(0, ref range);
            DA.GetData(1, ref beta);
            DA.GetData(2, ref fov);
            DA.GetData(3, ref size);
            DA.GetData(4, ref alpha);
            DA.GetData(5, ref threshold);

            var s = new BR_PanobticonSettings
            {
                Range     = range,
                Beta      = beta,
                FOV       = fov,
                ObsSize   = size,
                Alpha     = alpha,
                Threshold = threshold
            };
            DA.SetData(0, new GH_PanobticonSettings(s));
        }

        public override GH_Exposure Exposure => GH_Exposure.primary;
        protected override System.Drawing.Bitmap Icon => IconLoader.Get("settings_icon");
        public override Guid ComponentGuid => new Guid("9F5A000B-A5E2-4B11-9C77-0F1E2D3C510B");
    }
}
