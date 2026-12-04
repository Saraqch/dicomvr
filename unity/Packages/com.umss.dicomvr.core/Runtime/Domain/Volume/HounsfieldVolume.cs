using System;

namespace DicomVR.Core.Domain.Volume
{
    /// <summary>
    /// CT volume as a tensor V ∈ ℝ^(D×H×W) of Hounsfield units, stored as 16-bit integers (topic 3.1).
    /// Linear index = k·H·W + i·W + j.
    /// </summary>
    public sealed class HounsfieldVolume
    {
        public const short MinHounsfield = -1024;
        public const short MaxHounsfield = 3071;

        private readonly short[] _voxels;

        public HounsfieldVolume(VolumeGeometry geometry, short[] voxels)
        {
            Geometry = geometry ?? throw new ArgumentNullException(nameof(geometry));
            if (voxels == null || voxels.LongLength != geometry.VoxelCount)
            {
                throw new ArgumentException("Voxel data length does not match the volume geometry.", nameof(voxels));
            }

            _voxels = voxels;
            short min = short.MaxValue;
            short max = short.MinValue;
            foreach (var v in voxels)
            {
                if (v < min)
                {
                    min = v;
                }

                if (v > max)
                {
                    max = v;
                }
            }

            MinValue = min;
            MaxValue = max;
        }

        public VolumeGeometry Geometry { get; }

        public short MinValue { get; }

        public short MaxValue { get; }

        public short this[int row, int column, int slice] => _voxels[IndexOf(row, column, slice)];

        /// <summary>Read-only view of the raw tensor, for uploading to a 3D texture.</summary>
        public ReadOnlySpan<short> Voxels => _voxels;

        public int IndexOf(int row, int column, int slice)
        {
            if ((uint)row >= (uint)Geometry.Rows || (uint)column >= (uint)Geometry.Columns ||
                (uint)slice >= (uint)Geometry.Slices)
            {
                throw new ArgumentOutOfRangeException(nameof(row), "Voxel index outside the volume.");
            }

            return (slice * Geometry.Rows + row) * Geometry.Columns + column;
        }

        /// <summary>Thresholding: number of voxels with minHu ≤ HU ≤ maxHu.</summary>
        public long CountInRange(short minHu, short maxHu)
        {
            long count = 0;
            foreach (var v in _voxels)
            {
                if (v >= minHu && v <= maxHu)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>Volume of a thresholded region: voxel count × Δx·Δy·Δz.</summary>
        public double VolumeInRangeMm3(short minHu, short maxHu) =>
            CountInRange(minHu, maxHu) * Geometry.ColumnSpacing * Geometry.RowSpacing * Geometry.SliceSpacing;
    }
}
