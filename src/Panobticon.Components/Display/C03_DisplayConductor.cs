using System;
using System.Collections.Generic;
using System.Drawing;
using GH_IO.Serialization;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Types;
using Rhino.Geometry;
using Rhino.Display;

namespace Panobticon.Components
{
    /// <summary>
    /// DISPLAY CONDUCTOR: unified viewport visualizer for any point+value field
    /// (Exposure, Asymmetry, LongestBlind, ...). Draws colored points (default) or a
    /// colored mesh (if Geometry supplied) directly in the viewport. Color mapping mode
    /// is switched by left-click tabs [Gradient][Bipolar][Grade].
    /// (Chunk 1: 3D coloring + color modes. HUD legend/table/histogram = chunk 2.)
    /// </summary>
    public class C03_DisplayConductor : GH_Component
    {
        public int ColorMode = 0; // 0 Gradient, 1 Bipolar, 2 Grade
        public static readonly string[] ModeLabels = { "Gradient", "Bipolar", "Grade" };

        // cached for drawing
        private readonly List<Point3d> _pts = new List<Point3d>();
        private readonly List<Color> _cols = new List<Color>();
        private Mesh _coloredMesh = null;
        private double _ptSize = 5.0;
        private BoundingBox _bbox = BoundingBox.Empty;

        // HUD cache
        private bool _showHud = true;
        private int _binCount = 12;
        private double _hudVMin, _hudVMax, _hudMean, _hudStd;
        private int _hudN;
        private int[] _hudHist = null;

        public C03_DisplayConductor()
          : base("Display Conductor", "Display",
                 "Unified viewport visualizer: colors points (or a mesh) by value. Left-click tabs switch color mode.",
                 "PANOBTICON FIELD", "3_Display") { }

        public override void CreateAttributes()
        {
            m_attributes = new DisplayConductorAttributes(this);
        }

        public void SetColorMode(int m)
        {
            if (m < 0) m = 0; if (m > 2) m = 2;
            if (ColorMode == m) return;
            RecordUndoEvent("Color Mode");
            ColorMode = m;
            ExpireSolution(true);
        }

        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddPointParameter("Points",     "P", "Analysis points.",                                                                   GH_ParamAccess.list);
            p.AddNumberParameter("Values",    "V", "Value per point (Gradient/Grade: any range; Bipolar: around 0).",                    GH_ParamAccess.list);
            p.AddMeshParameter("Geometry",    "G", "Optional mesh to color instead of points (per-vertex or per-face by nearest point).", GH_ParamAccess.list);
            p.AddNumberParameter("Point Size","S", "Point display size.",                                                                GH_ParamAccess.item, 5.0);
            p.AddBooleanParameter("Show HUD", "H", "Show legend, stats table and histogram overlay.",                                   GH_ParamAccess.item, true);
            p.AddIntegerParameter("Bin Count","B", "Number of histogram bins.",                                                         GH_ParamAccess.item, 12);
            p[2].Optional = true;
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddColourParameter("Colors", "C", "Computed color per point (for bake/reuse).", GH_ParamAccess.list);
            p.AddTextParameter("Stats", "St", "Summary statistics (Mean/Max/Min/Std).", GH_ParamAccess.item);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            _pts.Clear();
            _cols.Clear();
            _coloredMesh = null;
            _bbox = BoundingBox.Empty;

            var pts = new List<Point3d>();
            var vals = new List<double>();
            var meshes = new List<Mesh>();
            double ptSize = 5.0;
            bool showHud = true;
            int binCount = 12;

            if (!DA.GetDataList(0, pts)) return;
            if (!DA.GetDataList(1, vals)) return;
            DA.GetDataList(2, meshes);
            DA.GetData(3, ref ptSize);
            DA.GetData(4, ref showHud);
            DA.GetData(5, ref binCount);
            if (binCount < 1) binCount = 1;
            _ptSize = ptSize;
            _showHud = showHud;
            _binCount = binCount;

            int n = Math.Min(pts.Count, vals.Count);
            if (n == 0) return;

            // value range for normalization (Gradient/Grade); Bipolar uses fixed [-1,1]
            double vMin = double.MaxValue, vMax = double.MinValue, sum = 0, sumSq = 0;
            for (int i = 0; i < n; i++)
            {
                double v = vals[i];
                if (v < vMin) vMin = v;
                if (v > vMax) vMax = v;
                sum += v; sumSq += v * v;
            }
            double mean = sum / n;
            double std = Math.Sqrt(Math.Max(0.0, sumSq / n - mean * mean));
            double range = (vMax - vMin);
            if (range < 1e-12) range = 1.0;

            var colorsOut = new List<Color>(n);
            for (int i = 0; i < n; i++)
            {
                double v = vals[i];
                Color c;
                if (ColorMode == 1) c = Bipolar(v);                 // fixed [-1,1]
                else if (ColorMode == 2) c = Grade((v - vMin) / range); // normalized 0..1
                else c = Gradient((v - vMin) / range);              // normalized 0..1
                colorsOut.Add(c);

                _pts.Add(pts[i]);
                _cols.Add(c);
                _bbox.Union(pts[i]);
            }

