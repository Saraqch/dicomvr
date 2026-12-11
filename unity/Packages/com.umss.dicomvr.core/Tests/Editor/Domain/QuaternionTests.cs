using System;
using DicomVR.Core.Domain.Math;
using NUnit.Framework;

namespace DicomVR.Core.Tests.Domain
{
    public class QuaternionTests
    {
        private const double Tolerance = 1e-9;

        [Test]
        public void Quarter_turn_around_Z_takes_X_to_Y()
        {
            var q = Quaterniond.FromAxisAngle(Vector3d.UnitZ, Math.PI / 2);
            Assert.That(q.Rotate(Vector3d.UnitX).ApproximatelyEquals(Vector3d.UnitY, Tolerance));
        }

        [Test]
        public void Slerp_halfway_of_a_quarter_turn_is_45_degrees()
        {
            var half = Quaterniond.Slerp(
                Quaterniond.Identity, Quaterniond.FromAxisAngle(Vector3d.UnitY, Math.PI / 2), 0.5);
            var expected = Quaterniond.FromAxisAngle(Vector3d.UnitY, Math.PI / 4);
            Assert.That(Quaterniond.Dot(half, expected), Is.EqualTo(1).Within(Tolerance));
        }

        [Test]
        public void Slerp_takes_the_shortest_arc()
        {
            var q = Quaterniond.FromAxisAngle(Vector3d.UnitX, 0.2);
            var opposite = new Quaterniond(-q.W, -q.X, -q.Y, -q.Z);
            var half = Quaterniond.Slerp(Quaterniond.Identity, opposite, 0.5);
            Assert.That(half.W, Is.EqualTo(Math.Cos(0.05)).Within(Tolerance));
        }

        [Test]
        public void Pitch_of_90_degrees_keeps_the_three_axes_perpendicular()
        {
            var q = Quaterniond.FromAxisAngle(Vector3d.UnitX, Math.PI / 2) * Quaterniond.FromAxisAngle(Vector3d.UnitY, 0.7);
            var x = q.Rotate(Vector3d.UnitX);
            var y = q.Rotate(Vector3d.UnitY);
            var z = q.Rotate(Vector3d.UnitZ);
            Assert.That(Vector3d.Cross(x, y).ApproximatelyEquals(z, Tolerance));
        }
    }
}
