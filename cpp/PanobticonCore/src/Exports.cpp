#include "../include/Exports.h"
#include "../include/BVH.h"
#include <cmath>
#include <cstring>

PANO_API int PanobticonPing() { return 42; }

PANO_API void ComputeVisibilityField(
    const double* observers, int nObs,
    const double* obstacleTris, int nTri,
    double originX, double originY, double originZ,
    double cellSize, int nx, int ny, int nz,
    double maxRange, double fovDeg,
    double* outField)
{
    int total = nx * ny * nz;
    std::memset(outField, 0, total * sizeof(double));

    if (nObs == 0) return;

    // Build BVH from obstacle triangles
    BVH bvh;
    if (nTri > 0) bvh.build(obstacleTris, nTri);

    const double maxRange2 = maxRange * maxRange;

    // Per-voxel visibility computation
    #pragma omp parallel for schedule(dynamic, 8)
    for (int vi = 0; vi < total; ++vi) {
        int iz = vi / (nx * ny);
        int rem = vi % (nx * ny);
        int iy = rem / nx;
        int ix = rem % nx;

        Vec3 voxel = {
            originX + (ix + 0.5) * cellSize,
            originY + (iy + 0.5) * cellSize,
            originZ + (iz + 0.5) * cellSize
        };

        int visible = 0;
        for (int oi = 0; oi < nObs; ++oi) {
            Vec3 obs = { observers[oi*3], observers[oi*3+1], observers[oi*3+2] };
            Vec3 d = voxel - obs;
            double dist2 = d.x*d.x + d.y*d.y + d.z*d.z;
            if (dist2 > maxRange2) continue;
            if (!bvh.isOccluded(obs, voxel)) visible++;
        }
        outField[vi] = (double)visible / nObs;
    }
}
