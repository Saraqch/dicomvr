using System.Linq;
using DicomVR.Core.Domain.Rendering;
using DicomVR.Core.Tests.Support;
using NUnit.Framework;

namespace DicomVR.Core.Tests.Domain
{
    public class RenderingTests
    {
        private static TransferFunction Ramp() => new TransferFunction(
            new TransferPoint(-1000, 0, 0, 0, 0),
            new TransferPoint(0, 0, 0, 0, 0),
            new TransferPoint(100, 1, 1, 1, 1),
            new TransferPoint(1000, 1, 1, 1, 1));

        [Test]
        public void HU14_the_opacity_is_interpolated_between_points() =>
            Assert.That(Ramp().Sample(50).Opacity, Is.EqualTo(0.5).Within(1e-9));

        [Test]
        public void HU14_a_point_cannot_cross_its_neighbour()
        {
            var f = Ramp();
            f.MovePoint(1, 500, 0.2);
            Assert.That(f.Points[1].Hounsfield, Is.EqualTo(100 - TransferFunction.MinimumGap));
            Assert.That(f.Points[1].Opacity, Is.EqualTo(0.2));
        }

        [Test]
        public void HU14_the_end_points_keep_their_HU_value()
        {
            var f = Ramp();
            f.MovePoint(0, 300, 2);
            Assert.That(f.Points[0].Hounsfield, Is.EqualTo(-1000));
            Assert.That(f.Points[0].Opacity, Is.EqualTo(1));
        }

        [Test]
        public void HU14_choosing_a_preset_restores_its_values()
        {
            TransferFunction.Bone().MovePoint(2, 200, 1);
            Assert.That(TransferFunction.Bone().Points[2].Hounsfield, Is.EqualTo(260));
        }

        [Test]
        public void HU05_bone_and_soft_tissue_have_different_opacity()
        {
            var f = TransferFunction.Bone();
            Assert.That(f.Sample(700).Opacity, Is.GreaterThan(0.7));
            Assert.That(f.Sample(40).Opacity, Is.EqualTo(0));
        }

        [Test]
        public void HU05_the_octree_root_covers_the_whole_volume()
        {
            var tree = new MinMaxOctree(TestVolumes.Ball(6));
            Assert.That((tree.RootMinimum, tree.RootMaximum), Is.EqualTo(((short)-1000, (short)300)));
            Assert.That((tree.LeavesX, tree.LeavesY, tree.LeavesZ), Is.EqualTo((5, 5, 5)));
        }

        [Test]
        public void HU05_the_octree_skips_only_the_empty_blocks()
        {
            var volume = TestVolumes.Create(16, 16, 16, (i, j, k) => i == 12 && j == 3 && k == 4 ? 300 : -1000);
            var visible = new MinMaxOctree(volume).VisibleLeaves(Ramp());
            Assert.That(visible.Count(v => v == 255), Is.EqualTo(1));
            Assert.That(visible[2], Is.EqualTo(255)); // block x = 0, y = 1, z = 0
        }
    }
}
