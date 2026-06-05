# PANOBTICON FIELD

> A Rhino 8 / Grasshopper plugin that models surveillance as a continuous **gaze-exposure field** and drives generative spatial morphogenesis.

Foucault's panopticism is the conceptual motivation. The engineering contribution is a **unit-invariant, physics-based gaze field** that (a) computes psychological pressure from observer geometry, (b) drives 1D / 2D / 3D form generation, and (c) is validated against classical visibility baselines (isovist, viewshed, VGA).

---

## What it does

The plugin translates *who can see where, and how intensely* into a scalar pressure field across a spatial grid. High-pressure zones represent areas of maximum surveillance exposure; low-pressure zones are spatial refuges. That field then drives three kinds of generative form:

- **Flow Tectonics** — escape-path streamlines through the field
- **Surface Morph** — mesh deformation along vertex normals
- **Volume Modulator** — voxel erosion where pressure exceeds a threshold

A dedicated **Metrics / Validation** panel lets the field be compared against isovist area, viewshed counts, and VGA connectivity — making the tool suitable for quantitative design research.

---

## Requirements

| | |
|---|---|
| Rhino | 8 SR1 or later |
| Grasshopper | bundled with Rhino 8 |
| Visual Studio | 2022 (for building from source) |
| .NET | Framework 4.8 |

---

## Installation

### Build from source

```
git clone https://github.com/josephbae4/PanobticonField.git
```

1. Open `Panobticon.sln` in **Visual Studio 2022**.
2. Restore NuGet packages (`Solution → Restore NuGet Packages`).
3. Build the `Panobticon.Components` project (Release or Debug).
4. Navigate to the build output folder:
   ```
   src/Panobticon.Components/bin/Debug/net48/
   ```
