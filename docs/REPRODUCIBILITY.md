# Reproducibility

All stochastic-free experiments are fully deterministic given
`BR_SimulationSettings` (Epsilon, SigmoidGain, NormalizeByMaxDistance,
OcclusionTolerance, EndpointOffsetFraction, Seed).

## Environment
- Rhino 8 (RhinoCommon/Grasshopper NuGet 8.0.x), .NET Framework 4.8, VS 2022.

## Experiments (Panobticon.Validation)
| CSV | Sweeps | Reports |
|-----|--------|---------|
| sensitivity.csv | β ∈ {0,0.5,1,2}, gain ∈ {0.5,1,2,5} | mean, variance, Gini on a 21×21 grid, single omni observer |
| groundtruth.csv | FOV ∈ {30,60,90,120,180,360} | coverage recovery accuracy vs analytic cone (free space) |
| performance.csv | grid ∈ {20,40,80}², observers ∈ {1,4,16} | serial vs parallel ms + speedup |

## To reproduce
```
Panobticon.Validation.exe all .\out
```
Each scene is constructed in code (no external geometry), so results depend only on
the engine and the documented settings.

## Tests
`Panobticon.Tests` asserts: intensity range/FOV culling, distance monotonicity,
**scale invariance**, sigmoid bounds, statistics correctness, escape-vector
direction, static-behaviour zeroing, and serial==parallel agreement.
