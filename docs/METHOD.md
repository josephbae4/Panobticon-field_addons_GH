# Method specification

## 1. Physical intensity of a single gaze
For observer *o* and point *p* with Euclidean distance *d*:

- Range cull: if `d > MaxDistance` → 0
- FOV cull: if angle(Direction, p−o) > FOV/2 → 0
- Dimensionless distance: `d_eff = d / MaxDistance`  (when normalization on)
- Attenuation: `I = Power · exp(−β · d_eff) / (d_eff² + ε)`

`ε` is a singularity guard. Normalizing by `MaxDistance` makes `I` invariant to the
model's unit system, fixing the original scale dependence.

## 2. Occlusion (line of sight)
A sight segment o→p is built once and shortened by `EndpointOffsetFraction` at the
p end to avoid false self-intersection when p sits on a surface.
- **Binary LOD**: any intersection → visibility 0, else 1 (short-circuits).
- **High-res LOD**: count layer hits *h*, visibility = `κ^h` (κ = transmittance).

## 3. Accumulated force and escape vector
`force = Σ_o I_o · vis_o`, and `escape = Σ_o unit(p − o) · (I_o · vis_o)`
(points away from observers).

## 4. Psychological pressure
`P = σ(k · force + η) = 1 / (1 + e^−(k·force + η))`, returning 0 when force = 0.
`k` (SigmoidGain) sets field contrast and decouples [0,1] mapping from absolute force.

## 5. Behaviour mapping
- `Static (0)` → zero vector
- `Dynamic (1)` → escape vector (away)
- `Target (2)` → reversed (toward observers)

## 6. Temporal integration
A patrol curve is sampled into N time slices; per-point pressure is averaged over
the cycle to give time-integrated exposure — the measure absent from static isovist.

## 7. Baselines for validation
- Isovist area (radial ray fan, bisection on first hit)
- Naive viewshed count (observers with LOS, ignoring decay)
- VGA-style visual connectivity / normalized integration
Correlate the field against each with Pearson r and r².
