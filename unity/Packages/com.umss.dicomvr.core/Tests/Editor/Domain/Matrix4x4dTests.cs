using DicomVR.Core.Domain.Math;
using NUnit.Framework;

namespace DicomVR.Core.Tests.Domain
{
    /// <summary>Topics 3.4 and 3.5: linear transforms and homogeneous coordinates.</summary>
    public class Matrix4x4dTests
    {
        private const double Tolerance = 1e-9;

        [Test]
        public void Translation_IsExpressedAsAMultiplication_InHomogeneousCoordinates()
        {
            var t = Matrix4x4d.FromColumns(Vector3d.UnitX, Vector3d.UnitY, Vector3d.UnitZ, new Vector3d(10, -5, 2));

            var moved = t.TransformPoint(new Vector3d(1, 1, 1));

            Assert.That(moved.ApproximatelyEquals(new Vector3d(11, -4, 3), Tolerance), Is.True, moved.ToString());
        }

        [Test]
        public void Directions_IgnoreTranslation()
        {
            var t = Matrix4x4d.FromColumns(Vector3d.UnitX, Vector3d.UnitY, Vector3d.UnitZ, new Vector3d(10, -5, 2));

            Assert.That(t.TransformDirection(Vector3d.UnitX), Is.EqualTo(Vector3d.UnitX));
        }

        [Test]
        public void Composition_IsNotCommutative()
        {
            var scale = Matrix4x4d.FromRowMajor(2, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1);
            var rotateZ90 = Matrix4x4d.FromRowMajor(0, -1, 0, 0, 1, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1);
            var p = new Vector3d(1, 0, 0);

            var rs = (rotateZ90 * scale).TransformPoint(p);
            var sr = (scale * rotateZ90).TransformPoint(p);

            Assert.That(rs.ApproximatelyEquals(new Vector3d(0, 2, 0), Tolerance), Is.True, rs.ToString());
            Assert.That(sr.ApproximatelyEquals(new Vector3d(0, 1, 0), Tolerance), Is.True, sr.ToString());
        }

        [Test]
        public void Inverse_TimesMatrix_IsIdentity()
        {
            var m = Matrix4x4d.FromRowMajor(
                2.5, 0, 0, -160,
                0, 0, 5, -160,
                0, 2.5, 0, -160,
                0, 0, 0, 1);

            Assert.That((m * m.Inverse()).ApproximatelyEquals(Matrix4x4d.Identity, Tolerance), Is.True);
        }

        [Test]
        public void Inverse_OfSingularMatrix_Throws()
        {
            var singular = Matrix4x4d.FromRowMajor(1, 2, 3, 0, 2, 4, 6, 0, 0, 0, 1, 0, 0, 0, 0, 1);

            Assert.Throws<System.InvalidOperationException>(() => singular.Inverse());
        }

        [Test]
        public void FromRowMajor_RejectsWrongSize()
        {
            Assert.Throws<System.ArgumentException>(() => Matrix4x4d.FromRowMajor(1, 2, 3));
        }
    }
}
