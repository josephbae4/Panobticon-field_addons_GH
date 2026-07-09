#include "../include/Exports.h"
#include "../include/BVH.h"
#include <cmath>
#include <cstring>
#include <algorithm>
#include <vector>

PANO_API int PanobticonPing() { return 42; }

// ── Internal: visibility snapshot with pre-built BVH ─────────────────────────
//
// observers layout: [x,y,z,dx,dy,dz] × nObs   (6 doubles per observer)
//   (dx,dy,dz) = viewing direction;  (0,0,0) = omnidirectional (FOV ignored)
// fovDeg: full cone angle in degrees; 360 = omnidirectional
//
static void ComputeVF_BVH(
    const double* observers, int nObs,
    const BVH& bvh,
    double originX, double originY, double originZ,
    double cellSize, int nx, int ny, int nz,
    double maxRange,
    double fovDeg,
    double* outField)
{
    int total = nx * ny * nz;
    std::fill(outField, outField + total, 0.0);
    if (nObs == 0) return;

    const double maxRange2   = maxRange * maxRange;
    const double cosHalfFov  = std::cos(fovDeg * 0.5 * 3.14159265358979323846 / 180.0);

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
            Vec3 obs    = { observers[oi*6],   observers[oi*6+1], observers[oi*6+2] };
            Vec3 obsDir = { observers[oi*6+3], observers[oi*6+4], observers[oi*6+5] };

            Vec3 toVoxel = voxel - obs;
            double dist2 = toVoxel.x*toVoxel.x + toVoxel.y*toVoxel.y + toVoxel.z*toVoxel.z;
            if (dist2 > maxRange2) continue;

            // FOV cone check — skipped when direction is zero (omnidirectional)
            double dirLen2 = obsDir.x*obsDir.x + obsDir.y*obsDir.y + obsDir.z*obsDir.z;
            if (dirLen2 > 1e-12) {
                double dist    = std::sqrt(dist2);
                if (dist < 1e-12) { ++visible; continue; }  // observer == voxel centre
                Vec3 toVoxelN  = { toVoxel.x/dist, toVoxel.y/dist, toVoxel.z/dist };
                double dirLen  = std::sqrt(dirLen2);
                Vec3 obsDirN   = { obsDir.x/dirLen, obsDir.y/dirLen, obsDir.z/dirLen };
                double cosAngle = toVoxelN.x*obsDirN.x + toVoxelN.y*obsDirN.y + toVoxelN.z*obsDirN.z;
                if (cosAngle < cosHalfFov) continue;  // outside FOV cone
            }

            if (!bvh.isOccluded(obs, voxel)) visible++;
        }
        outField[vi] = (double)visible / nObs;
    }
}

// ── Public: single-snapshot field ─────────────────────────────────────────────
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
                  cellSize, nx, ny, nz, maxRange, fovDeg, outField);
}

// ── Public: temporal overlay ───────────────────────────────────────────────────
// observerSeq layout: [x,y,z,dx,dy,dz] × nObs per step → total nSteps*nObs*6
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

    double initVal = (mode == 1 || mode == 3) ? 1.0 : 0.0;
    std::fill(outField, outField + total, initVal);
    std::fill(outBlind, outBlind + total, 0.0);

    if (nSteps == 0 || nObs == 0) {
        std::fill(outField, outField + total, 0.0);
        return;
    }

    BVH bvh;
    if (nTri > 0) bvh.build(obstacleTris, nTri);

    std::vector<double> stepField(total);
    std::vector<int>    curBlind(total, 0);

    for (int t = 0; t < nSteps; ++t) {
        const double* obs_t = observerSeq + (long long)t * nObs * 6;  // 6 per observer

        ComputeVF_BVH(obs_t, nObs, bvh,
                      originX, originY, originZ,
                      cellSize, nx, ny, nz, maxRange, fovDeg,
                      stepField.data());

        for (int vi = 0; vi < total; ++vi) {
            double v = stepField[vi];

            if (v < 1e-9) {
                ++curBlind[vi];
                if (curBlind[vi] > (int)outBlind[vi])
                    outBlind[vi] = (double)curBlind[vi];
            } else {
                curBlind[vi] = 0;
            }

            switch (mode) {
                case 0:  if (v > outField[vi]) outField[vi] = v; break;
                case 1:  if (v < outField[vi]) outField[vi] = v; break;
                case 2:  outField[vi] += v; break;
                default: outField[vi] *= (1.0 + v); break;
            }
        }
    }

    if (mode == 3) {
        for (int vi = 0; vi < total; ++vi)
            outField[vi] -= 1.0;
    }
}

