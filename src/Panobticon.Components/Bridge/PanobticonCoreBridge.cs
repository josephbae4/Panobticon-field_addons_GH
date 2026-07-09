using System;
using System.IO;
using System.Runtime.InteropServices;

namespace Panobticon.Components
{
    // P/Invoke bridge to PanobticonCore.dll (native x64).
    // Place PanobticonCore.dll next to the .gha file; the static ctor adds that
    // directory to PATH so Windows can find it without any manual config.
    // Falls back to C# implementation (BR_SpatialAccelerator) if DLL is missing.
    internal static class PanobticonCoreBridge
    {
        static PanobticonCoreBridge()
        {
            try
            {
                // Add the .gha directory to PATH so Windows finds PanobticonCore.dll
                string dir = Path.GetDirectoryName(
                    System.Reflection.Assembly.GetExecutingAssembly().Location) ?? "";
                if (dir.Length > 0)
                {
                    string prev = Environment.GetEnvironmentVariable("PATH") ?? "";
                    if (!prev.Contains(dir))
                        Environment.SetEnvironmentVariable("PATH",
                            dir + Path.PathSeparator + prev);
                }
            }
            catch { /* non-fatal */ }
        }

        // ── DLL availability ──────────────────────────────────────────────────
        private static bool? _available;
        public static bool IsAvailable
        {
            get
            {
                if (_available == null)
                    _available = TryPing(out _);
                return _available.Value;
            }
        }

        private static bool TryPing(out int result)
        {
            try { result = PanobticonPing(); return result == 42; }
            catch { result = 0; return false; }
        }

        // ── P/Invoke declarations ─────────────────────────────────────────────

        [DllImport("PanobticonCore.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int PanobticonPing();

        [DllImport("PanobticonCore.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern void ComputeVisibilityField(
            double[] observers, int nObs,
            double[] obstacleTris, int nTri,
            double originX, double originY, double originZ,
            double cellSize, int nx, int ny, int nz,
            double maxRange, double fovDeg,
            [Out] double[] outField);

        [DllImport("PanobticonCore.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern void ComputeTemporalField(
            double[] observerSeq, int nSteps, int nObs,
            double[] obstacleTris, int nTri,
            double originX, double originY, double originZ,
            double cellSize, int nx, int ny, int nz,
            double maxRange, double fovDeg,
            int mode,
            [Out] double[] outField,
            [Out] double[] outBlind);

        [DllImport("PanobticonCore.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern void TraceRays(
            double obsX, double obsY, double obsZ,
            double[] dirs, int nDirs,
            double[] obstacleTris, int nTri,
            double maxRange,
            [Out] double[] outHitPts);

        [DllImport("PanobticonCore.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern void ComputeIsovist2D(
            double obsX, double obsY, double obsZ,
            int rayCount,
            double[] obstacleTris, int nTri,
            double maxRange,
            [Out] double[] outBoundaryPts);

        [DllImport("PanobticonCore.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern void ComputeIsovistAreas(
            double[] points, int nPoints,
            int rayCount,
            double[] obstacleTris, int nTri,
            double maxRange,
            [Out] double[] outAreas);

        // ── Public API ────────────────────────────────────────────────────────

        public static double[] CallComputeVisibilityField(
            double[] observers, int nObs,
            double[] obstacleTris, int nTri,
            double originX, double originY, double originZ,
            double cellSize, int nx, int ny, int nz,
            double maxRange, double fovDeg = 360.0)
        {
            var result = new double[nx * ny * nz];
            try
            {
                ComputeVisibilityField(
                    observers, nObs,
                    obstacleTris ?? new double[0], nTri,
                    originX, originY, originZ,
                    cellSize, nx, ny, nz,
                    maxRange, fovDeg,
                    result);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("ComputeVisibilityField P/Invoke: " + ex.Message);
            }
            return result;
        }

        public static (double[] field, double[] blind) CallComputeTemporalField(
            double[] observerSeq, int nSteps, int nObs,
            double[] obstacleTris, int nTri,
            double originX, double originY, double originZ,
            double cellSize, int nx, int ny, int nz,
            double maxRange, int mode, double fovDeg = 360.0)
        {
            int total = nx * ny * nz;
            var field = new double[total];
            var blind = new double[total];
            try
            {
                ComputeTemporalField(
                    observerSeq, nSteps, nObs,
                    obstacleTris ?? new double[0], nTri,
                    originX, originY, originZ,
                    cellSize, nx, ny, nz,
                    maxRange, fovDeg, mode,
                    field, blind);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("ComputeTemporalField P/Invoke: " + ex.Message);
            }
            return (field, blind);
        }

        /// <summary>
        /// Trace nDirs rays from one observer via C++ BVH.
        /// dirs: flat [nDirs*3] unit direction vectors (from FibonacciSphere).
        /// Returns flat [nDirs*3] hit-point world coords (or obs+dir*maxRange if open sky).
        /// </summary>
        public static double[] CallTraceRays(
            double obsX, double obsY, double obsZ,
            double[] dirs,
            double[] obstacleTris, int nTri,
            double maxRange)
        {
            int nDirs = dirs.Length / 3;
            var outHitPts = new double[nDirs * 3];
            try
            {
                TraceRays(obsX, obsY, obsZ,
                          dirs, nDirs,
                          obstacleTris ?? new double[0], nTri,
                          maxRange, outHitPts);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("TraceRays P/Invoke: " + ex.Message);
            }
            return outHitPts;
        }

        /// <summary>
        /// Compute 2D isovist boundary polygon at the observer's height via C++ BVH.
        /// Returns flat [rayCount*3] boundary point coords.
        /// </summary>
        public static double[] CallComputeIsovist2D(
            double obsX, double obsY, double obsZ,
            int rayCount,
            double[] obstacleTris, int nTri,
            double maxRange)
        {
            var outPts = new double[rayCount * 3];
            try
            {
                ComputeIsovist2D(obsX, obsY, obsZ, rayCount,
                                 obstacleTris ?? new double[0], nTri,
                                 maxRange, outPts);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("ComputeIsovist2D P/Invoke: " + ex.Message);
            }
            return outPts;
        }

        /// <summary>
        /// Compute 2D isovist area (m²) for each of nPoints voxel centres via C++ BVH.
        /// BVH is built once; computation is OpenMP-parallelised over nPoints.
        /// points: flat [nPoints*3].  Returns flat [nPoints] area values.
        /// </summary>
        public static double[] CallComputeIsovistAreas(
            double[] points, int nPoints,
            int rayCount,
            double[] obstacleTris, int nTri,
            double maxRange)
        {
            var outAreas = new double[nPoints];
            try
            {
                ComputeIsovistAreas(points, nPoints, rayCount,
                                    obstacleTris ?? new double[0], nTri,
                                    maxRange, outAreas);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("ComputeIsovistAreas P/Invoke: " + ex.Message);
            }
            return outAreas;
        }
    }
}
