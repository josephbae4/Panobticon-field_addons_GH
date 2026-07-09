#pragma once
#ifdef _WIN32
  #define PANO_API extern "C" __declspec(dllexport)
#else
  #define PANO_API extern "C" __attribute__((visibility("default")))
#endif

// Compute a 3D visibility field.
// observers : flat array [x0,y0,z0, x1,y1,z1, ...], length = nObs*3
// obstacleTris : flat array [v0x,v0y,v0z, v1x,v1y,v1z, v2x,v2y,v2z, ...], length = nTri*9
// grid defined by (originX/Y/Z, cellSize, nx, ny, nz)
// outField : caller-allocated, length = nx*ny*nz, receives visibility [0,1] per voxel
PANO_API void ComputeVisibilityField(
    const double* observers, int nObs,
    const double* obstacleTris, int nTri,
    double originX, double originY, double originZ,
    double cellSize, int nx, int ny, int nz,
    double maxRange, double fovDeg,
    double* outField);

// Ping: returns 42 — used for DLL load sanity check
PANO_API int PanobticonPing();
