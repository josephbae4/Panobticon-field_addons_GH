using System;
using Rhino.Geometry;

namespace Panobticon.Core
{
    /// <summary>
    /// 3D voxel-grid visibility field: each cell stores the fraction of observers
    /// that can see that cell [0,1].  Flat row-major layout: Index = (z*NY + y)*NX + x.
    /// </summary>
    public class BR_VisibilityField
    {
        public Point3d Origin;
        public double CellSize;
        public int NX, NY, NZ;
        public double[] Field;       // length NX*NY*NZ
        public double MaxValue = 0;
        public double MinValue = 1;

        public BR_VisibilityField() { }

        public BR_VisibilityField(Point3d origin, double cellSize, int nx, int ny, int nz)
        {
            Origin   = origin;
            CellSize = cellSize;
            NX = nx; NY = ny; NZ = nz;
            Field = new double[nx * ny * nz];
        }

        public int Index(int x, int y, int z) => (z * NY + y) * NX + x;

        public Point3d VoxelCenter(int x, int y, int z) => new Point3d(
            Origin.X + (x + 0.5) * CellSize,
            Origin.Y + (y + 0.5) * CellSize,
            Origin.Z + (z + 0.5) * CellSize);

        public void ComputeStats()
        {
            if (Field == null || Field.Length == 0) return;
            MaxValue = double.MinValue;
            MinValue = double.MaxValue;
            foreach (var v in Field)
            {
                if (v > MaxValue) MaxValue = v;
                if (v < MinValue) MinValue = v;
            }
        }

        public override string ToString() =>
            $"VisibilityField {NX}x{NY}x{NZ} cell={CellSize:F2} max={MaxValue:F3}";
    }
}
