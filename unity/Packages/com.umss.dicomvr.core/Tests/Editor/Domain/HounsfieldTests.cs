using DicomVR.Core.Domain.Imaging;
using DicomVR.Core.Domain.Math;
using DicomVR.Core.Domain.Volume;
using NUnit.Framework;

namespace DicomVR.Core.Tests.Domain
{
    /// <summary>Topic 3.1: the study is a tensor V[k][i][j] in Hounsfield units.</summary>
    public class HounsfieldTests
    {
        [TestCase(0, 1.0, -1024.0, -1024)]   // air
        [TestCase(1024, 1.0, -1024.0, 0)]    // water
        [TestCase(2000, 1.0, -1024.0, 976)]
        [TestCase(100, 2.0, -1000.0, -800)]
        public void Rescale_ConvertsStoredValuesToHounsfield(int stored, double slope, double intercept, int expected)
        {
            Assert.That(new RescaleFunction(slope, intercept).ToHounsfield(stored), Is.EqualTo(expected));
        }

        [Test]
        public void Rescale_ClampsToTheRepresentableHounsfieldRange()
        {
            var rescale = new RescaleFunction(10, 0);

            Assert.That(rescale.ToHounsfield(10000), Is.EqualTo(HounsfieldVolume.MaxHounsfield));
            Assert.That(rescale.ToHounsfield(-10000), Is.EqualTo(HounsfieldVolume.MinHounsfield));
        }

        [TestCase(40, 400, -160, 0)]     // lower edge of soft-tissue window
        [TestCase(40, 400, 240, 255)]    // upper edge
        [TestCase(40, 400, 40, 128)]     // centre
        [TestCase(40, 400, -1000, 0)]
        [TestCase(40, 400, 3000, 255)]
        public void Window_MapsHounsfieldToGrey(double level, double width, double hu, int expectedGrey)
        {
            Assert.That(new WindowLevel(level, width).ToGrey(hu), Is.EqualTo(expectedGrey));
        }

        [Test]
        public void Volume_IndexesVoxelsAsSliceRowColumn()
        {
            var geometry = new VolumeGeometry(3, 2, 2, Vector3d.Zero, Vector3d.UnitX, Vector3d.UnitY, 1, 1, 1);
            var data = new short[12];
            for (short n = 0; n < data.Length; n++)
            {
                data[n] = n;
            }

            var volume = new HounsfieldVolume(geometry, data);

            // index = k*H*W + i*W + j
            Assert.That(volume[row: 1, column: 2, slice: 1], Is.EqualTo(1 * 6 + 1 * 3 + 2));
            Assert.That(volume.MinValue, Is.EqualTo(0));
            Assert.That(volume.MaxValue, Is.EqualTo(11));
        }

        [Test]
        public void Volume_RejectsDataThatDoesNotMatchTheGeometry()
        {
            var geometry = new VolumeGeometry(3, 2, 2, Vector3d.Zero, Vector3d.UnitX, Vector3d.UnitY, 1, 1, 1);

            Assert.Throws<System.ArgumentException>(() => new HounsfieldVolume(geometry, new short[5]));
        }

        [Test]
        public void Volume_CountsVoxelsInsideAThreshold_AndComputesTheirVolumeInMm3()
        {
            var geometry = new VolumeGeometry(2, 2, 1, Vector3d.Zero, Vector3d.UnitX, Vector3d.UnitY, 2, 2, 5);
            var volume = new HounsfieldVolume(geometry, new short[] { -1000, 80, 100, 700 });

            Assert.That(volume.CountInRange(75, 125), Is.EqualTo(2));
            Assert.That(volume.VolumeInRangeMm3(75, 125), Is.EqualTo(2 * 2 * 2 * 5).Within(1e-9));
        }
    }
}
