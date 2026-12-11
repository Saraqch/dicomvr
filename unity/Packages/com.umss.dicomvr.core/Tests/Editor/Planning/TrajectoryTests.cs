using System;
using System.Linq;
using DicomVR.Core.Application.Features.SurgicalPlan;
using DicomVR.Core.Domain.Geometry;
using DicomVR.Core.Domain.Math;
using DicomVR.Core.Domain.Planning;
using DicomVR.Core.Domain.Study;
using NUnit.Framework;

namespace DicomVR.Core.Tests.Planning
{
    public class TrajectoryTests
    {
        /// <summary>Cube of 10 mm whose nearest face to the needle is at y = 0.</summary>
        private static CriticalStructure Cube(string name = "Aorta")
        {
            var v = new Vector3d[8];
            for (var n = 0; n < 8; n++)
            {
                v[n] = new Vector3d(-5 + 10 * (n & 1), 10 * ((n >> 1) & 1), -5 + 10 * (n >> 2));
            }

            var indices = new[]
            {
                0, 2, 3, 0, 3, 1, 4, 5, 7, 4, 7, 6, 0, 1, 5, 0, 5, 4,
                2, 6, 7, 2, 7, 3, 0, 4, 6, 0, 6, 2, 1, 3, 7, 1, 7, 5,
            };
            return new CriticalStructure(name, 150, 300, new TriangleMesh(v, indices));
        }

        private static Needle At(double y) => new Needle(new Vector3d(-50, y, 0), new Vector3d(50, y, 0));

        private static TrajectoryReport Check(Needle needle) => TrajectoryVerifier.Verify(needle, new[] { Cube() });

        [Test]
        public void HU09_points_0_0_0_and_3_4_0_are_5_mm_apart() =>
            Assert.That(Vector3d.Distance(Vector3d.Zero, new Vector3d(3, 4, 0)), Is.EqualTo(5));

        [Test]
        public void HU10_the_length_goes_from_the_entry_to_the_target() =>
            Assert.That(At(0).LengthMm, Is.EqualTo(100).Within(1e-9));

        [Test]
        public void HU10_the_entry_and_the_target_must_be_different() =>
            Assert.Throws<ArgumentException>(() => new Needle(Vector3d.UnitX, Vector3d.UnitX));

        [Test]
        public void HU10_perpendicular_needles_form_90_degrees() =>
            Assert.That(
                At(0).AngleDegrees(new Needle(Vector3d.Zero, Vector3d.UnitZ)), Is.EqualTo(90).Within(1e-9));

        [Test]
        public void HU11_a_needle_closer_than_10_mm_is_unsafe()
        {
            var report = Check(At(-9.9));
            Assert.That(report.Status, Is.EqualTo(TrajectoryStatus.TooClose));
            Assert.That(report.Checks[0].DistanceMm, Is.EqualTo(9.9).Within(1e-9));
        }

        [Test]
        public void HU11_a_needle_at_exactly_10_mm_is_safe() => Assert.That(Check(At(-10)).IsSafe);

        [Test]
        public void HU11_a_needle_that_crosses_the_structure_is_detected() =>
            Assert.That(Check(At(5)).Status, Is.EqualTo(TrajectoryStatus.Crosses));

        [Test]
        public void HU11_a_needle_inside_the_structure_also_crosses_it() =>
            Assert.That(
                Check(new Needle(new Vector3d(0, 4.1, 0.2), new Vector3d(0.3, 6, 0.1))).Status,
                Is.EqualTo(TrajectoryStatus.Crosses));

        [Test]
        public void HU11_without_structures_the_needle_is_not_verified()
        {
            var report = TrajectoryVerifier.Verify(At(0), new CriticalStructure[0]);
            Assert.That(report.Status, Is.EqualTo(TrajectoryStatus.NotVerified));
            Assert.That(report.IsSafe, Is.False);
        }

        [Test]
        public void HU11_changing_the_entry_changes_the_result()
        {
            var target = new Vector3d(50, -30, 0);
            Assert.That(Check(new Needle(new Vector3d(-50, 30, 0), target)).IsSafe, Is.False);
            Assert.That(Check(new Needle(new Vector3d(-50, -30, 0), target)).IsSafe);
        }

        [Test]
        public void HU13_the_plan_has_the_needle_and_its_verification()
        {
            var plan = CreatePlan();
            var t = plan.trayectorias.Single();
            Assert.That(t.entrada_mm.ToVector(), Is.EqualTo(new Vector3d(-50, -9.9, 0)));
            Assert.That(t.longitud_mm, Is.EqualTo(100));
            Assert.That(t.es_segura, Is.False);
            Assert.That(plan.estructuras.Single().nombre, Is.EqualTo("Aorta"));
            Assert.That(plan.mediciones.Single().distancia_mm, Is.EqualTo(5));
        }

        [Test]
        public void HU13_the_plan_identifies_the_study_with_its_pseudonym() =>
            Assert.That(CreatePlan().estudio.codigo_estudio_anonimo, Is.EqualTo("EST-1"));

        private static SurgicalPlanDocument CreatePlan()
        {
            var needle = At(-9.9);
            var study = new SeriesMetadata("EST-1", "CT", "Torax", 2026, 4, 4, 4, new Vector3d(1, 1, 1), 0, 1);
            return SurgicalPlanDocument.Create(
                "Plan", new DateTime(2026, 12, 11, 0, 0, 0, DateTimeKind.Utc), study, 10,
                needle, Check(needle), (Vector3d.Zero, new Vector3d(3, 4, 0)));
        }
    }
}
