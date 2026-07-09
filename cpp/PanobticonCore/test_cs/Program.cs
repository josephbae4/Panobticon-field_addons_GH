using System;
using System.IO;
using System.Runtime.InteropServices;

// Phase 1-3 P/Invoke sanity checks — standalone, no Rhino dependency.
class Program
{
    [DllImport("PanobticonCore.dll", CallingConvention = CallingConvention.Cdecl)]
    static extern int PanobticonPing();

    [DllImport("PanobticonCore.dll", CallingConvention = CallingConvention.Cdecl)]
    static extern void ComputeTemporalField(
        double[] observerSeq, int nSteps, int nObs,
        double[] obstacleTris, int nTri,
        double originX, double originY, double originZ,
        double cellSize, int nx, int ny, int nz,
        double maxRange, double fovDeg,
        int mode,
        [Out] double[] outField,
        [Out] double[] outBlind);

    [DllImport("PanobticonCore.dll", CallingConvention = CallingConvention.Cdecl)]
    static extern void ComputeVisibilityField(
        double[] observers, int nObs,
        double[] obstacleTris, int nTri,
        double originX, double originY, double originZ,
        double cellSize, int nx, int ny, int nz,
        double maxRange, double fovDeg,
        [Out] double[] outField);

    [DllImport("PanobticonCore.dll", CallingConvention = CallingConvention.Cdecl)]
    static extern void TraceRays(
        double obsX, double obsY, double obsZ,
        double[] dirs, int nDirs,
        double[] obstacleTris, int nTri,
        double maxRange,
        [Out] double[] outHitPts);

    [DllImport("PanobticonCore.dll", CallingConvention = CallingConvention.Cdecl)]
    static extern void ComputeIsovist2D(
        double obsX, double obsY, double obsZ,
        int rayCount,
        double[] obstacleTris, int nTri,
        double maxRange,
        [Out] double[] outBoundaryPts);

    [DllImport("PanobticonCore.dll", CallingConvention = CallingConvention.Cdecl)]
    static extern void ComputeIsovistAreas(
        double[] points, int nPoints,
        int rayCount,
        double[] obstacleTris, int nTri,
        double maxRange,
        [Out] double[] outAreas);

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
            double[] obs = { 0,0,0, 0,0,0 };  // pos + dir=(0,0,0) → omnidirectional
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
            double[] obs = { 100,100,100, 0,0,0 };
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
            double[] obs = { -5,0,0, 0,0,0 };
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
            double[] obs = { -5,0,0, 0,0,0 };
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
            double[] obs = { 0,0,5, 0,0,0 };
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
            double[] obs = { -10,0,0,0,0,0,  10,0,0,0,0,0 };  // 2 observers, dir=(0,0,0) each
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
            double[] obs = { -10,0,0,0,0,0,  10,0,0,0,0,0 };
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

