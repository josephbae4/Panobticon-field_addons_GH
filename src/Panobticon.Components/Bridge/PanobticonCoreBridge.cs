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

        // ── Exports ───────────────────────────────────────────────────────────
        [DllImport("PanobticonCore.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int PanobticonPing();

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

        // observers  : flat [x0,y0,z0, ...] length = nObs*3
        // obstacleTris: flat [v0x,v0y,v0z, v1x,v1y,v1z, v2x,v2y,v2z, ...] length = nTri*9
        // outField   : caller-allocated, length = nx*ny*nz
        [DllImport("PanobticonCore.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern void ComputeVisibilityField(
            double[] observers, int nObs,
            double[] obstacleTris, int nTri,
            double originX, double originY, double originZ,
            double cellSize, int nx, int ny, int nz,
            double maxRange, double fovDeg,
            [Out] double[] outField);

        // ── Public API ────────────────────────────────────────────────────────

        /// <summary>
        /// Temporal overlay: accumulate visibility field over nSteps observer snapshots.
        /// observerSeq: flat [nSteps * nObs * 3].
        /// mode: 0=Union, 1=Intersect, 2=Sum, 3=Product.
        /// Returns (outField, outBlind), both length nx*ny*nz.
        /// </summary>
        public static (double[] field, double[] blind) CallComputeTemporalField(
            double[] observerSeq, int nSteps, int nObs,
            double[] obstacleTris, int nTri,
            double originX, double originY, double originZ,
            double cellSize, int nx, int ny, int nz,
            double maxRange, int mode)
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
                    maxRange, 360.0, mode,
                    field, blind);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("ComputeTemporalField P/Invoke: " + ex.Message);
            }
            return (field, blind);
        }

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
                System.Diagnostics.Debug.WriteLine("PanobticonCore P/Invoke failed: " + ex.Message);
                // outField stays zero — caller can detect and fallback
            }
            return result;
        }
    }
}
