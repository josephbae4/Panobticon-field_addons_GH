# PANOBTICON FIELD

> A Rhino / Grasshopper plugin that quantifies the structural asymmetry of surveillance — *who sees without being seen, and who is seen without seeing back* — as a computable 3D field.

Bentham's Panopticon (1791) and Foucault's reading of it are the conceptual grounding. The engineering contribution is a voxel-based **visibility field** computed by a native C++ BVH raycaster, accumulated over time and observer populations, and decomposed into psychological pressure through an awareness–uncertainty model.

---

## Conceptual foundation

Classical visibility tools (Isovist, VGA) define visibility as a symmetric relation: if point *p* sees point *q*, then *q* sees *p* by the same mathematics. This symmetry is precisely what makes them unable to express panoptic asymmetry — the guard sees without being seen, the prisoner is seen without being able to see back.

Panobticon Field breaks this by separating two directed quantities:

```
E(x)  — Exposure:   observer → point  (how visible is x to the observer set)
G(x)  — Gaze:       point → observer  (how much can x see back)
A(x)  = E(x) − G(x) — Asymmetry
```

`A(x) > 0` : panoptic position — seen, but cannot see back  
`A(x) < 0` : watcher position — sees, but is not seen  
`A(x) = 0` : symmetric — typical of open public space

---

## What changed from V2 to V3

V2 computed these quantities as point-to-point scalar relations. That was enough to express asymmetry at a location, but not enough to express **surveillance as an overlapping region** — a CCTV camera doesn't cover a point, it covers an area; multiple cameras' coverage areas overlap in time; the density of that overlap *is* the surveillance structure.

V3 redefines the computation target:

```
V2: scalar relation between point p and observer o
V3: visibility field  V(x, t) : R³ × time → [0, 1]
    where V(x, t) = fraction of observers that can see x at time t
```

Everything else follows from this redefinition.

---

## Architecture

```
Grasshopper (.gha)
  └─ Panobticon.Components (C#)   — thin GH_Component wrappers + visualization
       ├─ Panobticon.Core (C#)    — V2 engine (Exposure / Gaze / Asymmetry)
       └─ PanobticonCore.dll (C++) — V3 voxel field engine
            ├─ BVH (slab AABB + Möller–Trumbore triangle intersection)
            ├─ ComputeVisibilityField  — single-snapshot voxel field, OpenMP
            ├─ ComputeTemporalField   — multi-step accumulation, OpenMP
            ├─ TraceRays              — line-mode raycasting
            └─ ComputeIsovist2D / ComputeIsovistAreas  — 2D isovist baseline
```

C# components call the native DLL via P/Invoke with **batch (scene-level) calls** — the entire observer set and obstacle geometry is marshalled once per computation, not once per point. This makes city-scale voxel grids tractable.

---

## Components

### 0_Agents — define observers and subjects

| Component | Description |
|---|---|
| Observer Agent | Camera / guard: position, direction, FOV, range, atmospheric decay → `BR_GazeData` |
| Subject Agent | Evaluation point: psychological sensitivity (η), behaviour type |
| CCTV Loader | Load camera positions from CSV / GeoJSON (Seoul EPSG:5186 built-in) |
| Building Loader | Load building geometry from GeoJSON |
| Panobticon Settings | Six shared physical parameters in one Goo object |

### 1_Field — V2 directed gaze field

| Component | Description |
|---|---|
| Exposure | E(p): fraction of observers that can see each point |
| Gaze | G(p): how much each point can see back (Geometric / Cognitive / Blend tab) |
| Dynamic Exposure / Gaze | Time-series versions with patrol path sampling |
| Power Analyst | Core engine: psychological pressure P = f(E, observer geometry) |
| Temporal Sim | Time-averaged exposure along a patrol path |

### 2_Formation — asymmetry field

| Component | Description |
|---|---|
| Asymmetry | A(x) = E(x) − G(x), static |
| Dynamic Asymmetry | A(x, t), time-resolved |

### 3_Display — visualization

