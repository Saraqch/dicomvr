using System.Globalization;

namespace DicomVR.Core.Domain.Volume
{
    /// <summary>
    /// Position in the voxel grid: row (i), column (j) and slice (k). Values may be fractional
    /// when a patient point falls between voxel centres.
    /// </summary>
    public readonly struct VoxelCoordinate
    {
        public readonly double Row;
        public readonly double Column;
        public readonly double Slice;

        public VoxelCoordinate(double row, double column, double slice)
        {
            Row = row;
            Column = column;
            Slice = slice;
        }

        public override string ToString() =>
            string.Format(CultureInfo.InvariantCulture, "[i={0:0.###}, j={1:0.###}, k={2:0.###}]", Row, Column, Slice);
    }
}
