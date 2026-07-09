using System;
using System.Collections.Generic;
using GH_IO.Serialization;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Types;
using Rhino.Geometry;

namespace Panobticon.Components
{
    /// <summary>
    /// Subject Pressure — 주체 압박 모델.
    /// P(x) = E_field(x) × Aw(x) × U(x)
    ///
    /// E_field: 실제 노출 (VisibilityField Values 출력으로 받음)
    /// Aw:      인식 계수 — 모드에 따라 계산
    /// U:       불확실성 증폭 = 1 + λ × σ_t[V(x,t)]
    ///
    /// 좌클릭 탭:
    ///   0 Geometric  — Aw = G_field 정규화 (광학적, 차폐 인식)
    ///   1 Cognitive  — Aw = exp(-d_min/R) (거리 기반, 차폐 무시)
    ///   2 Contextual — Aw = Geometric × 공간요소 계수 (CPTED 자연감시)
    /// </summary>
    public class C06_SubjectPressure : GH_Component
    {
        public int Mode = 0;
        public static readonly string[] ModeLabels = { "Geometric", "Cognitive", "Contextual" };

        // Default context weights per spec §5-B (user-adjustable via ContextWeights input)
        private static readonly double[] DefaultCtxWeights = { 1.0, 0.6, 0.2, 1.3 };

        public C06_SubjectPressure()
          : base("Subject Pressure", "S-Press",
                 "Computes subjective surveillance pressure P = E × Aw × U. " +
                 "Left-click tabs switch awareness model.",
                 "PANOBTICON FIELD", "6_Field3D") { }

        public override void CreateAttributes() => m_attributes = new SubjectPressureAttributes(this);

        public void SetMode(int m)
        {
            if (m < 0) m = 0; if (m > 2) m = 2;
            if (Mode == m) return;
            RecordUndoEvent("Pressure Mode");
            Mode = m;
            ExpireSolution(true);
        }

        // ── Registration ──────────────────────────────────────────────────────

        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddPointParameter( "Points",         "P",  "Analysis point positions.",                         GH_ParamAccess.list);
            p.AddNumberParameter("E_field",         "E",  "Actual exposure per point (VisibilityField Values).",GH_ParamAccess.list);
            p.AddNumberParameter("G_field",         "G",  "Gaze-back field per point (Geometric/Contextual).", GH_ParamAccess.list);
            p.AddPointParameter( "Observers",       "O",  "Observer positions (Cognitive mode).",              GH_ParamAccess.list);
            p.AddNumberParameter("TempVariance",    "σ",  "Temporal variance σ_t per point (for U).",         GH_ParamAccess.list);
            p.AddNumberParameter("Lambda",          "λ",  "Uncertainty weight (default 1.0).",                 GH_ParamAccess.item, 1.0);
            p.AddNumberParameter("CognRange",       "CR", "Cognitive awareness range (default 30).",           GH_ParamAccess.item, 30.0);
            p.AddIntegerParameter("SubjectContext", "Ctx","Context type per point: 0=open,1=indoor,2=behind-wall,3=reflective.", GH_ParamAccess.list);
            p.AddNumberParameter("ContextWeights",  "CW", "4 context multipliers [open,indoor,wall,reflect] (default 1/0.6/0.2/1.3).", GH_ParamAccess.list);

            // Most inputs are optional — E_field and Points are required
            p[2].Optional = true;
            p[3].Optional = true;
            p[4].Optional = true;
            p[5].Optional = true;
            p[6].Optional = true;
            p[7].Optional = true;
            p[8].Optional = true;
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddNumberParameter("Pressure",    "P",  "Subjective pressure P(x) per point.",      GH_ParamAccess.list);
            p.AddNumberParameter("Awareness",   "Aw", "Awareness coefficient Aw(x) [0,1].",        GH_ParamAccess.list);
            p.AddNumberParameter("Uncertainty", "U",  "Uncertainty amplifier U(x) ≥ 1.",           GH_ParamAccess.list);
        }