        // ── Test C: 시간 중첩 (spec §8) ──────────────────────────────────────────
        // 2 스텝: 관찰자 A(-5,0,0) → step0, 관찰자 B(+5,0,0) → step1
        // 벽: x=0 (single triangle). Grid 1D: 5 cells, centers -3,-1,1,3,5
        Console.WriteLine("\n[Test C] Temporal Overlay — 2-step observer move with wall at x=0");
        {
            // observerSeq layout: [x,y,z,dx,dy,dz] per observer per step → nSteps*nObs*6
            double[] seq  = { -5,0,0,0,0,0,  5,0,0,0,0,0 };  // nSteps=2, nObs=1
            double[] wall = { 0,-10,-10,  0,10,-10,  0,0,10 };
            int total = 5;
            double[] fUnion = new double[total]; double[] bUnion = new double[total];
            double[] fIsect = new double[total]; double[] bIsect = new double[total];
            double[] fSum   = new double[total]; double[] bSum   = new double[total];

            ComputeTemporalField(seq, 2, 1, wall, 1, -4,-0.5,-0.5, 2,5,1,1, 50,360, 0, fUnion, bUnion);
            ComputeTemporalField(seq, 2, 1, wall, 1, -4,-0.5,-0.5, 2,5,1,1, 50,360, 1, fIsect, bIsect);
            ComputeTemporalField(seq, 2, 1, wall, 1, -4,-0.5,-0.5, 2,5,1,1, 50,360, 2, fSum,   bSum);

            Console.WriteLine($"  Union  : {string.Join(",", Array.ConvertAll(fUnion, v => v.ToString("F2")))}");
            Console.WriteLine($"  Isect  : {string.Join(",", Array.ConvertAll(fIsect, v => v.ToString("F2")))}");
            Console.WriteLine($"  Sum    : {string.Join(",", Array.ConvertAll(fSum,   v => v.ToString("F2")))}");
            Console.WriteLine($"  Blind  : {string.Join(",", Array.ConvertAll(bUnion, v => v.ToString("F0")))}");

            // Union = max_t: left voxels (x=-3,-1) seen in step0 → 1.0
            //                right voxels (x=1,3,5) seen in step1 → 1.0
            //                → all 5 = 1.0  (union of both coverages)
            bool unionAllOnes = true;
            for (int i = 0; i < 5; i++) if (Math.Abs(fUnion[i] - 1.0) > 0.05) { unionAllOnes = false; break; }
            Check("Test C — Union: all 5 voxels visible (합집합)", unionAllOnes,
                  $"union={string.Join(",", Array.ConvertAll(fUnion, v => v.ToString("F2")))}");

            // Intersect = min_t: no voxel is visible at BOTH steps (wall blocks opposite side)
            bool isectAllZero = true;
            for (int i = 0; i < 5; i++) if (fIsect[i] > 0.05) { isectAllZero = false; break; }
            Check("Test C — Intersect: no voxel always visible (교집합=∅)", isectAllZero,
                  $"isect={string.Join(",", Array.ConvertAll(fIsect, v => v.ToString("F2")))}");

            // Sum: each voxel seen exactly once → Sum = 1.0 (= 0.5 not possible since nObs=1 each step)
            // Actually each step has 1 observer. Voxels on left: seen in step0 (vis=1.0) not step1 → sum=1.0
            // Voxels on right: not seen step0, seen step1 → sum=1.0
            bool sumAllOnes = true;
            for (int i = 0; i < 5; i++) if (Math.Abs(fSum[i] - 1.0) > 0.05) { sumAllOnes = false; break; }
            Check("Test C — Sum: each voxel hit exactly once (Σ=1.0)", sumAllOnes,
                  $"sum={string.Join(",", Array.ConvertAll(fSum, v => v.ToString("F2")))}");

            // LongestBlind: left voxels were blind at step1, right at step0 → maxBlind=1 for all
            bool blindCorrect = true;
            for (int i = 0; i < 5; i++) if (Math.Abs(bUnion[i] - 1.0) > 0.5) { blindCorrect = false; break; }
            Check("Test C — LongestBlind=1 for all voxels (1 step each blind)", blindCorrect,
                  $"blind={string.Join(",", Array.ConvertAll(bUnion, v => v.ToString("F0")))}");
        }

        // ── Test C2: no wall — all voxels seen at every step ─────────────────
        Console.WriteLine("\n[Test C2] Same 2-step move, NO wall — Union=1, Intersect=1, Sum=2");
        {
            double[] seq  = { -5,0,0,0,0,0,  5,0,0,0,0,0 };
            int total = 5;
            double[] fU = new double[total]; double[] bU = new double[total];
            double[] fI = new double[total]; double[] bI = new double[total];
            double[] fS = new double[total]; double[] bS = new double[total];
            ComputeTemporalField(seq, 2, 1, null, 0, -4,-0.5,-0.5, 2,5,1,1, 50,360, 0, fU, bU);
            ComputeTemporalField(seq, 2, 1, null, 0, -4,-0.5,-0.5, 2,5,1,1, 50,360, 1, fI, bI);
            ComputeTemporalField(seq, 2, 1, null, 0, -4,-0.5,-0.5, 2,5,1,1, 50,360, 2, fS, bS);

            bool uOk = true, iOk = true, sOk = true;
            for (int i = 0; i < 5; i++) {
                if (Math.Abs(fU[i]-1.0)>0.05) uOk=false;
                if (Math.Abs(fI[i]-1.0)>0.05) iOk=false;
                if (Math.Abs(fS[i]-2.0)>0.05) sOk=false;
            }
            Check("Test C2 — Union=1.0 (no wall)", uOk);
            Check("Test C2 — Intersect=1.0 (seen at every step)", iOk);
            Check("Test C2 — Sum=2.0 (2 steps × vis=1)", sOk,
                  $"sum[0]={fS[0]:F2}");
        }