// ── Ray tracing — Line mode ───────────────────────────────────────────────────
PANO_API void TraceRays(
    double obsX, double obsY, double obsZ,
    const double* dirs, int nDirs,
    const double* obstacleTris, int nTri,
    double maxRange,
    double* outHitPts)
{
    BVH bvh;
    if (nTri > 0) bvh.build(obstacleTris, nTri);
    Vec3 obs(obsX, obsY, obsZ);

    #pragma omp parallel for schedule(static)
    for (int i = 0; i < nDirs; ++i) {
        Vec3 dir(dirs[i*3], dirs[i*3+1], dirs[i*3+2]);
        double t = bvh.firstHitT(obs, dir, maxRange);
        outHitPts[i*3]   = obs.x + dir.x * t;
        outHitPts[i*3+1] = obs.y + dir.y * t;
        outHitPts[i*3+2] = obs.z + dir.z * t;
    }
}

// ── 2D Isovist boundary — Surface mode ───────────────────────────────────────
PANO_API void ComputeIsovist2D(
    double obsX, double obsY, double obsZ,
    int rayCount,
    const double* obstacleTris, int nTri,
    double maxRange,
    double* outBoundaryPts)
{
    BVH bvh;
    if (nTri > 0) bvh.build(obstacleTris, nTri);
    Vec3 obs(obsX, obsY, obsZ);
    const double TWO_PI = 6.283185307179586;

    #pragma omp parallel for schedule(static)
    for (int i = 0; i < rayCount; ++i) {
        double angle = TWO_PI * i / rayCount;
        Vec3 dir(std::cos(angle), std::sin(angle), 0.0);
        double t = bvh.firstHitT(obs, dir, maxRange);
        outBoundaryPts[i*3]   = obs.x + dir.x * t;
        outBoundaryPts[i*3+1] = obs.y + dir.y * t;
        outBoundaryPts[i*3+2] = obs.z;
    }
}

// ── Batch isovist areas — FieldValidation ─────────────────────────────────────
PANO_API void ComputeIsovistAreas(
    const double* points, int nPoints,
    int rayCount,
    const double* obstacleTris, int nTri,
    double maxRange,
    double* outAreas)
{
    BVH bvh;
    if (nTri > 0) bvh.build(obstacleTris, nTri);

    const double TWO_PI  = 6.283185307179586;
    const double dTheta  = TWO_PI / rayCount;
    const double sinDT   = std::sin(dTheta);

    #pragma omp parallel for schedule(dynamic, 4)
    for (int pi = 0; pi < nPoints; ++pi) {
        Vec3 obs(points[pi*3], points[pi*3+1], points[pi*3+2]);

        std::vector<double> radii(rayCount);
        for (int i = 0; i < rayCount; ++i) {
            double angle = TWO_PI * i / rayCount;
            Vec3 dir(std::cos(angle), std::sin(angle), 0.0);
            radii[i] = bvh.firstHitT(obs, dir, maxRange);
        }

        double area = 0.0;
        for (int i = 0; i < rayCount; ++i)
            area += 0.5 * radii[i] * radii[(i + 1) % rayCount] * sinDT;

        outAreas[pi] = area;
    }
}
