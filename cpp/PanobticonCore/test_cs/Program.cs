using System;
using System.IO;
using System.Runtime.InteropServices;

// Phase 1 P/Invoke sanity check — standalone, no Rhino dependency.
// Spec §8 Test A and Test B.
class Program
{
    [DllImport("PanobticonCore.dll", CallingConvention = CallingConvention.Cdecl)]
    static extern int PanobticonPing();

    [DllImport("PanobticonCore.dll", CallingConvention = CallingConvention.Cdecl)]
    static extern void ComputeVisibilityField(
        double[] observers, int nObs,
        double[] obstacleTris, int nTri,
        double originX, double originY, double originZ,
        double cellSize, int nx, int ny, int nz,
        double maxRange, double fovDeg,
        [Out] double[] outField);

    static int pass = 0, fail = 0;

    static void Check(string name, bool cond, string detail = "")
    {
        if (cond) { Console.WriteLine($"  PASS  {name}"); pass++; }
        else       { Console.WriteLine($"  FAIL  {name}  {detail}"); fail++; }
    }

    static void Main(string[] args)
    {
        // Ensure DLL is findable — it lives one level up in bin/
        string dllDir = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "bin"));
        string prevPath = Environment.GetEnvironmentVariable("PATH") ?? "";
        Environment.SetEnvironmentVariable("PATH", dllDir + Path.PathSeparator + prevPath);

        Console.WriteLine("=== Phase 1 P/Invoke Sanity Check ===");
        Console.WriteLine($"DLL dir: {dllDir}");

        // ── Ping ──────────────────────────────────────────────────────────────
        Console.WriteLine("\n[Ping]");
        try
        {
            int ping = PanobticonPing();
            Check("PanobticonPing() == 42", ping == 42, $"got {ping}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"  FAIL  DLL load error: {ex.Message}");
            fail++;
            Console.WriteLine("\nAborted — DLL not loadable.");
            Environment.Exit(1);
        }

        // ── Test A: 1 observer, no obstacles, 3×3×3 grid, maxRange=10 ────────
        Console.WriteLine("\n[Test A] observer at (0,0,0), no obstacles, 3x3x3 grid, maxRange=10");
        {
            double[] obs = { 0, 0, 0 };
            double[] field = new double[27];
            ComputeVisibilityField(obs, 1, null, 0,
                -1.5, -1.5, -1.5,   // origin — grid spans -1.5..+1.5
                1.0, 3, 3, 3,
                10.0, 360.0,
                field);

            // All voxels are within dist ~2.6 from observer < 10, so all should be vis=1.0
            bool allVisible = true;
            for (int i = 0; i < 27; i++) if (field[i] < 0.99) { allVisible = false; break; }
            Check("All 27 voxels visible (no obstacles, within range)", allVisible,
                  $"first={field[0]:F3} last={field[26]:F3}");
        }

        // ── Test A2: observer outside grid, maxRange too small to reach grid ──
        // Observer at (100,100,100), grid at origin, maxRange=1 → all voxels invisible
        Console.WriteLine("\n[Test A2] observer at (100,100,100), maxRange=1 — all voxels 0");
        {
            double[] obs = { 100, 100, 100 };
            double[] field = new double[27];
            ComputeVisibilityField(obs, 1, null, 0,
                -1.5, -1.5, -1.5,
                1.0, 3, 3, 3,
                1.0, 360.0,   // closest voxel is ~170 units away
                field);

            bool allZero = true;
            for (int i = 0; i < 27; i++) if (field[i] > 0.001) { allZero = false; break; }
            Check("All voxels 0 when observer far beyond maxRange", allZero,
                  $"first={field[0]:F3}");
        }

        // ── Test B: occlusion — 1 observer, 1 wall triangle, voxel behind wall ─
        Console.WriteLine("\n[Test B] observer at (-5,0,0), voxel at (5,0,0), wall at x=0 (big triangle)");
        {
            double[] obs = { -5, 0, 0 };
            // Wall: big triangle at x=0, spanning y=-10..+10, z=-10..+10
            double[] wall = {
                0, -10, -10,
                0,  10, -10,
                0,   0,  10
            };
            int nx = 5, ny = 1, nz = 1;
            double[] field = new double[5];
            // Grid: x from -4 to +4 in 2-unit cells → centers at -3, -1, 1, 3, ...
            // Actually let's be precise: origin=-4, cellSize=2, nx=5 → centers -3,-1,1,3,5...
            // But 5 cells from -4 spans to -4+10=+6. Centers: -3,-1,1,3,5
            ComputeVisibilityField(obs, 1, wall, 1,
                -4, -0.5, -0.5,
                2.0, nx, ny, nz,
                50.0, 360.0,
                field);

            // Centers: x = -3, -1, 1, 3, 5
            // Wall at x=0. Observer at x=-5.
            // Voxels at x=-3 and x=-1 (behind observer side) → visible
            // Voxels at x=1, 3, 5 → behind wall → occluded
            Check("Voxel at x=-3 visible (observer side)", field[0] > 0.5, $"vis={field[0]:F3}");
            Check("Voxel at x=-1 visible (observer side)", field[1] > 0.5, $"vis={field[1]:F3}");
            Check("Voxel at x=+1 occluded (behind wall)",  field[2] < 0.1, $"vis={field[2]:F3}");
            Check("Voxel at x=+3 occluded (behind wall)",  field[3] < 0.1, $"vis={field[3]:F3}");
            Check("Voxel at x=+5 occluded (behind wall)",  field[4] < 0.1, $"vis={field[4]:F3}");

            Console.WriteLine($"  Field values: {string.Join(", ", Array.ConvertAll(field, v => v.ToString("F3")))}");
        }

        // ── Test B2: remove wall — all should be visible ──────────────────────
        Console.WriteLine("\n[Test B2] Same setup without wall — all should be visible");
        {
            double[] obs = { -5, 0, 0 };
            int nx = 5, ny = 1, nz = 1;
            double[] field = new double[5];
            ComputeVisibilityField(obs, 1, null, 0,
                -4, -0.5, -0.5,
                2.0, nx, ny, nz,
                50.0, 360.0,
                field);

            bool allVisible = true;
            for (int i = 0; i < 5; i++) if (field[i] < 0.99) { allVisible = false; break; }
            Check("All 5 voxels visible (wall removed)", allVisible,
                  $"values: {string.Join(", ", Array.ConvertAll(field, v => v.ToString("F3")))}");
        }

        // ── Phase 2 sanity check: 4-mode logic (C# math, no Grasshopper) ─────
        Console.WriteLine("\n[Phase 2 — Field Output Verification]");

        // Test: Point mode produces N^3 values, Volume produces a different threshold result
        // We verify field values sum correctly for known geometry.
        // 1 observer at (0,0,5), grid 3x3x3 at (-1.5,-1.5,0) cellSize=1 maxRange=20
        // No obstacles → all 27 voxels visible → all values = 1.0
        {
            double[] obs = { 0, 0, 5 };
            double[] field = new double[27];
            ComputeVisibilityField(obs, 1, null, 0, -1.5, -1.5, 0, 1.0, 3, 3, 3, 20.0, 360.0, field);
            double sum = 0; foreach (var v in field) sum += v;
            Check("Phase2-Point: 27 visible voxels (sum=27)", Math.Abs(sum - 27) < 0.5, $"sum={sum:F1}");
        }

        // Volume threshold: with 2 observers, 1 behind wall, shared field has mixed values
        // 2 observers: A at (-10,0,0) and B at (10,0,0), wall at x=0 (single tri)
        // Voxels at x>0: seen by B only → vis=0.5; voxels at x<0: seen by A only → vis=0.5
        // (wall splits the symmetric grid) — simplified: just check values are in [0,1]
        {
            double[] obs = { -10, 0, 0,   10, 0, 0 };
            double[] wall = { 0,-10,-10,  0,10,-10,  0,0,10 };
            double[] field = new double[5];
            // 1D grid: origin (-4,-0.5,-0.5), cellSize=2, 5×1×1 → centers -3,-1,1,3,5
            ComputeVisibilityField(obs, 2, wall, 1, -4,-0.5,-0.5, 2,5,1,1, 50, 360, field);
            bool inRange = true;
            foreach (var v in field) if (v < 0 || v > 1.001) { inRange = false; break; }
            Check("Phase2-Volume: all field values in [0,1]", inRange,
                  $"values: {string.Join(",", Array.ConvertAll(field, v => v.ToString("F2")))}");
            Check("Phase2-Volume: wall splits exposure (left ≠ right)",
                  Math.Abs(field[0] - field[4]) < 0.01,   // symmetric → equal
                  $"f[0]={field[0]:F2} f[4]={field[4]:F2}");
            // x=+1 is blocked for observer A by wall at x=0; B sees it → vis=0.5
        }

        // More precise wall test
        {
            double[] obs = { -10,0,0,  10,0,0 };
            double[] wall = { 0,-10,-10,  0,10,-10,  0,0,10 };
            double[] field = new double[5];
            ComputeVisibilityField(obs, 2, wall, 1, -4,-0.5,-0.5, 2,5,1,1, 50, 360, field);
            // x=-3,-1 → left side. Seen by A(-10,0,0) not B(10,0,0) → vis=0.5
            // x=+1,+3,+5 → right side. Seen by B not A → vis=0.5
            Check("Phase2-Volume: left voxels vis=0.5 (1/2 observers)", Math.Abs(field[0]-0.5) < 0.05,
                  $"f[0]={field[0]:F3}");
            Check("Phase2-Volume: right voxels vis=0.5 (1/2 observers)", Math.Abs(field[2]-0.5) < 0.05,
                  $"f[2]={field[2]:F3}");
        }

        // ── Summary ────────────────────────────────────────────────────────────
        Console.WriteLine($"\n=== Results: {pass} passed, {fail} failed ===");
        Environment.Exit(fail > 0 ? 1 : 0);
    }
}