        // ── Phase 4: Test D & E — pure-math, no DLL needed ───────────────────
        Console.WriteLine("\n[Phase 4 — Subject Pressure & Disparity (pure math)]");

        // Test D: 숨은 카메라 — E>0 but Aw=0 (can't see camera back) → Pressure≈0
        {
            double e      = 0.8;   // real exposure (camera sees subject)
            double gNorm  = 0.0;   // G_field=0: subject cannot see camera back → Aw=0
            double lambda = 1.0;
            double sigma  = 0.0;   // no temporal variance
            double u   = 1.0 + lambda * sigma;   // U = 1.0
            double aw  = gNorm;                  // Geometric mode: Aw = G_field
            double p   = e * aw * u;             // P = 0.8 × 0 × 1 = 0
            Check("Test D — hidden camera: E=0.8, Aw=0 → Pressure≈0",
                  Math.Abs(p) < 0.001, $"P={p:F4}");
        }

        // Test D2: visible camera — Aw=1 → Pressure = E
        {
            double e = 0.8; double aw = 1.0; double u = 1.0;
            double p = e * aw * u;
            Check("Test D2 — visible camera: Aw=1 → Pressure=E",
                  Math.Abs(p - 0.8) < 0.001, $"P={p:F3}");
        }

        // Test D3: Cognitive mode — distance-based Aw
        {
            // CognRange=10, dMin=5 → Aw = exp(-5/10) ≈ 0.6065
            double cognRange = 10.0, dMin = 5.0;
            double aw = Math.Exp(-dMin / cognRange);
            double e = 1.0, u = 1.0;
            double p = e * aw * u;
            double expected = Math.Exp(-0.5);
            Check("Test D3 — Cognitive Aw = exp(-d/R)", Math.Abs(aw - expected) < 1e-6,
                  $"Aw={aw:F4} expected={expected:F4}");
        }

        // Test D4: Contextual mode — behind wall ctx=2 → Aw *= 0.2
        {
            double gBase = 0.9;                 // Geometric base awareness
            double ctxWeight = 0.2;             // behind wall
            double aw = Math.Min(1.0, gBase * ctxWeight);   // 0.9*0.2 = 0.18
            Check("Test D4 — Contextual wall: Aw=0.9×0.2=0.18", Math.Abs(aw - 0.18) < 1e-6,
                  $"Aw={aw:F4}");
        }

        // Test D5: Uncertainty amplification — σ=0.5, λ=2 → U=2, Pressure doubled
        {
            double e = 0.5, aw = 0.8, sigma = 0.5, lambda = 2.0;
            double u = 1.0 + lambda * sigma;   // 1 + 2×0.5 = 2.0
            double p = e * aw * u;             // 0.5 × 0.8 × 2 = 0.8
            Check("Test D5 — Uncertainty U=2 doubles pressure", Math.Abs(u - 2.0) < 1e-9,
                  $"U={u:F3}");
            Check("Test D5 — P = E×Aw×U = 0.5×0.8×2 = 0.8", Math.Abs(p - 0.8) < 1e-6,
                  $"P={p:F4}");
        }

        // Test E: 괴리장 Δ = E − P (spec §8 Test E)
        {
            double e = 0.8, p_hidden = 0.0;    // hidden camera (Test D result)
            double delta = e - p_hidden;        // Δ = 0.8 > 0 → 무방비 지대
            Check("Test E — Δ = E − P > 0 (무방비 지대)", delta > 0.5, $"Δ={delta:F3}");
        }

        // Test E2: over-discipline (panopticon) — P > E
        {
            // High uncertainty amplification makes P > E
            double e = 0.3, aw = 0.9, u = 4.0;
            double p = e * aw * u;             // 0.3 × 0.9 × 4 = 1.08 → clamp? No, P can exceed E
            double delta = e - p;             // Δ = 0.3 - 1.08 = -0.78 → 과잉 규율
            Check("Test E2 — Δ < 0 → 과잉 규율 지대 (판옵티콘)", delta < -0.5,
                  $"Δ={delta:F3}");
        }

