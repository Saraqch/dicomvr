using DicomVR.Core.Domain.Imaging;
using DicomVR.Core.Domain.Volume;
using DicomVR.Core.Tests.Support;
using NUnit.Framework;

namespace DicomVR.Core.Tests.Domain
{
    public class SliceViewTests
    {
        // HU encodes the voxel: 100·k + 10·i + j.
        private static readonly HounsfieldVolume Volume =
            TestVolumes.Create(4, 3, 5, (i, j, k) => 100 * k + 10 * i + j, 1, 1, 2.5);

        [TestCase(SliceAxis.Axial, 4, 3, 5)]
        [TestCase(SliceAxis.Coronal, 4, 5, 3)]
        [TestCase(SliceAxis.Sagittal, 3, 5, 4)]
        public void HU03_each_view_has_its_own_size(SliceAxis axis, int width, int height, int slices)
        {
            var view = new SliceView(Volume.Geometry, axis);
            Assert.That((view.Width, view.Height, view.SliceCount), Is.EqualTo((width, height, slices)));
        }

        [TestCase(SliceAxis.Axial)]
        [TestCase(SliceAxis.Coronal)]
        [TestCase(SliceAxis.Sagittal)]
        public void HU03_the_pixels_come_from_the_voxels_of_the_slice(SliceAxis axis)
        {
            var view = new SliceView(Volume.Geometry, axis);
            var pixels = new short[view.Width * view.Height];
            view.Extract(Volume, 1, pixels);
            for (var y = 0; y < view.Height; y++)
            {
                for (var x = 0; x < view.Width; x++)
                {
                    var v = view.VoxelAt(x, y, 1);
                    Assert.That(
                        pixels[y * view.Width + x],
                        Is.EqualTo(100 * v.Slice + 10 * v.Row + v.Column));
                }
            }
        }

        [TestCase(SliceAxis.Axial)]
        [TestCase(SliceAxis.Coronal)]
        [TestCase(SliceAxis.Sagittal)]
        public void HU03_the_three_views_point_to_the_same_voxel(SliceAxis axis)
        {
            var view = new SliceView(Volume.Geometry, axis);
            view.Locate(new VoxelCoordinate(2, 3, 4), out var x, out var y, out var slice);
            var v = view.VoxelAt((int)x, (int)y, slice);
            Assert.That((v.Row, v.Column, v.Slice), Is.EqualTo((2.0, 3.0, 4.0)));
        }

        [Test]
        public void HU03_the_head_is_at_the_top_of_the_coronal_view() =>
            Assert.That(new SliceView(Volume.Geometry, SliceAxis.Coronal).VoxelAt(0, 0, 0).Slice, Is.EqualTo(4));

        [Test]
        public void HU03_the_last_slice_is_the_limit()
        {
            var view = new SliceView(Volume.Geometry, SliceAxis.Axial);
            Assert.That(view.ClampSlice(99), Is.EqualTo(4));
            Assert.That(view.ClampSlice(-1), Is.EqualTo(0));
        }

        [Test]
        public void HU03_the_coronal_view_is_not_stretched() =>
            Assert.That(new SliceView(Volume.Geometry, SliceAxis.Coronal).Aspect, Is.EqualTo(5 * 2.5 / 4).Within(1e-9));
    }
}
