using System;
using DicomVR.Core.Domain.Geometry;
using DicomVR.Core.Domain.Math;
using DicomVR.Core.Domain.Rendering;
using DicomVR.Core.Tests.Support;
using NUnit.Framework;

namespace DicomVR.Core.Tests.Domain
{
    public class GeometryTests
    {
        private static readonly Triangle3d Triangle = new Triangle3d(
            new Vector3d(0, 0, 0), new Vector3d(4, 0, 0), new Vector3d(0, 4, 0));

        [Test]
        public void Ray_enters_and_leaves_the_box_at_the_expected_distances()
        {
            var box = new Aabb(new Vector3d(0, 0, 0), new Vector3d(10, 10, 10));
            Assert.That(box.Intersects(new Ray3d(new Vector3d(-5, 5, 5), Vector3d.UnitX), out var near, out var far));
            Assert.That(near, Is.EqualTo(5).Within(1e-9));
            Assert.That(far, Is.EqualTo(15).Within(1e-9));
        }

        [Test]
        public void Ray_parallel_to_the_box_and_outside_misses_it()
        {
            var box = new Aabb(new Vector3d(0, 0, 0), new Vector3d(10, 10, 10));
            Assert.That(box.Intersects(new Ray3d(new Vector3d(-5, 11, 5), Vector3d.UnitX), out _, out _), Is.False);
        }

        [Test]
        public void Moller_Trumbore_finds_the_hit_inside_the_triangle()
        {
            Assert.That(Triangle.Intersects(new Vector3d(1, 1, 5), new Vector3d(0, 0, -1), out var t));
            Assert.That(t, Is.EqualTo(5).Within(1e-9));
        }

        [Test]
        public void Moller_Trumbore_rejects_a_hit_outside_the_triangle() =>
            Assert.That(Triangle.Intersects(new Vector3d(3, 3, 5), new Vector3d(0, 0, -1), out _), Is.False);

        [Test]
        public void Segment_that_crosses_the_triangle_is_at_distance_zero() =>
            Assert.That(Triangle.DistanceToSegment(new Vector3d(1, 1, 5), new Vector3d(1, 1, -5)), Is.EqualTo(0));

        [Test]
        public void Segment_that_stops_before_the_triangle_keeps_its_distance() =>
            Assert.That(Triangle.DistanceToSegment(new Vector3d(1, 1, 5), new Vector3d(1, 1, 2)), Is.EqualTo(2).Within(1e-9));

        [Test]
        public void Distance_between_two_skew_segments() =>
            Assert.That(
                Segment3d.Distance(
                    new Vector3d(-1, 0, 0), new Vector3d(1, 0, 0), new Vector3d(0, -1, 3), new Vector3d(0, 1, 3)),
                Is.EqualTo(3).Within(1e-9));

        [Test]
        public void Plane_hides_the_side_its_normal_points_to()
        {
            var plane = new Plane3d(new Vector3d(0, 0, 2), new Vector3d(0, 0, 10));
            Assert.That(plane.SignedDistance(new Vector3d(5, 5, 13)), Is.EqualTo(3).Within(1e-9));
            Assert.That(plane.Hides(new Vector3d(0, 0, 11)));
            Assert.That(plane.Hides(new Vector3d(0, 0, 9)), Is.False);
        }

        [Test]
        public void HU08_the_ray_selects_the_first_visible_voxel()
        {
            var ray = new Ray3d(new Vector3d(-50, 20, 20), Vector3d.UnitX);
            Assert.That(VolumePicker.TryPick(TestVolumes.Ball(10), ray, hu => hu > 0, null, out var p));
            Assert.That(p.ApproximatelyEquals(new Vector3d(10, 20, 20), 1.0), p.ToString());
        }

        [Test]
        public void HU08_a_ray_that_misses_the_volume_selects_nothing()
        {
            var ray = new Ray3d(new Vector3d(-50, 200, 20), Vector3d.UnitX);
            Assert.That(VolumePicker.TryPick(TestVolumes.Ball(10), ray, hu => hu > 0, null, out _), Is.False);
        }

        [Test]
        public void HU06_the_ray_ignores_the_side_hidden_by_the_cutting_plane()
        {
            var ray = new Ray3d(new Vector3d(-50, 20, 20), Vector3d.UnitX);
            var cut = new Plane3d(new Vector3d(-1, 0, 0), new Vector3d(20, 0, 0));
            Assert.That(VolumePicker.TryPick(TestVolumes.Ball(10), ray, hu => hu > 0, cut, out var p));
            Assert.That(p.X, Is.EqualTo(20).Within(0.6));
        }
    }
}