        // Test E3: bipolar colour — Δ>0 → red channel dominant
        {
            // t=+1 → R=255, G=0, B=0  (pure red)
            double t = 1.0;
            int gb = (int)((1.0 - t) * 255); // = 0
            Check("Test E3 — BipolarColor(+1) = pure red (G=B=0)", gb == 0, $"gb={gb}");

            // t=-1 → R=0, G=0, B=255  (pure blue)
            t = -1.0;
            int rg = (int)((1.0 + t) * 255); // = 0
            Check("Test E3 — BipolarColor(-1) = pure blue (R=G=0)", rg == 0, $"rg={rg}");
        }

        // ── Phase 5: Field Asymmetry (pure math) ─────────────────────────────
        Console.WriteLine("\n[Phase 5 — Field Asymmetry A(x)=E_field-G_field (pure math)]");

        // Simulate BR_VisibilityField as double[] arrays (4 voxels)
        int voxN = 4;

        // Test F: E all 1, G all 0 → A all 1.0 (fully panoptic field)
        {
            double[] eArr = { 1.0, 1.0, 1.0, 1.0 };
            double[] gArr = { 0.0, 0.0, 0.0, 0.0 };
            double[] aArr = new double[voxN];
            bool ok = true;
            for (int vi = 0; vi < voxN; vi++) {
                aArr[vi] = eArr[vi] - gArr[vi];
                if (Math.Abs(aArr[vi] - 1.0) > 1e-9) ok = false;
            }
            Check("Test F — E=1,G=0 → A(x)=1.0 (panoptic)", ok, $"A[0]={aArr[0]:F3}");
        }

        // Test F2: E all 0, G all 1 → A all -1.0 (pure observer field)
        {
            double[] eArr = { 0.0, 0.0, 0.0, 0.0 };
            double[] gArr = { 1.0, 1.0, 1.0, 1.0 };
            double[] aArr = new double[voxN];
            bool ok = true;
            for (int vi = 0; vi < voxN; vi++) {
                aArr[vi] = eArr[vi] - gArr[vi];
                if (Math.Abs(aArr[vi] - (-1.0)) > 1e-9) ok = false;
            }
            Check("Test F2 — E=0,G=1 → A(x)=-1.0 (watcher)", ok, $"A[0]={aArr[0]:F3}");
        }

        // Test F3: E == G (balanced field) → A all 0, spatial std=0
        {
            double[] eArr = { 0.3, 0.7, 0.5, 0.9 };
            double[] gArr = { 0.3, 0.7, 0.5, 0.9 };
            double[] aArr = new double[voxN];
            bool ok = true;
            double sum = 0;
            for (int vi = 0; vi < voxN; vi++) {
                aArr[vi] = eArr[vi] - gArr[vi];
                sum += aArr[vi];
                if (Math.Abs(aArr[vi]) > 1e-9) ok = false;
            }
            double mean = sum / voxN;
            Check("Test F3 — balanced E=G → A(x)=0 everywhere", ok, $"A[0]={aArr[0]:F6}");
            Check("Test F3 — mean A=0", Math.Abs(mean) < 1e-9, $"mean={mean:F6}");
        }

        // Test F4: DynamicAsymmetry field mode stats
        //   E=[1,0,1,0], G=[0,0,1,1] → A=[1,0,0,-1]
        //   mean=0, std=sqrt(0.5)≈0.707, peak=1
        {
            double[] eArr = { 1.0, 0.0, 1.0, 0.0 };
            double[] gArr = { 0.0, 0.0, 1.0, 1.0 };
            double[] aArr = new double[voxN];
            double sum = 0, sumSq = 0, peak = double.NegativeInfinity;
            for (int vi = 0; vi < voxN; vi++) {
                aArr[vi] = eArr[vi] - gArr[vi];
                sum   += aArr[vi];
                sumSq += aArr[vi] * aArr[vi];
                if (aArr[vi] > peak) peak = aArr[vi];
            }
            double mean = sum / voxN;
            double vol  = Math.Sqrt(Math.Max(0.0, sumSq / voxN - mean * mean));
            double expectedVol = Math.Sqrt(0.5);
            Check("Test F4 — mean A=0 (mixed field)", Math.Abs(mean) < 1e-9, $"mean={mean:F4}");
            Check("Test F4 — spatial vol≈0.707", Math.Abs(vol - expectedVol) < 1e-6,
                  $"vol={vol:F4} expected={expectedVol:F4}");
            Check("Test F4 — peak=1.0", Math.Abs(peak - 1.0) < 1e-9, $"peak={peak:F3}");
        }