            // if meshes supplied, color each mesh vertex by nearest analysis point's color
            if (meshes != null && meshes.Count > 0)
            {
                var merged = new Mesh();
                foreach (var m in meshes) if (m != null) merged.Append(m);
                if (merged.Vertices.Count > 0)
                {
                    merged.VertexColors.Clear();
                    for (int vi = 0; vi < merged.Vertices.Count; vi++)
                    {
                        Point3d mp = merged.Vertices[vi];
                        int nearest = 0; double best = double.MaxValue;
                        for (int i = 0; i < _pts.Count; i++)
                        {
                            double d = mp.DistanceToSquared(_pts[i]);
                            if (d < best) { best = d; nearest = i; }
                        }
                        merged.VertexColors.Add(_cols[nearest]);
                    }
                    _coloredMesh = merged;
                    _bbox.Union(merged.GetBoundingBox(false));
                }
            }

            string stats = "Mean=" + mean.ToString("F3")
                         + "  Max=" + vMax.ToString("F3")
                         + "  Min=" + vMin.ToString("F3")
                         + "  Std=" + std.ToString("F3")
                         + "  N=" + n.ToString();

            // cache HUD data
            _hudVMin = vMin; _hudVMax = vMax; _hudMean = mean; _hudStd = std; _hudN = n;
            _hudHist = ComputeHistogram(vals, n, vMin, vMax, _binCount);

            DA.SetDataList(0, colorsOut);
            DA.SetData(1, stats);
        }

        // ---- color maps ----
        private static Color Gradient(double t) // 0..1 : blue->cyan->yellow->red
        {
            t = Clamp01(t);
            if (t < 0.33) { double u = t / 0.33; return Lerp(Color.FromArgb(30, 60, 200), Color.FromArgb(0, 200, 200), u); }
            if (t < 0.66) { double u = (t - 0.33) / 0.33; return Lerp(Color.FromArgb(0, 200, 200), Color.FromArgb(240, 220, 30), u); }
            double w = (t - 0.66) / 0.34; return Lerp(Color.FromArgb(240, 220, 30), Color.FromArgb(220, 40, 40), w);
        }

        private static Color Bipolar(double a) // -1..1 : blue -> grey -> red
        {
            double t = a; if (t > 1) t = 1; if (t < -1) t = -1;
            if (t >= 0) { int r = 150 + (int)(105 * t); int gb = (int)(150 * (1 - t)); return Color.FromArgb(r, gb, gb); }
            double m = -t; int b = 150 + (int)(105 * m); int rg = (int)(150 * (1 - m)); return Color.FromArgb(rg, rg, b);
        }

        private static Color Grade(double t) // 0..1 : 4-band R/O/Y/G (low value = red = vulnerable)
        {
            t = Clamp01(t);
            if (t < 0.25) return Color.FromArgb(220, 50, 50);
            if (t < 0.50) return Color.FromArgb(230, 130, 30);
            if (t < 0.75) return Color.FromArgb(220, 200, 40);
            return Color.FromArgb(60, 180, 80);
        }