| Component | Description |
|---|---|
| Display Conductor | Unified colorizer: Gradient / Bipolar / Grade; HUD with stats + histogram |
| Graph Reporter | Mean, variance, Gini, coverage %, fitness score |
| Report Exporter | CSV export |

### 4_Metrics — baselines and correlation

| Component | Description |
|---|---|
| Baseline Isovist | 2D isovist area per point (radial ray fan) |
| Baseline VGA | VGA connectivity and normalized integration |
| Correlation Report | Pearson r between any two field series |
| Metrics Export | Per-point CSV |

### 5_Audit — security analysis

| Component | Description |
|---|---|
| Vulnerability Grade | 4-tier classification of blind spots |
| Dead Zone Finder | Spatial clustering of surveillance gaps |
| Placement Optimizer | Recommended positions for new cameras |

### 6_Field3D — V3 voxel visibility field *(new in V3)*

| Component | Description |
|---|---|
| **Visibility Field** | 3D voxel field in four modes (tab-switch): **Point** discrete samples, **Line** raytrace visualization, **Surface** isovist polygon, **Volume** 3D voxel mesh. Inputs: Observers, Obstacles, Origin, CellSize, N, MaxRange, RayCount, Threshold, LodFactor, **Directions**, **FovDeg** |
| **Temporal Overlay** | Accumulates V(x,t) over time: **Union** (max), **Intersect** (min), **Sum**, **Product** (×). PatrolPath uses curve tangent as viewing direction. Outputs LongestBlind per voxel |
| **Subject Pressure** | P(x) = E_field(x) × Aw(x) × U(x). Aw: awareness coefficient (Geometric / Cognitive / Contextual tab). U: uncertainty amplifier = 1 + λ · σ_t[V(x,t)] |
| **Disparity Field** | Δ(x) = E_field(x) − P(x). Δ > 0: unguarded zone (exposed but no psychological pressure). Δ < 0: over-disciplined zone (Foucault's internalised surveillance) |
| **Field Validation** | Pearson r between V3 field and classical isovist baseline |

---

## Visibility Field modes explained

The four modes of `C06_VisibilityField` answer different questions about the same scene:

| Mode | Question answered | Output |
|---|---|---|
| Point | Where is surveillance dense? | Voxel centre points + visibility [0,1] |
| Line | Where does each ray stop? | Ray lines + hit points |
| Surface | How large is each observer's coverage area? | Isovist polygon mesh |
| Volume | What is the 3D surveillance envelope? | Voxel box mesh |

---

## Temporal accumulation

`C06_TemporalOverlay` accumulates a sequence of snapshots V(x, t):

```
Union     V∪(x) = max_t V(x,t)          — ever-visible coverage
Intersect V∩(x) = min_t V(x,t)          — persistently watched
Sum       VΣ(x) = Σ_t V(x,t)            — cumulative exposure (>1 possible)
Product   V×(x) = Π_t(1 + V(x,t)) − 1  — multiplicative amplification
```

`LongestBlind(x)` — the longest consecutive run of time steps during which x was not seen — is output as a separate field. This is the spatial equivalent of Foucault's "uncertainty": the voxels with high LongestBlind are the ones where a subject can act unobserved for the longest time.

---

## Subject pressure model

The standard reading of panopticism conflates *being visible* with *feeling pressure*. Panobticon Field separates them:

```
P(x) = E_field(x) × Aw(x) × U(x)

Aw(x) — awareness coefficient (how much the subject perceives the observer)
  Geometric:   optical awareness (occlusion-aware)
  Cognitive:   distance-based decay (occlusion-blind — "I can sense it")
  Contextual:  CPTED natural surveillance: open × 1.0 / window × 0.6 /
               behind wall × 0.2 / reflective surface × 1.3

U(x) — uncertainty amplifier
  U = 1 + λ · σ_t[V(x,t)]
  Temporal variance in visibility → not knowing when you're watched → more pressure
```

`DisparityField` outputs `Δ(x) = E_field(x) − P(x)`:  
- `Δ > 0`: exposed but pressure-free — the genuinely unguarded zone  
- `Δ < 0`: pressure exceeds actual exposure — Foucault's internalised discipline made measurable

---

## FOV cone — directional observers

Each observer in V3 carries a viewing direction `(dx, dy, dz)` in addition to position `(x, y, z)`. A voxel is tested against the FOV cone before ray casting:

```
cosAngle = dot(normalize(voxel − obs), normalize(obsDir))
if cosAngle < cos(fovDeg / 2) → skip voxel (outside cone)
```

Setting `(dx, dy, dz) = (0, 0, 0)` or `FovDeg = 360` restores full omnidirectional behaviour (backward compatible). In `C06_TemporalOverlay`, when a PatrolPath is used the curve tangent at each sample point is automatically used as the viewing direction.

---

## Requirements

| | |
|---|---|
| Rhino | 8 SR1 or later |
| Grasshopper | bundled with Rhino 8 |
| .NET | Framework 4.8 |
| Visual C++ runtime | VS2022 redistributable (for PanobticonCore.dll) |
| Visual Studio | 2022 (to build from source) |

---

## Installation

### Build from source

```
git clone https://github.com/josephbae4/Panobticon-field_addons_GH.git
```

1. Open `Panobticon.sln` in Visual Studio 2022.
2. Set configuration to **Release | x64**.
3. Build solution (`Ctrl+Shift+B`). This builds:
   - `PanobticonCore.dll` — C++ native engine (requires `cpp/PanobticonCore/PanobticonCore.vcxproj`)
   - `Panobticon.Components.gha` — Grasshopper plugin
   - `Panobticon.Core.dll` — shared C# engine
4. Copy the following three files to your Grasshopper Libraries folder:
   ```
   cpp/PanobticonCore/bin/PanobticonCore.dll
   src/Panobticon.Components/bin/Release/Panobticon.Components.gha
   src/Panobticon.Components/bin/Release/Panobticon.Core.dll
   ```
   > `File → Special Folders → Components Folder` in Grasshopper  
   > (typically `%AppData%\Grasshopper\Libraries\`)
5. Right-click each file → **Properties → Unblock**.
6. Fully close and reopen Rhino.

The **PANOBTICON FIELD** tab will appear in Grasshopper.

---

## Verification

The C++ engine has a standalone sanity harness:

```
dotnet run --project cpp/PanobticonCore/test_cs/PInvokeTest.csproj
```

Expected output: `=== Results: 57 passed, 0 failed ===`

The 57 tests cover: ping, occlusion correctness, multi-observer averaging, temporal accumulation (Union / Intersect / Sum / LongestBlind), pure-math metrics (Pressure, Asymmetry, LOD, Pearson r), and three FOV cone tests (directional filtering, 360° fallback, zero-direction backward compat).

---

## Project structure

```
Panobticon-field_addons_GH/
├── Panobticon.sln
├── README.md
├── README.ko.md
├── cpp/
│   └── PanobticonCore/          — C++ native engine
│       ├── PanobticonCore.vcxproj
│       ├── include/
│       │   ├── BVH.h            — slab AABB + Möller–Trumbore BVH
│       │   └── Exports.h        — public C API (extern "C")
│       ├── src/
│       │   └── Exports.cpp      — ComputeVisibilityField / TemporalField / etc.
│       └── test_cs/
│           └── Program.cs       — 57-test P/Invoke sanity harness
└── src/
    ├── Panobticon.Core/          — shared C# engine (V2 Exposure/Gaze/Asymmetry)
    └── Panobticon.Components/    — Grasshopper plugin
        ├── Bridge/
        │   └── PanobticonCoreBridge.cs   — P/Invoke wrappers
        ├── Field3D/              — V3 components (C06_*)
        ├── Agents/               — C00_*
        ├── Field/                — C01_*
        ├── Asymmetry/            — C02_*
        ├── Display/              — C03_*
        └── Metrics/              — C04_*
```

---

## AI disclosure

This project uses generative AI (Claude by Anthropic) for code generation and documentation. Research design, validation, and intellectual claims are the authors' responsibility.

---

## License

MIT License — Copyright (c) 2026 josephbae4