        // ── Solve ─────────────────────────────────────────────────────────────

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            var pts      = new List<Point3d>();
            var eList    = new List<double>();
            var gList    = new List<double>();
            var obs      = new List<Point3d>();
            var varList  = new List<double>();
            double lambda = 1.0, cognRange = 30.0;
            var ctxList  = new List<int>();
            var wList    = new List<double>();

            if (!DA.GetDataList(0, pts))   return;
            if (!DA.GetDataList(1, eList)) return;
            DA.GetDataList(2, gList);
            DA.GetDataList(3, obs);
            DA.GetDataList(4, varList);
            DA.GetData(5, ref lambda);
            DA.GetData(6, ref cognRange);
            DA.GetDataList(7, ctxList);
            DA.GetDataList(8, wList);

            int n = pts.Count;
            if (eList.Count != n)
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Points and E_field must have equal length.");
                return;
            }
            if (gList.Count > 0 && gList.Count != n)
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "G_field length mismatch — ignoring G_field.");
                gList.Clear();
            }

            // Context weights
            var ctxW = new double[4];
            Array.Copy(DefaultCtxWeights, ctxW, 4);
            for (int i = 0; i < Math.Min(4, wList.Count); i++) ctxW[i] = wList[i];

            // Normalise G_field to [0,1]
            double[] gNorm = null;
            if (gList.Count == n)
            {
                gNorm = new double[n];
                double gMax = 0;
                foreach (var v in gList) if (v > gMax) gMax = v;
                for (int i = 0; i < n; i++)
                    gNorm[i] = gMax > 1e-12 ? gList[i] / gMax : 0.0;
            }

            var pressure    = new List<double>(n);
            var awareness   = new List<double>(n);
            var uncertainty = new List<double>(n);

            for (int i = 0; i < n; i++)
            {
                double e = Math.Max(0, eList[i]);

                // ── Uncertainty U ─────────────────────────────────────────────
                double sigma = varList.Count == n ? Math.Max(0, varList[i]) : 0.0;
                double u = 1.0 + lambda * sigma;

                // ── Awareness Aw ──────────────────────────────────────────────
                double aw;
                switch (Mode)
                {
                    case 1: // Cognitive — distance only, occlusion ignored
                    {
                        double dMin = double.MaxValue;
                        foreach (var o in obs)
                        {
                            double d = pts[i].DistanceTo(o);
                            if (d < dMin) dMin = d;
                        }
                        aw = obs.Count > 0
                            ? Math.Exp(-dMin / Math.Max(cognRange, 1e-6))
                            : 0.0;
                        break;
                    }
                    case 2: // Contextual — Geometric × spatial context factor
                    {
                        double gBase = gNorm != null ? gNorm[i] : 0.0;
                        int ctx = ctxList.Count == n
                            ? Math.Max(0, Math.Min(3, ctxList[i]))
                            : 0;
                        aw = Math.Min(1.0, Math.Max(0.0, gBase * ctxW[ctx]));
                        break;
                    }
                    default: // Geometric — G_field normalised (optical awareness)
                        aw = gNorm != null ? gNorm[i] : 0.0;
                        break;
                }

                double p = e * aw * u;
                pressure.Add(p);
                awareness.Add(aw);
                uncertainty.Add(u);
            }

            DA.SetDataList(0, pressure);
            DA.SetDataList(1, awareness);
            DA.SetDataList(2, uncertainty);
        }

        // ── Persistence ───────────────────────────────────────────────────────

        public override bool Write(GH_IWriter writer)
        {
            writer.SetInt32("SPressMode", Mode);
            return base.Write(writer);
        }
        public override bool Read(GH_IReader reader)
        {
            if (reader.ItemExists("SPressMode")) Mode = reader.GetInt32("SPressMode");
            return base.Read(reader);
        }

        public override GH_Exposure Exposure => GH_Exposure.primary;
        protected override System.Drawing.Bitmap Icon => IconLoader.Get("subjectpressure_icon");
        public override Guid ComponentGuid => new Guid("9F5A0012-A5E2-4B11-9C77-0F1E2D3C5112");
    }
}