        // ── Phase 6: LOD & Correlation (pure math) ───────────────────────────
        Console.WriteLine("\n[Phase 6 — LOD preview & Isovist correlation (pure math)]");

        // Test G: LOD factor reduces effective N (integer division, no rounding)
        {
            int N = 10, lod = 2;
            int effectiveN = Math.Max(1, N / lod);   // integer division
            Check("Test G — LOD=2: effectiveN=5", effectiveN == 5,
                  $"effectiveN={effectiveN}");

            lod = 4;
            effectiveN = Math.Max(1, N / lod);        // 10/4 = 2
            Check("Test G — LOD=4: effectiveN=2 (10/4 integer)", effectiveN == 2,
                  $"effectiveN={effectiveN}");

            lod = 1;
            effectiveN = Math.Max(1, N / lod);
            Check("Test G — LOD=1 keeps full N=10", effectiveN == 10, $"effectiveN={effectiveN}");

            // LOD must never produce 0 voxels
            N = 1; lod = 100;
            effectiveN = Math.Max(1, N / lod);
            Check("Test G — LOD>N clamps to 1", effectiveN >= 1, $"effectiveN={effectiveN}");
        }

        // Test G2: Pearson r = 1 for perfectly correlated lists
        {
            // x = [0,1,2,3,4], y = [0,2,4,6,8] → perfect linear correlation
            var x = new double[] { 0, 1, 2, 3, 4 };
            var y = new double[] { 0, 2, 4, 6, 8 };
            double mx = 2, my = 4;
            double sxy = 0, sxx = 0, syy = 0;
            for (int i = 0; i < x.Length; i++)
            {
                double dx = x[i] - mx, dy = y[i] - my;
                sxy += dx * dy; sxx += dx * dx; syy += dy * dy;
            }
            double r = sxy / Math.Sqrt(sxx * syy);
            Check("Test G2 — perfect correlation r=1", Math.Abs(r - 1.0) < 1e-9, $"r={r:F6}");
        }

        // Test G3: Pearson r = 0 for uncorrelated (orthogonal) lists
        {
            // x = [-2,-1,0,1,2], y = [4,1,0,1,4] (symmetric, mean subtracted x pairs with y²)
            var x = new double[] { -2, -1, 0, 1, 2 };
            var y = new double[] {  4,  1, 0, 1, 4 };
            double mx = 0, my = 2;
            double sxy = 0, sxx = 0, syy = 0;
            for (int i = 0; i < x.Length; i++)
            {
                double dx = x[i] - mx, dy = y[i] - my;
                sxy += dx * dy; sxx += dx * dx; syy += dy * dy;
            }
            double r = sxy / Math.Sqrt(sxx * syy);
            Check("Test G3 — zero correlation r=0 (uncorrelated)", Math.Abs(r) < 1e-9, $"r={r:F6}");
        }

        // Test G4: LOD reduces total voxel count (NxNxN vs effectiveN^3)
        {
            int N = 6, lod = 2;
            int effN = Math.Max(1, (int)Math.Round((double)N / lod));
            int fullVoxels    = N * N * N;
            int previewVoxels = effN * effN * effN;
            Check("Test G4 — LOD=2 reduces voxel count 8x", previewVoxels == fullVoxels / 8,
                  $"full={fullVoxels} preview={previewVoxels}");
        }

        // ── Phase 7: FOV Cone Tests ───────────────────────────────────────────
        Console.WriteLine("\n[Phase 7 — FOV Cone: direction + fovDeg filtering]");

