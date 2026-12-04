using System;
using DicomVR.Core.Domain.Math;

namespace DicomVR.Core.Domain.Volume
{
    /// <summary>
    /// Places the voxel grid in the patient coordinate system (DICOM LPS, millimetres). Topics 3.2 and 3.5.
    /// <para>
    /// p = O + j·Δx·r + i·Δy·c + k·Δz·n, where r and c come from ImageOrientationPatient,
    /// n = r × c, O is ImagePositionPatient of the first slice and Δ is the voxel size.
    /// </para>
    /// </summary>
    public sealed class VolumeGeometry
    {
        private const double DirectionTolerance = 1e-4;

        public VolumeGeometry(
            int columns, int rows, int slices,
            Vector3d origin, Vector3d rowDirection, Vector3d columnDirection,
            double columnSpacing, double rowSpacing, double sliceSpacing)
        {
            if (columns <= 0 || rows <= 0 || slices <= 0)
            {
                throw new ArgumentException("Volume dimensions must be positive.");
            }

            if (!(columnSpacing > 0) || !(rowSpacing > 0) || !(sliceSpacing > 0))
            {
                throw new ArgumentException("Voxel spacing must be positive millimetres.");
            }

            if (System.Math.Abs(rowDirection.Length - 1) > DirectionTolerance ||
                System.Math.Abs(columnDirection.Length - 1) > DirectionTolerance)
            {
                throw new ArgumentException("Row and column directions must be unit vectors.");
            }

            if (System.Math.Abs(Vector3d.Dot(rowDirection, columnDirection)) > DirectionTolerance)
            {
                throw new ArgumentException("Row and column directions must be perpendicular.");
            }

            Columns = columns;
            Rows = rows;
            Slices = slices;
            Origin = origin;
            RowDirection = rowDirection;
            ColumnDirection = columnDirection;
            SliceNormal = Vector3d.Cross(rowDirection, columnDirection);
            ColumnSpacing = columnSpacing;
            RowSpacing = rowSpacing;
            SliceSpacing = sliceSpacing;

            VoxelToPatientMatrix = Matrix4x4d.FromColumns(
                RowDirection * columnSpacing,
                ColumnDirection * rowSpacing,
                SliceNormal * sliceSpacing,
                origin);
            PatientToVoxelMatrix = VoxelToPatientMatrix.Inverse();
        }

        /// <summary>Width W: number of columns (index j).</summary>
        public int Columns { get; }

        /// <summary>Height H: number of rows (index i).</summary>
        public int Rows { get; }

        /// <summary>Depth D: number of slices (index k).</summary>
        public int Slices { get; }

        public Vector3d Origin { get; }

        /// <summary>Direction in which the column index j grows (first triplet of ImageOrientationPatient).</summary>
        public Vector3d RowDirection { get; }

        /// <summary>Direction in which the row index i grows (second triplet of ImageOrientationPatient).</summary>
        public Vector3d ColumnDirection { get; }

        public Vector3d SliceNormal { get; }

        /// <summary>Δx: distance between adjacent columns (PixelSpacing[1]).</summary>
        public double ColumnSpacing { get; }

        /// <summary>Δy: distance between adjacent rows (PixelSpacing[0]).</summary>
        public double RowSpacing { get; }

        /// <summary>Δz: distance between slice centres along the normal.</summary>
        public double SliceSpacing { get; }

        /// <summary>Homogeneous matrix applied to (j, i, k, 1).</summary>
        public Matrix4x4d VoxelToPatientMatrix { get; }

        public Matrix4x4d PatientToVoxelMatrix { get; }

        public long VoxelCount => (long)Columns * Rows * Slices;

        public Vector3d PhysicalSizeMm => new Vector3d(Columns * ColumnSpacing, Rows * RowSpacing, Slices * SliceSpacing);

        public Vector3d VoxelToPatient(VoxelCoordinate voxel) =>
            VoxelToPatientMatrix.TransformPoint(new Vector3d(voxel.Column, voxel.Row, voxel.Slice));

        public VoxelCoordinate PatientToVoxel(Vector3d patientPointMm)
        {
            var v = PatientToVoxelMatrix.TransformPoint(patientPointMm);
            return new VoxelCoordinate(row: v.Y, column: v.X, slice: v.Z);
        }

        /// <summary>Point-in-box test (topic 3.11): is the coordinate inside the volume's voxels?</summary>
        public bool Contains(VoxelCoordinate voxel) =>
            Inside(voxel.Column, Columns) && Inside(voxel.Row, Rows) && Inside(voxel.Slice, Slices);

        public bool Contains(Vector3d patientPointMm) => Contains(PatientToVoxel(patientPointMm));

        private static bool Inside(double index, int count) => index >= -0.5 && index < count - 0.5;
    }
}
