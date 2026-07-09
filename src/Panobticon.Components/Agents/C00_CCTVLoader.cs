using System;
using System.Collections.Generic;
using System.IO;
using Grasshopper.Kernel;
using Rhino.Geometry;
using Panobticon.Core;

namespace Panobticon.Components
{
    /// <summary>
    /// CSV 파일에서 CCTV 위치를 읽어 Point3d 리스트로 반환.
    /// X/Y 열이 위경도인 경우 EPSG:5186으로 자동 변환 가능.
    /// </summary>
    public class C00_CCTVLoader : GH_Component
    {
        public C00_CCTVLoader()
          : base("CCTV Loader", "CCTVLoad",
                 "Load CCTV observer positions from a CSV file (lat/lon or TM coordinates).",
                 "PANOBTICON FIELD", "0_Agents") { }

        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddTextParameter("File Path",    "F", "Path to CSV file.",                               GH_ParamAccess.item);
            p.AddTextParameter("X Column",     "X", "Column header for longitude / easting.",          GH_ParamAccess.item, "경도");
            p.AddTextParameter("Y Column",     "Y", "Column header for latitude / northing.",          GH_ParamAccess.item, "위도");
            p.AddBooleanParameter("Convert TM","C", "Convert WGS84 lat/lon to EPSG:5186 TM (Korea).", GH_ParamAccess.item, true);
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddPointParameter("Observers", "O", "CCTV positions as Point3d (z = 3 m).", GH_ParamAccess.list);
            p.AddIntegerParameter("Count",   "N", "Number of loaded observers.",           GH_ParamAccess.item);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            string filePath = null, xCol = "경도", yCol = "위도";
            bool convertTM = true;

            if (!DA.GetData(0, ref filePath) || string.IsNullOrEmpty(filePath)) return;
            DA.GetData(1, ref xCol);
            DA.GetData(2, ref yCol);
            DA.GetData(3, ref convertTM);

            if (!File.Exists(filePath))
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "File not found: " + filePath);
                return;
            }

            string[] lines = File.ReadAllLines(filePath);
            if (lines.Length < 2)
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "CSV has no data rows.");
                return;
            }

            string[] headers = SplitCsv(lines[0]);
            int xi = Array.FindIndex(headers, h => h.Trim().Equals(xCol, StringComparison.OrdinalIgnoreCase));
            int yi = Array.FindIndex(headers, h => h.Trim().Equals(yCol, StringComparison.OrdinalIgnoreCase));

            if (xi < 0 || yi < 0)
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Error,
                    $"Columns '{xCol}' / '{yCol}' not found. Available: " + string.Join(", ", headers));
                return;
            }

            var pts = new List<Point3d>();
            for (int r = 1; r < lines.Length; r++)
            {
                if (string.IsNullOrWhiteSpace(lines[r])) continue;
                string[] fields = SplitCsv(lines[r]);
                if (fields.Length <= Math.Max(xi, yi)) continue;
                if (!double.TryParse(fields[xi].Trim(), out double xv)) continue;
                if (!double.TryParse(fields[yi].Trim(), out double yv)) continue;

                Point3d pt;
                if (convertTM)
                {
                    Point3d tm = BR_GeoUtil.WGS84toTM5186(xv, yv);
                    pt = new Point3d(tm.X, tm.Y, 3.0);
                }
                else
                {
                    pt = new Point3d(xv, yv, 3.0);
                }
                pts.Add(pt);
            }

            DA.SetDataList(0, pts);
            DA.SetData(1, pts.Count);
        }

        private static string[] SplitCsv(string line)
        {
            var result = new List<string>();
            bool inQuote = false;
            var cur = new System.Text.StringBuilder();
            foreach (char c in line)
            {
                if (c == '"') { inQuote = !inQuote; continue; }
                if (c == ',' && !inQuote) { result.Add(cur.ToString()); cur.Clear(); continue; }
                cur.Append(c);
            }
            result.Add(cur.ToString());
            return result.ToArray();
        }

        public override GH_Exposure Exposure => GH_Exposure.primary;
        protected override System.Drawing.Bitmap Icon => IconLoader.Get("cctvloader_icon");
        public override Guid ComponentGuid => new Guid("9F5A000C-A5E2-4B11-9C77-0F1E2D3C510C");
    }
}
