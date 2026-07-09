using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Grasshopper.Kernel;
using Rhino.Geometry;
using Panobticon.Core;

namespace Panobticon.Components
{
    /// <summary>
    /// GeoJSON ファイルから Polygon/MultiPolygon 建物フットプリントを読み込む.
    /// 외부 JSON 라이브러리 없이 순수 텍스트 파싱.
    /// </summary>
    public class C00_BuildingLoader : GH_Component
    {
        public C00_BuildingLoader()
          : base("Building Loader", "BldLoad",
                 "Load building footprints from a GeoJSON file and extrude to Brep.",
                 "PANOBTICON FIELD", "0_Agents") { }

        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddTextParameter("File Path",        "F", "Path to GeoJSON file.",                   GH_ParamAccess.item);
            p.AddTextParameter("Height Field",     "H", "Property key for building height.",       GH_ParamAccess.item, "높이");
            p.AddNumberParameter("Default Height", "D", "Fallback height if field is missing.",    GH_ParamAccess.item, 9.0);
            p.AddBooleanParameter("Convert TM",    "C", "Convert WGS84 lon/lat to EPSG:5186.",    GH_ParamAccess.item, true);
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddCurveParameter("Footprints", "FP", "Closed polyline per building.",  GH_ParamAccess.list);
            p.AddNumberParameter("Heights",   "H",  "Building height per footprint.", GH_ParamAccess.list);
            p.AddBrepParameter("Buildings",   "B",  "Extruded Brep per building.",    GH_ParamAccess.list);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            string filePath = null, heightField = "높이";
            double defaultHeight = 9.0;
            bool convertTM = true;

            if (!DA.GetData(0, ref filePath) || string.IsNullOrEmpty(filePath)) return;
            DA.GetData(1, ref heightField);
            DA.GetData(2, ref defaultHeight);
            DA.GetData(3, ref convertTM);