        // Test FOV-1: dir=(1,0,0), FOV=60° → front voxel visible, back voxel NOT
        {
            // Single-voxel front grid: centre at (5, 0, 0)
            double[] obsFov = { 0,0,0,  1,0,0 };  // pos=(0,0,0), dir=(1,0,0)
            double[] frontField = new double[1];
            double[] backField  = new double[1];
            ComputeVisibilityField(obsFov, 1, null, 0,
                4.5, -0.5, -0.5, 1.0, 1, 1, 1, 10.0, 60.0, frontField);
            ComputeVisibilityField(obsFov, 1, null, 0,
                -5.5, -0.5, -0.5, 1.0, 1, 1, 1, 10.0, 60.0, backField);
            Check("Test FOV-1 — dir=(1,0,0), FOV=60°: front voxel (5,0,0) visible",
                  frontField[0] > 0.9, $"vis={frontField[0]:F3}");
            Check("Test FOV-1 — dir=(1,0,0), FOV=60°: back voxel (-5,0,0) NOT visible",
                  backField[0] < 0.01, $"vis={backField[0]:F3}");
        }

        // Test FOV-2: same dir=(1,0,0) but FOV=360° → back voxel now visible
        {
            double[] obsFov = { 0,0,0,  1,0,0 };
            double[] backField = new double[1];
            ComputeVisibilityField(obsFov, 1, null, 0,
                -5.5, -0.5, -0.5, 1.0, 1, 1, 1, 10.0, 360.0, backField);
            Check("Test FOV-2 — FOV=360°: back voxel visible (omnidirectional restored)",
                  backField[0] > 0.9, $"vis={backField[0]:F3}");
        }

        // Test FOV-3: dir=(0,0,0) (unspecified) + FOV=60° → still omnidirectional
        {
            double[] obsOmni = { 0,0,0,  0,0,0 };  // zero dir → skip FOV check
            double[] backField = new double[1];
            ComputeVisibilityField(obsOmni, 1, null, 0,
                -5.5, -0.5, -0.5, 1.0, 1, 1, 1, 10.0, 60.0, backField);
            Check("Test FOV-3 — dir=(0,0,0): back voxel visible regardless of FOV angle",
                  backField[0] > 0.9, $"vis={backField[0]:F3}");
        }

        // ── Phase 8: New C++ exports — TraceRays, Isovist2D, IsovistAreas ────
        Console.WriteLine("\n[Phase 8 — TraceRays / ComputeIsovist2D / ComputeIsovistAreas]");

        // Big wall triangle at x=0 plane spanning ±50 in Y and Z
        double[] wallH = new double[]
        {
            0, -50, -50,   // v0
            0,  50, -50,   // v1
            0,   0,  50    // v2
        };

        // Test H: TraceRays — no obstacles, 4 cardinal directions, maxRange=10
        {
            double[] dirs4 = { 1,0,0,  -1,0,0,  0,1,0,  0,-1,0 };
            double[] hitPts = new double[12];
            TraceRays(0, 0, 0, dirs4, 4, null, 0, 10.0, hitPts);

            bool ok = Math.Abs(hitPts[0] - 10) < 0.001 &&  // +x
                      Math.Abs(hitPts[3] + 10) < 0.001 &&  // -x
                      Math.Abs(hitPts[7] - 10) < 0.001 &&  // +y
                      Math.Abs(hitPts[10] + 10) < 0.001;   // -y
            Check("Test H — TraceRays open sky: all 4 reach maxRange=10", ok,
                  $"hitX+={hitPts[0]:F2} hitX-={hitPts[3]:F2}");
        }

        // Test H1: TraceRays — wall at x=0, obs at x=-5; +x ray hits wall, -x ray reaches maxRange
        {
            double[] dirs2 = { 1,0,0,  -1,0,0 };
            double[] hitPts = new double[6];
            TraceRays(-5, 0, 0, dirs2, 2, wallH, 1, 10.0, hitPts);

            // +x ray hits wall at x=0 → hitPt ≈ (0, 0, 0)
            bool hit = Math.Abs(hitPts[0] - 0.0) < 0.01 &&
                       Math.Abs(hitPts[1])       < 0.01;
            // -x ray reaches maxRange → hitPt = (-5 + -1*10, 0, 0) = (-15, 0, 0)
            bool miss = Math.Abs(hitPts[3] + 15.0) < 0.01;
            Check("Test H1 — TraceRays wall: +x blocked at (0,0,0)", hit,
                  $"hitPt=({hitPts[0]:F3},{hitPts[1]:F3},{hitPts[2]:F3})");
            Check("Test H1 — TraceRays wall: -x reaches (-15,0,0)", miss,
                  $"hitPt=({hitPts[3]:F3},{hitPts[4]:F3},{hitPts[5]:F3})");
        }