        private static Color Lerp(Color a, Color b, double t)
        {
            t = Clamp01(t);
            return Color.FromArgb(
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }
        private static double Clamp01(double x) => x < 0 ? 0 : (x > 1 ? 1 : x);

        // ---- viewport drawing (layer 1) ----
        public override BoundingBox ClippingBox => _bbox.IsValid ? _bbox : base.ClippingBox;

        public override void DrawViewportMeshes(IGH_PreviewArgs args)
        {
            if (_coloredMesh != null)
                args.Display.DrawMeshFalseColors(_coloredMesh);
            base.DrawViewportMeshes(args);
        }

        public override void DrawViewportWires(IGH_PreviewArgs args)
        {
            if (_coloredMesh == null)
                for (int i = 0; i < _pts.Count; i++)
                    args.Display.DrawPoint(_pts[i], PointStyle.RoundSimple, (int)_ptSize, _cols[i]);
            base.DrawViewportWires(args);
            DrawHud(args);
        }

        // ---- HUD (chunk 2) ----
        private void DrawHud(IGH_PreviewArgs args)
        {
            if (!_showHud || _hudHist == null) return;

            var vp = args.Viewport;
            int W = vp.Size.Width;
            int H = vp.Size.Height;

            var font = new System.Drawing.Font("Arial", 9f, System.Drawing.FontStyle.Regular);
            var fontSm = new System.Drawing.Font("Arial", 8f, System.Drawing.FontStyle.Regular);
            var white = Color.FromArgb(230, 255, 255, 255);
            var black = Color.Black;
            var bgCol = Color.FromArgb(160, 20, 20, 20);

            // ── 범례 (좌하단) ──
            int lgX = 10, lgW = 20, lgH = 120, lgY = H - lgH - 40;
            DrawHudRect(args, lgX - 4, lgY - 4, lgW + 60, lgH + 28, bgCol);
            for (int i = 0; i < lgH; i++)
            {
                double t = 1.0 - (double)i / lgH;
                Color c;
                if (ColorMode == 1) c = Bipolar(t * 2 - 1);
                else if (ColorMode == 2) c = Grade(t);
                else c = Gradient(t);
                DrawHudRect(args, lgX, lgY + i, lgW, 1, c);
            }
            args.Display.Draw2dText(_hudVMax.ToString("F2"), white,
                new Rhino.Geometry.Point2d(lgX + lgW + 4, lgY - 2), false, 9, "Arial");
            args.Display.Draw2dText(_hudVMin.ToString("F2"), white,
                new Rhino.Geometry.Point2d(lgX + lgW + 4, lgY + lgH - 10), false, 9, "Arial");

            // ── 통계표 (우상단) ──
            int stX = W - 160, stY = 10;
            var lines = new[]
            {
                "Mean : " + _hudMean.ToString("F3"),
                "Max  : " + _hudVMax.ToString("F3"),
                "Min  : " + _hudVMin.ToString("F3"),
                "Std  : " + _hudStd.ToString("F3"),
                "N    : " + _hudN.ToString()
            };
            DrawHudRect(args, stX - 6, stY - 4, 154, lines.Length * 16 + 8, bgCol);
            for (int i = 0; i < lines.Length; i++)
                args.Display.Draw2dText(lines[i], white,
                    new Rhino.Geometry.Point2d(stX, stY + i * 16), false, 9, "Arial");

            // ── 히스토그램 (우하단) ──
            if (_hudHist != null && _hudHist.Length > 0)
            {
                int bins = _hudHist.Length;
                int hgBW = Math.Max(4, (140 / bins));
                int hgMaxH = 60;
                int hgX = W - hgBW * bins - 10;
                int hgY = H - hgMaxH - 30;
                int maxBin = 1;
                foreach (int v in _hudHist) if (v > maxBin) maxBin = v;
                DrawHudRect(args, hgX - 4, hgY - 4, hgBW * bins + 8, hgMaxH + 24, bgCol);
                for (int b = 0; b < bins; b++)
                {
                    double t = (b + 0.5) / bins;
                    Color bc = ColorMode == 1 ? Bipolar(t * 2 - 1) : (ColorMode == 2 ? Grade(t) : Gradient(t));
                    int bh = (int)((double)_hudHist[b] / maxBin * hgMaxH);
                    if (bh < 1 && _hudHist[b] > 0) bh = 1;
                    DrawHudRect(args, hgX + b * hgBW, hgY + hgMaxH - bh, hgBW - 1, bh, bc);
                }
                args.Display.Draw2dText("0", white,
                    new Rhino.Geometry.Point2d(hgX - 4, hgY + hgMaxH + 2), false, 8, "Arial");
                args.Display.Draw2dText(_hudVMin.ToString("F1"), white,
                    new Rhino.Geometry.Point2d(hgX, hgY + hgMaxH + 12), false, 8, "Arial");
                args.Display.Draw2dText(_hudVMax.ToString("F1"), white,
                    new Rhino.Geometry.Point2d(hgX + hgBW * bins - 20, hgY + hgMaxH + 12), false, 8, "Arial");
            }

            font.Dispose(); fontSm.Dispose();
        }

        private static void DrawHudRect(IGH_PreviewArgs args, int x, int y, int w, int h, Color c)
        {
            if (w <= 0 || h <= 0) return;
            args.Display.Draw2dRectangle(
                new System.Drawing.Rectangle(x, y, w, h), c, 0, c);
        }

        // ---- histogram helper (shared with ReportExporter) ----
        internal static int[] ComputeHistogram(System.Collections.Generic.List<double> vals, int n,
            double vMin, double vMax, int bins)
        {
            var hist = new int[bins];
            double rng = vMax - vMin;
            if (rng < 1e-12) { hist[0] = n; return hist; }
            for (int i = 0; i < n; i++)
            {
                int b = (int)((vals[i] - vMin) / rng * bins);
                if (b >= bins) b = bins - 1;
                if (b < 0) b = 0;
                hist[b]++;
            }
            return hist;
        }

        public override bool Write(GH_IWriter writer)
        {
            writer.SetInt32("ColorMode", ColorMode);
            writer.SetInt32("ShowHUD", _showHud ? 1 : 0);
            writer.SetInt32("BinCount", _binCount);
            return base.Write(writer);
        }
        public override bool Read(GH_IReader reader)
        {
            if (reader.ItemExists("ColorMode")) ColorMode = reader.GetInt32("ColorMode");
            if (reader.ItemExists("ShowHUD"))   _showHud  = reader.GetInt32("ShowHUD") != 0;
            if (reader.ItemExists("BinCount"))  _binCount = reader.GetInt32("BinCount");
            return base.Read(reader);
        }

        public override GH_Exposure Exposure => GH_Exposure.primary;
        protected override System.Drawing.Bitmap Icon => null; // TODO: IconLoader.Get("display_icon")
        public override Guid ComponentGuid => new Guid("9F5A0007-A5E2-4B11-9C77-0F1E2D3C5107");
    }
}
