using System;
using System.Drawing;
using Grasshopper.Kernel;

namespace Panobticon.Components
{
    public class PanobticonInfo : GH_AssemblyInfo
    {
        public override string Name => "PANOBTICON FIELD";
        public override Bitmap Icon => IconLoader.Get("panobticon_icon"); // plugin tab icon
        public override string Description =>
            "Quantitative surveillance-exposure field simulation for privacy-aware generative design.";
        public override Guid Id => new Guid("7C1F0A4E-2B9D-4E11-9A77-0F1E2D3C0001");
        public override string AuthorName => "";
        public override string AuthorContact => "";
        public override string AssemblyVersion => "2.0.0";
    }

    /// <summary>Registers the ribbon category so all components group under one tab.</summary>
    public class PanobticonPriority : GH_AssemblyPriority
    {
        public override GH_LoadingInstruction PriorityLoad()
        {
            Grasshopper.Instances.ComponentServer.AddCategorySymbolName("PANOBTICON FIELD", 'P');
            Grasshopper.Instances.ComponentServer.AddCategoryShortName("PANOBTICON FIELD", "Panobticon");
            return GH_LoadingInstruction.Proceed;
        }
    }
}
