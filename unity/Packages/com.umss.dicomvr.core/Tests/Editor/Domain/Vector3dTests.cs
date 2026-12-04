using DicomVR.Core.Domain.Math;
using NUnit.Framework;

namespace DicomVR.Core.Tests.Domain
{
    /// <summary>Topic 3.3: vectors.</summary>
    public class Vector3dTests
    {
        [Test]
        public void Cross_OfXAndY_IsZ()
        {
            Assert.That(Vector3d.Cross(Vector3d.UnitX, Vector3d.UnitY), Is.EqualTo(Vector3d.UnitZ));
        }

        [Test]
        public void Distance_UsesEuclideanNorm()
        {
            Assert.That(Vector3d.Distance(new Vector3d(0, 0, 0), new Vector3d(3, 4, 12)), Is.EqualTo(13).Within(1e-12));
        }

        [Test]
        public void Normalized_HasUnitLength()
        {
            Assert.That(new Vector3d(3, 4, 0).Normalized().Length, Is.EqualTo(1).Within(1e-12));
        }

        [Test]
        public void Normalized_OfZeroVector_Throws()
        {
            Assert.Throws<System.InvalidOperationException>(() => Vector3d.Zero.Normalized());
        }
    }
}