            if (!File.Exists(filePath))
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "File not found: " + filePath);
                return;
            }

            string json = File.ReadAllText(filePath, Encoding.UTF8);

            var footprintOut = new List<Curve>();
            var heightOut    = new List<double>();
            var brepOut      = new List<Brep>();

            // Split into feature blocks and process each
            var featureBlocks = SplitFeatures(json);
            foreach (string fb in featureBlocks)
            {
                double h = ExtractHeight(fb, heightField, defaultHeight);
                var rings = ExtractRings(fb);
                foreach (var ring in rings)
                {
                    var polyPts = new List<Point3d>();
                    foreach (var lonLat in ring)
                    {
                        double cx = lonLat[0], cy = lonLat[1];
                        if (convertTM)
                        {
                            Point3d tm = BR_GeoUtil.WGS84toTM5186(cx, cy);
                            polyPts.Add(new Point3d(tm.X, tm.Y, 0.0));
                        }
                        else
                        {
                            polyPts.Add(new Point3d(cx, cy, 0.0));
                        }
                    }
                    if (polyPts.Count < 3) continue;
                    if (polyPts[0].DistanceTo(polyPts[polyPts.Count - 1]) > 1e-6)
                        polyPts.Add(polyPts[0]);

                    var pl = new Polyline(polyPts);
                    if (!pl.IsValid) continue;
                    Curve fpCurve = pl.ToNurbsCurve();
                    footprintOut.Add(fpCurve);
                    heightOut.Add(h);

                    var extrusion = Surface.CreateExtrusion(fpCurve, new Vector3d(0, 0, h));
                    if (extrusion != null)
                    {
                        Brep b = extrusion.ToBrep();
                        if (b != null) brepOut.Add(b);
                    }
                }
            }

            DA.SetDataList(0, footprintOut);
            DA.SetDataList(1, heightOut);
            DA.SetDataList(2, brepOut);
        }

        // ---- minimal GeoJSON helpers ----

        /// <summary>각 feature { } 블록을 분리 (중첩 중괄호 추적).</summary>
        private static List<string> SplitFeatures(string json)
        {
            var result = new List<string>();
            int i = 0;
            while (i < json.Length)
            {
                int start = json.IndexOf("{", i, StringComparison.Ordinal);
                if (start < 0) break;
                // only capture feature-level objects that contain "geometry"
                int depth = 0;
                int end = start;
                for (int k = start; k < json.Length; k++)
                {
                    if (json[k] == '{') depth++;
                    else if (json[k] == '}') { depth--; if (depth == 0) { end = k; break; } }
                }
                string block = json.Substring(start, end - start + 1);
                if (block.Contains("\"geometry\"") && block.Contains("\"coordinates\""))
                    result.Add(block);
                i = end + 1;
            }
            return result;
        }

        /// <summary>properties 안에서 heightField 값을 추출.</summary>
        private static double ExtractHeight(string block, string field, double def)
        {
            // match "field" : number or "field" : "number"
            string pat = "\"" + Regex.Escape(field) + "\"\\s*:\\s*\"?([\\d\\.]+)\"?";
            var m = Regex.Match(block, pat);
            if (m.Success && double.TryParse(m.Groups[1].Value, out double v)) return v;
            return def;
        }

        /// <summary>geometry → coordinates の外周リング (リスト of [lon, lat]).</summary>
        private static List<List<double[]>> ExtractRings(string block)
        {
            var result = new List<List<double[]>>();
            // Find geometry block
            int gIdx = block.IndexOf("\"geometry\"", StringComparison.Ordinal);
            if (gIdx < 0) return result;

            // Extract geometry sub-object
            int gStart = block.IndexOf('{', gIdx);
            if (gStart < 0) return result;
            int depth = 0, gEnd = gStart;
            for (int k = gStart; k < block.Length; k++)
            {
                if (block[k] == '{') depth++;
                else if (block[k] == '}') { depth--; if (depth == 0) { gEnd = k; break; } }
            }
            string geo = block.Substring(gStart, gEnd - gStart + 1);
            bool isMulti = geo.Contains("\"MultiPolygon\"");

            // coordinates array text
            int cIdx = geo.IndexOf("\"coordinates\"", StringComparison.Ordinal);
            if (cIdx < 0) return result;
            int cStart = geo.IndexOf('[', cIdx);
            if (cStart < 0) return result;

            // For Polygon: coords[0] = outer ring
            // For MultiPolygon: coords[i][0] = outer ring of polygon i
            if (!isMulti)
            {
                // coords array -> first sub-array = outer ring
                int ringStart = geo.IndexOf('[', cStart + 1);
                if (ringStart < 0) return result;
                result.Add(ParseRing(geo, ringStart));
            }
            else
            {
                // iterate polygons
                int pos = cStart + 1;
                while (pos < geo.Length)
                {
                    int polyStart = geo.IndexOf('[', pos);
                    if (polyStart < 0) break;
                    int outerRingStart = geo.IndexOf('[', polyStart + 1);
                    if (outerRingStart < 0) break;
                    result.Add(ParseRing(geo, outerRingStart));
                    // skip to end of this polygon array
                    int pd = 0, pEnd = polyStart;
                    for (int k = polyStart; k < geo.Length; k++)
                    {
                        if (geo[k] == '[') pd++;
                        else if (geo[k] == ']') { pd--; if (pd == 0) { pEnd = k; break; } }
                    }
                    pos = pEnd + 1;
                }
            }
            return result;
        }

        /// <summary>[ [lon, lat], [lon, lat], ... ] をパース.</summary>
        private static List<double[]> ParseRing(string src, int arrayStart)
        {
            var pts = new List<double[]>();
            // Find matching close bracket
            int depth = 0, arrayEnd = arrayStart;
            for (int k = arrayStart; k < src.Length; k++)
            {
                if (src[k] == '[') depth++;
                else if (src[k] == ']') { depth--; if (depth == 0) { arrayEnd = k; break; } }
            }
            string ring = src.Substring(arrayStart, arrayEnd - arrayStart + 1);
            // Extract all [number, number] pairs
            var m = Regex.Matches(ring, @"\[\s*(-?[\d\.eE+\-]+)\s*,\s*(-?[\d\.eE+\-]+)");
            foreach (Match match in m)
            {
                if (double.TryParse(match.Groups[1].Value, out double x) &&
                    double.TryParse(match.Groups[2].Value, out double y))
                    pts.Add(new double[] { x, y });
            }
            return pts;
        }

        public override GH_Exposure Exposure => GH_Exposure.primary;
        protected override System.Drawing.Bitmap Icon => IconLoader.Get("buildingloader_icon");
        public override Guid ComponentGuid => new Guid("9F5A000D-A5E2-4B11-9C77-0F1E2D3C510D");
    }
}
