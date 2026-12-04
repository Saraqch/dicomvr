using DicomVR.Core.Domain.Math;
using DicomVR.Core.Domain.Volume;
using NUnit.Framework;

namespace DicomVR.Core.Tests.Domain
{
    /// <summary>
    /// HU-02 (topics 3.2 and 3.5): every voxel has its position in millimetres of the patient (LPS).
    /// Expected values are computed by hand, as in the mathematical-foundations presentation.
    /// </summary>
    public class VolumeGeometryTests
    {
        private const double Tolerance = 0.01; // RNF-04: error below 0.01 mm

        private static VolumeGeometry AxialStudy() =>
            new VolumeGeometry(
                columns: 128, rows: 128, slices: 64,
                origin: new Vector3d(-160, -160, -160),
                rowDirection: Vector3d.UnitX,
                columnDirection: Vector3d.UnitY,
                columnSpacing: 2.5, rowSpacing: 2.5, sliceSpacing: 5);

        [Test]
        public void Given_AxialStudy_When_ConvertingVoxel_58_90_39_Then_PatientPointIs_65_Minus15_35()
        {
            var geometry = AxialStudy();

            var p = geometry.VoxelToPatient(new VoxelCoordinate(row: 58, column: 90, slice: 39));

            Assert.That(p.ApproximatelyEquals(new Vector3d(65, -15, 35), Tolerance), Is.True, p.ToString());
        }

        [Test]
        public void Given_AxialStudy_When_ApplyingTheInverse_Then_TheOriginalVoxelIsRecovered()
        {
            var geometry = AxialStudy();

            var voxel = geometry.PatientToVoxel(new Vector3d(65, -15, 35));

            Assert.That(voxel.Row, Is.EqualTo(58).Within(Tolerance));
            Assert.That(voxel.Column, Is.EqualTo(90).Within(Tolerance));
            Assert.That(voxel.Slice, Is.EqualTo(39).Within(Tolerance));
        }

        [Test]
        public void Given_ObliqueOrientation_When_Converting_Then_RowAndColumnDirectionsAreUsed()
        {
            // Image rows run along patient Y and columns along patient -X (rotated 90 degrees in the axial plane).
            var geometry = new VolumeGeometry(
                columns: 10, rows: 10, slices: 10,
                origin: new Vector3d(0, 0, 0),
                rowDirection: Vector3d.UnitY,
                columnDirection: -Vector3d.UnitX,
                columnSpacing: 1, rowSpacing: 2, sliceSpacing: 3);

            var p = geometry.VoxelToPatient(new VoxelCoordinate(row: 1, column: 1, slice: 1));

            // x = -1 * row * rowSpacing, y = column * columnSpacing, z = slice * sliceSpacing (normal = row x column = +Z)
            Assert.That(p.ApproximatelyEquals(new Vector3d(-2, 1, 3), Tolerance), Is.True, p.ToString());
        }

        [Test]
        public void SliceNormal_IsTheCrossProductOfRowAndColumnDirections()
        {
            Assert.That(AxialStudy().SliceNormal, Is.EqualTo(Vector3d.UnitZ));
        }

        [Test]
        public void Contains_IsAPointInBoxTest_OnVoxelIndices()
        {
            var geometry = AxialStudy();

            Assert.That(geometry.Contains(new VoxelCoordinate(0, 0, 0)), Is.True);
            Assert.That(geometry.Contains(new VoxelCoordinate(127, 127, 63)), Is.True);
            Assert.That(geometry.Contains(new VoxelCoordinate(128, 0, 0)), Is.False);
            Assert.That(geometry.Contains(new VoxelCoordinate(0, -0.6, 0)), Is.False);
        }

        [Test]
        public void PhysicalSize_IsVoxelCountTimesSpacing()
        {
            var size = AxialStudy().PhysicalSizeMm;

            Assert.That(size.ApproximatelyEquals(new Vector3d(320, 320, 320), Tolerance), Is.True, size.ToString());
        }

        [Test]
        public void Constructor_RejectsNonPerpendicularDirections()
        {
            Assert.Throws<System.ArgumentException>(() => new VolumeGeometry(
                1, 1, 1, Vector3d.Zero, Vector3d.UnitX, new Vector3d(1, 1, 0).Normalized(), 1, 1, 1));
        }

        [Test]
        public void Constructor_RejectsNonPositiveSpacing()
        {
            Assert.Throws<System.ArgumentException>(() => new VolumeGeometry(
                1, 1, 1, Vector3d.Zero, Vector3d.UnitX, Vector3d.UnitY, 0, 1, 1));
        }
    }
}