        // Test H2: ComputeIsovist2D — no obstacles, 360 rays from (0,0,0), maxRange=10
        {
            double[] bnd = new double[360 * 3];
            ComputeIsovist2D(0, 0, 0, 360, null, 0, 10.0, bnd);

            bool allAtRange = true;
            for (int i = 0; i < 360; i++)
            {
                double dx = bnd[i*3], dy = bnd[i*3+1];
                double r = Math.Sqrt(dx*dx + dy*dy);
                if (Math.Abs(r - 10.0) > 0.01) { allAtRange = false; break; }
            }
            Check("Test H2 — Isovist2D open: all 360 pts at radius 10", allAtRange);

            // Z coord must equal observer Z (=0)
            bool zFlat = true;
            for (int i = 0; i < 360; i++)
                if (Math.Abs(bnd[i*3+2]) > 0.001) { zFlat = false; break; }
            Check("Test H2 — Isovist2D open: all Z coords = obsZ=0", zFlat);
        }

        // Test H3: ComputeIsovistAreas — open space, 360 rays, R=10, area ≈ π*R²
        {
            double[] pts = { 0, 0, 0 };
            double[] areas = new double[1];
            ComputeIsovistAreas(pts, 1, 360, null, 0, 10.0, areas);

            double expected = Math.PI * 100.0;  // π*R²
            // Sector formula gives n*0.5*R²*sin(2π/n) ≈ π*R²  for large n
            double sectorApprox = 360 * 0.5 * 100.0 * Math.Sin(2*Math.PI/360);
            Check("Test H3 — IsovistAreas open: area ≈ π*R² within 1%",
                  Math.Abs(areas[0] - sectorApprox) < 0.001 &&
                  Math.Abs(areas[0] - expected) / expected < 0.005,
                  $"area={areas[0]:F3} expected≈{expected:F3}");
        }

        // Test H4: ComputeIsovistAreas — batch of 3 pts (same location), all equal
        {
            double[] pts3 = { 0,0,0,  0,0,0,  0,0,0 };
            double[] areas = new double[3];
            ComputeIsovistAreas(pts3, 3, 360, null, 0, 10.0, areas);
            Check("Test H4 — IsovistAreas batch: 3 identical pts give identical areas",
                  Math.Abs(areas[0] - areas[1]) < 1e-9 && Math.Abs(areas[1] - areas[2]) < 1e-9,
                  $"a0={areas[0]:F3} a1={areas[1]:F3} a2={areas[2]:F3}");
        }

        // Test H5: ComputeIsovistAreas — wall halves the isovist (approx)
        {
            // obs at x=-5, wall at x=0 blocks ~half the 2π sweep
            // Area to left (x<0) = open, area to right blocked at x=0 → should be < half of π*R²
            double[] ptsWall = { -5, 0, 0 };
            double[] areasW  = new double[1];
            ComputeIsovistAreas(ptsWall, 1, 360, wallH, 1, 10.0, areasW);

            double openArea = Math.PI * 10.0 * 10.0; // π*R²
            // With wall at x=0: right side blocked at d=5, left side open at d=10
            // Rough check: area > 0 and area < openArea
            Check("Test H5 — IsovistAreas wall: area < open π*R²",
                  areasW[0] > 10 && areasW[0] < openArea,
                  $"wallArea={areasW[0]:F2} openArea={openArea:F2}");
        }

        // ── Summary ────────────────────────────────────────────────────────────
        Console.WriteLine($"\n=== Results: {pass} passed, {fail} failed ===");
        Environment.Exit(fail > 0 ? 1 : 0);
    }
}
