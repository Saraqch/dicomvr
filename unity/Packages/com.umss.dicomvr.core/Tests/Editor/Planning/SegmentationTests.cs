using System;
using System.Collections.Generic;
using DicomVR.Core.Application.Common;
using DicomVR.Core.Application.Features.SegmentStructure;
using DicomVR.Core.Domain.Segmentation;
using DicomVR.Core.Domain.Volume;
using DicomVR.Core.Tests.Support;
using NUnit.Framework;

namespace DicomVR.Core.Tests.Planning
{
    public class SegmentationTests
    {
        private static HounsfieldVolume TwoCubes() => TestVolumes.Create(30, 12, 12, (i, j, k) =>
        {
            var inside = i >= 2 && i < 8 && k >= 2 && k < 8;
            return inside && ((j >= 2 && j < 12) || (j >= 20 && j < 24)) ? 200 : 0;
        });

        [Test]
        public void HU21_the_threshold_selects_the_voxels_in_the_range() =>
            Assert.That(VoxelMask.Threshold(TwoCubes(), 150, 300).Count, Is.EqualTo(6 * 6 * 14));

        [Test]
        public void HU21_the_largest_region_is_kept() =>
            Assert.That(VoxelMask.Threshold(TwoCubes(), 150, 300).LargestRegion().Count, Is.EqualTo(6 * 6 * 10));

        [Test]
        public void HU21_the_seed_chooses_the_region() =>
            Assert.That(
                VoxelMask.Threshold(TwoCubes(), 150, 300).ConnectedTo(new VoxelCoordinate(4, 21, 4)).Count,
                Is.EqualTo(6 * 6 * 4));

        [Test]
        public void HU21_the_mesh_is_closed_and_looks_outwards()
        {
            var volume = TestVolumes.Ball(10);
            var mesh = MarchingCubes.Extract(volume, VoxelMask.Threshold(volume, 100, 500), 100, 500);
            var edges = new Dictionary<(int, int), int>();
            for (var n = 0; n < mesh.Indices.Length; n += 3)
            {
                for (var c = 0; c < 3; c++)
                {
                    var edge = (mesh.Indices[n + c], mesh.Indices[n + (c + 1) % 3]);
                    edges[edge] = edges.TryGetValue(edge, out var count) ? count + 1 : 1;
                }
            }

            foreach (var e in edges)
            {
                Assert.That(e.Value, Is.EqualTo(1), "each directed edge appears once");
                Assert.That(edges.ContainsKey((e.Key.Item2, e.Key.Item1)), "and its opposite exists");
            }

            Assert.That(mesh.SignedVolume(), Is.EqualTo(4.0 / 3.0 * Math.PI * 1000).Within(12).Percent);
        }

        [Test]
        public void HU21_every_random_mask_gives_a_closed_mesh()
        {
            var random = new Random(7);
            var volume = TestVolumes.Create(12, 12, 12, (i, j, k) => random.Next(2) * 200);
            var mesh = MarchingCubes.Extract(volume, VoxelMask.Threshold(volume, 150, 300), 150, 300);
            var balance = new Dictionary<(int, int), int>();
            for (var n = 0; n < mesh.Indices.Length; n += 3)
            {
                for (var c = 0; c < 3; c++)
                {
                    int a = mesh.Indices[n + c], b = mesh.Indices[n + (c + 1) % 3];
                    var key = a < b ? (a, b) : (b, a);
                    balance[key] = (balance.TryGetValue(key, out var v) ? v : 0) + (a < b ? 1 : -1);
                }
            }

            Assert.That(balance.Values, Is.All.EqualTo(0));
        }

        [Test]
        public void HU21_the_smoothed_mesh_keeps_its_volume()
        {
            var structure = new SegmentStructureHandler().Handle(TestVolumes.Ball(12), "Tumor", 100, 500, null);
            Assert.That(structure.Mesh.SignedVolume(), Is.EqualTo(4.0 / 3.0 * Math.PI * 1728).Within(12).Percent);
            Assert.That(structure.Name, Is.EqualTo("Tumor"));
        }

        [Test]
        public void HU21_an_empty_threshold_does_not_create_the_structure() =>
            Assert.Throws<InvalidStudyException>(
                () => new SegmentStructureHandler().Handle(TestVolumes.Ball(10), "Nada", 900, 1000, null));
    }
}
