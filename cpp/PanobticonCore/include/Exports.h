#pragma once
#ifdef _WIN32
  #define PANO_API extern "C" __declspec(dllexport)
#else
  #define PANO_API extern "C" __attribute__((visibility("default")))
#endif

// ── Ping ─────────────────────────────────────────────────────────────────────
// Returns 42 — used for DLL load sanity check.
PANO_API int PanobticonPing();

// ── Voxel field ───────────────────────────────────────────────────────────────
// observers    : flat [x0,y0,z0,dx0,dy0,dz0, x1,y1,z1,dx1,dy1,dz1, ...], length = nObs*6
//               (dx,dy,dz) = viewing direction; (0,0,0) = omnidirectional (FOV ignored)
// obstacleTris : flat [v0x,v0y,v0z, v1x,v1y,v1z, v2x,v2y,v2z, ...], length = nTri*9
// fovDeg       : full cone angle in degrees; 360 = omnidirectional
// outField     : caller-allocated [nx*ny*nz], receives visibility [0,1] per voxel
PANO_API void ComputeVisibilityField(
    const double* observers, int nObs,
    const double* obstacleTris, int nTri,
    double originX, double originY, double originZ,
    double cellSize, int nx, int ny, int nz,
    double maxRange, double fovDeg,
    double* outField);

// ── Temporal overlay ──────────────────────────────────────────────────────────
// observerSeq : flat [nSteps * nObs * 6]  — [x,y,z,dx,dy,dz] per observer per step
// mode        : 0=Union(max_t), 1=Intersect(min_t), 2=Sum, 3=Product(Π(1+v)-1)
// outField    : [nx*ny*nz] accumulated result, caller-allocated
// outBlind    : [nx*ny*nz] longest consecutive blind streak (steps), caller-allocated
PANO_API void ComputeTemporalField(
    const double* observerSeq, int nSteps, int nObs,
    const double* obstacleTris, int nTri,
    double originX, double originY, double originZ,
    double cellSize, int nx, int ny, int nz,
    double maxRange, double fovDeg,
    int mode,
    double* outField,
    double* outBlind);

// ── Ray tracing (Line mode) ───────────────────────────────────────────────────
// Shoots nDirs rays from a single observer in the given directions.
// dirs       : flat [nDirs*3] — direction vectors (unit length from FibonacciSphere)
// maxRange   : maximum ray travel distance
// outHitPts  : flat [nDirs*3] — world-space hit point, or obs+dir*maxRange if open
PANO_API void TraceRays(
    double obsX, double obsY, double obsZ,
    const double* dirs, int nDirs,
    const double* obstacleTris, int nTri,
    double maxRange,
    double* outHitPts);

// ── 2D Isovist boundary (Surface mode) ───────────────────────────────────────
// Casts rayCount horizontal (XY-plane) rays from the observer.
// outBoundaryPts : flat [rayCount*3] — boundary polygon vertices
PANO_API void ComputeIsovist2D(
    double obsX, double obsY, double obsZ,
    int rayCount,
    const double* obstacleTris, int nTri,
    double maxRange,
    double* outBoundaryPts);

// ── Batch isovist areas (FieldValidation) ────────────────────────────────────
// For each of the nPoints voxel centres, computes the 2D isovist area (m²)
// via rayCount horizontal sector rays.  BVH built once, OpenMP over points.
// points   : flat [nPoints*3]
// outAreas : flat [nPoints] — isovist area in m² per point
PANO_API void ComputeIsovistAreas(
    const double* points, int nPoints,
    int rayCount,
    const double* obstacleTris, int nTri,
    double maxRange,
    double* outAreas);