5. Copy **both** files to your Grasshopper Libraries folder:
   ```
   Panobticon.Components.gha
   Panobticon.Core.dll
   ```
   > Grasshopper Libraries folder: in Grasshopper go to  
   > `File → Special Folders → Components Folder`  
   > (typically `%AppData%\Grasshopper\Libraries\`)

6. Right-click each file → **Properties → Unblock** (Windows security).
7. Fully close and reopen Rhino.

The **PANOBTICON FIELD** tab will appear in Grasshopper.

> `RhinoCommon.dll` and `Grasshopper.dll` do **not** need to be copied — they are already installed with Rhino.

---

## Grasshopper components

### 0_Agents — define who watches and who is watched

| Component | Nickname | Description |
|---|---|---|
| Observer Agent | `Obs-Agent` | Packages camera/guard positions, directions, FOV, range, and atmospheric decay into `BR_GazeData` objects |
| Subject Agent | `Sub-Agent` | Assigns psychological sensitivity (Eta) and behaviour type (Static / Dynamic / Target) to evaluation points |

### 1_Field — compute the surveillance field

| Component | Nickname | Description |
|---|---|---|
| Spatial Probe | `S-Probe` | Generates an analysis point grid by ray-shooting a Brep surface downward at a given spacing |
| Power Analyst | `P-Analyst` | **Core engine node.** Runs the parallel field solver; outputs normalized pressure (0–1) and behaviour-adjusted resultant vectors |
| Temporal Sim | `T-Sim` | Samples a moving observer along a patrol path and time-averages exposure across N discrete time steps |

### 2_Formation — generate form from the field

| Component | Nickname | Description |
|---|---|---|
| Flow Tectonics | `Flow-T` | Euler-integrates escape streamlines from seed points through the vector field; optional orthogonal (grid-locked) mode |
| Surface Morph | `Surf-M` | Displaces mesh vertices along their normals by the dot-product of the escape vector with the normal |
| Volume Modulator | `Vol-M` | Voxelizes a Brep volume and erodes voxels whose pressure exceeds a threshold |
| Fitness Bridge | `F-Bridge` | Outputs `|mean exposure − target|` as a single penalty number for Galapagos / Wallacei optimization loops |

### 3_Display — visualize

| Component | Nickname | Description |
|---|---|---|
| Visual Flow | `V-Flow` | Draws vector lines and maps pressure to a blue → red color gradient |
| Graph Reporter | `G-Report` | Reports mean, variance, Gini, coverage %, exposed / hidden zone point lists, and a variance-matching fitness score |

### 4_Metrics — validate and export

| Component | Nickname | Description |
|---|---|---|
| Metrics Export | `M-Export` | Computes mean, variance, Gini, coverage and optionally writes a per-point CSV |
| Baseline Isovist | `B-Isovist` | Calculates 2D isovist area (radial ray fan) and binary viewshed count per point |
| Baseline VGA | `B-VGA` | Computes VGA-style visual connectivity and normalized integration (O(n²); warns above 2000 points) |
| Correlation Report | `Corr` | Computes Pearson r and r² between the gaze field and any baseline series |

---

## Basic workflow

```
[Point list]  ──→  Observer Agent ──┐
                                    ├──→  Power Analyst ──→  Visual Flow
[Point list]  ──→  Subject Agent  ──┘      │
        ↑                                  ├──→  Flow Tectonics
   Spatial Probe                           ├──→  Surface Morph
   (auto-grid a Brep)                      ├──→  Volume Modulator
                                           ├──→  Graph Reporter
                                           └──→  Metrics Export  →  CSV
```

---

## Physics model

### Gaze intensity at a point

For observer *o* and evaluation point *p* at distance *d*:

```
d_eff    = d / MaxDistance                      (dimensionless — unit-invariant)
I        = Power · exp(−β · d_eff) / (d_eff² + ε)
```

Points outside `MaxDistance` or outside the FOV cone return zero intensity.  
`β` is atmospheric decay; `ε` is a singularity guard.

### Psychological pressure

```
force    = Σ_o  I_o · vis_o
pressure = 1 / (1 + exp(−(k · force + η)))      k = SigmoidGain, η = Tolerance
```

`k` controls field contrast and decouples the 0–1 mapping from absolute model scale.  
Pressure is forced to zero when force is zero (no observers visible).

### Occlusion

- **Binary** (default): first obstacle hit → visibility = 0
- **High-res**: `visibility = κ^h` where *h* = layer hit count, *κ* = transmittance

### Behaviour

| Type | Integer | Resultant vector |
|---|---|---|
| Static | 0 | Zero (no movement) |
| Dynamic | 1 | Away from observers (escape) |
| Target | 2 | Toward observers (attraction) |

---

## Headless validation harness

`Panobticon.Validation` is a standalone console program that runs experiments **without opening Rhino**, writing CSV data for paper tables and figures.

### Build

Build the `Panobticon.Validation` project in Visual Studio.  
Requires Rhino 8 installed at the default path (`C:\Program Files\Rhino 8\System\`).

### Run

```
Panobticon.Validation.exe [mode] [output-directory]
```

| Mode | What it runs |
|---|---|
| `sensitivity` | Sweeps β, gain, FOV, grid resolution → stability and convergence curves |
| `groundtruth` | Measures model recovery accuracy against analytically known coverage |
| `performance` | Benchmarks serial vs parallel runtime at increasing problem sizes |
| `all` | Runs all three in sequence |

**Example:**
```
Panobticon.Validation.exe all C:\results\
```

Writes `sensitivity.csv`, `groundtruth.csv`, `performance.csv` to the output folder.  
The harness prints progress to the console; no Rhino UI window appears.

---

## Run unit tests

```
dotnet test
```

Or use **Test Explorer** in Visual Studio. Key tests:

- `Field_IsScaleInvariant_WhenNormalized` — geometry scaled ×1000 preserves intensity ratios
- `FieldSolverTests.Serial_Equals_Parallel` — parallelization does not change results
- `StatisticalMetricsTests` — mean, variance, Gini, Pearson r

---

## Project structure

```
PanobticonField/
├── Panobticon.sln
├── README.md
├── docs/
│   ├── METHOD.md            physics + validation spec
│   └── REPRODUCIBILITY.md   experiment reproduction guide
└── src/
    ├── Panobticon.Core/
    │   ├── Config/          BR_SimulationSettings
    │   ├── Data/            BR_GazeData, BR_SubjectData, BR_FieldSample
    │   ├── Engine/          BR_PhysicsEngine, BR_OcclusionLogic,
    │   │                    BR_FieldSolver, BR_TemporalIntegrator
    │   └── Analysis/        BR_StatisticalMetrics, BR_IsovistBaseline,
    │                        BR_VisibilityGraph, BR_GroundTruth
    ├── Panobticon.Components/
    │   ├── Agents/          C00_*
    │   ├── Field/           C01_*
    │   ├── Formation/       C02_*
    │   ├── Display/         C03_*
    │   └── Metrics/         C04_*
    ├── Panobticon.Validation/
    │   ├── Program.cs
    │   ├── ValidationHarness.cs
    │   ├── Experiment_Sensitivity.cs
    │   ├── Experiment_GroundTruth.cs
    │   └── Experiment_Performance.cs
    └── Panobticon.Tests/
        ├── PhysicsEngineTests.cs
        ├── OcclusionLogicTests.cs
        ├── StatisticalMetricsTests.cs
        └── FieldSolverTests.cs
```

---

## Key design decisions

**Scale invariance.** Distance is divided by `MaxDistance` before attenuation, making intensity dimensionless. Results are identical whether the model is built in millimetres or metres.

**Single implementation.** All observer × point loops run through `BR_FieldSolver`, which is shared by the Grasshopper components, the unit tests, and the validation harness. There is no duplicate calculation path.

**Separation of engine and UI.** `Panobticon.Core` has no dependency on Grasshopper types. The GH components are thin wrappers that unwrap `GH_ObjectWrapper` inputs and delegate to Core.

**Reproducibility.** All constants (epsilon, sigmoid gain, occlusion tolerance, RNG seed) live in `BR_SimulationSettings`. Fix the settings instance and every run is deterministic.

---

## AI disclosure

This project uses generative AI tools (Claude by Anthropic) to assist with code generation and documentation. All research design, validation execution, and intellectual claims remain the authors' responsibility.

---

## License

MIT License

Copyright (c) 2026 josephbae4

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
