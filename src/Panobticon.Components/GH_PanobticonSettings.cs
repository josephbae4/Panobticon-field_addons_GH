using Grasshopper.Kernel.Types;
using Panobticon.Core;

namespace Panobticon.Components
{
    /// <summary>GH Goo wrapper for BR_PanobticonSettings.</summary>
    public class GH_PanobticonSettings : GH_Goo<BR_PanobticonSettings>
    {
        public GH_PanobticonSettings() { Value = new BR_PanobticonSettings(); }
        public GH_PanobticonSettings(BR_PanobticonSettings v) { Value = v; }

        public override bool IsValid => Value != null;
        public override string TypeName => "PanobticonSettings";
        public override string TypeDescription => "Panobticon shared simulation parameters.";
        public override IGH_Goo Duplicate() => new GH_PanobticonSettings { Value = Value };
        public override string ToString() => Value == null ? "null" : ("Settings(R=" + Value.Range + ")");
    }
}
