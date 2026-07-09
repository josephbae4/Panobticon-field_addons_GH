#include "../include/Exports.h"
#include "../include/BVH.h"
#include <cmath>
#include <cstring>
#include <algorithm>
#include <vector>

PANO_API int PanobticonPing() { return 42; }

// ── Internal: compute one visibility snapshot with a pre-built BVH ────────────
// Separating BVH construction lets ComputeTemporalField reuse it across steps.
static void ComputeVF_BVH(
    const double* observers, int nObs,
    const BVH& bvh,
    double originX, double originY, double originZ,
    double cellSize, int nx, int ny, int nz,
    double maxRange,
    double* outField)
{
    int total = nx * ny * nz;
    std::fill(outField, outField + total, 0.0);
    if (nObs == 0) return;

    const double maxRange2 = maxRange * maxRange;

    #pragma omp parallel for schedule(dynamic, 8)
    for (int vi = 0; vi < total; ++vi) {
        int iz  = vi / (nx * ny);
        int rem = vi % (nx * ny);
        int iy  = rem / nx;
        int ix  = rem % nx;

        Vec3 voxel = {
            originX + (ix + 0.5) * cellSize,
            originY + (iy + 0.5) * cellSize,
            originZ + (iz + 0.5) * cellSize
        };

        int visible = 0;
        for (int oi = 0; oi < nObs; ++oi) {
            Vec3 obs = { observers[oi*3], observers[oi*3+1], observers[oi*3+2] };
            Vec3 d   = voxel - obs;
            double dist2 = d.x*d.x + d.y*d.y + d.z*d.z;
            if (dist2 > maxRange2) continue;
            if (!bvh.isOccluded(obs, voxel)) visible++;
        }
        outField[vi] = (double)visible / nObs;
    }
}

// ── Public: single-snapshot field (builds BVH then calls internal) ─────────────
PANO_API void ComputeVisibilityField(
    const double* observers, int nObs,
    const double* obstacleTris, int nTri,
    double originX, double originY, double originZ,
    double cellSize, int nx, int ny, int nz,
    double maxRange, double fovDeg,
    double* outField)
{
    BVH bvh;
    if (nTri > 0) bvh.build(obstacleTris, nTri);
    ComputeVF_BVH(observers, nObs, bvh,
                  originX, originY, originZ,
                  cellSize, nx, ny, nz, maxRange, outField);
}

// ── Public: temporal overlay (BVH built once, reused per step) ─────────────────
// observerSeq : flat [nSteps * nObs * 3]  — nObs observers per time step
// mode        : 0=Union(max), 1=Intersect(min), 2=Sum(Σ), 3=Product(Π(1+v)-1)
// outField    : [nx*ny*nz] accumulated result, caller-allocated
// outBlind    : [nx*ny*nz] longest consecutive blind step count, caller-allocated
PANO_API void ComputeTemporalField(
    const double* observerSeq, int nSteps, int nObs,
    const double* obstacleTris, int nTri,
    double originX, double originY, double originZ,
    double cellSize, int nx, int ny, int nz,
    double maxRange, double fovDeg,
    int mode,
    double* outField,
    double* outBlind)
{
    int total = nx * ny * nz;

    // Initialise accumulators based on mode identity elements
    double initVal = (mode == 1 || mode == 3) ? 1.0 : 0.0;
    std::fill(outField, outField + total, initVal);
    std::fill(outBlind, outBlind + total, 0.0);

    if (nSteps == 0 || nObs == 0) {
        std::fill(outField, outField + total, 0.0);
        return;
    }

    // Build BVH once for all steps
    BVH bvh;
    if (nTri > 0) bvh.build(obstacleTris, nTri);

    std::vector<double> stepField(total);
    std::vector<int>    curBlind(total, 0);

    for (int t = 0; t < nSteps; ++t) {
        const double* obs_t = observerSeq + (long long)t * nObs * 3;

        ComputeVF_BVH(obs_t, nObs, bvh,
                      originX, originY, originZ,
                      cellSize, nx, ny, nz, maxRange,
                      stepField.data());

        for (int vi = 0; vi < total; ++vi) {
            double v = stepField[vi];

            // --- blind streak ---
            if (v < 1e-9) {
                ++curBlind[vi];
                if (curBlind[vi] > (int)outBlind[vi])
                    outBlind[vi] = (double)curBlind[vi];
            } else {
                curBlind[vi] = 0;
            }

            // --- accumulate ---
            switch (mode) {
                case 0:  // Union: running max
                    if (v > outField[vi]) outField[vi] = v; break;
                case 1:  // Intersect: running min
                    if (v < outField[vi]) outField[vi] = v; break;
                case 2:  // Sum: Σ V_t
                    outField[vi] += v; break;
                default: // Product: Π(1 + V_t)   (subtract 1 at end)
                    outField[vi] *= (1.0 + v); break;
            }
        }
    }

    // Product: finalise by subtracting 1 (identity was 1, now convert to Π-1)
    if (mode == 3) {
        for (int vi = 0; vi < total; ++vi)
            outField[vi] -= 1.0;
    }
}
