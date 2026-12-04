using DicomVR.Core.Domain.Imaging;
using DicomVR.Core.Domain.Math;
using DicomVR.Core.Domain.Volume;
using DicomVR.Unity.Rendering;
using NUnit.Framework;

namespace DicomVR.Unity.Tests
{
    public class VolumeTextureEncodingTests
    {
        [TestCase((short)-1024)]
        [TestCase((short)0)]
        [TestCase((short)40)]
        [TestCase((short)3071)]
        public void EncodedHounsfield_IsRecoveredByTheShaderFormula(short hu)
        {
            var normalized = VolumeTextureFactory.Encode(hu) / 65535f;

            Assert.That(VolumeTextureFactory.Decode(normalized), Is.EqualTo(hu).Within(0.5f));
        }

        [Test]
        public void ValuesOutsideTheCtRange_AreClamped()
        {
            Assert.That(VolumeTextureFactory.Encode(-3000), Is.EqualTo(0));
            Assert.That(VolumeTextureFactory.Encode(short.MaxValue), Is.EqualTo(4095 * 16));
        }

        [Test]
        public void AxialImage_PutsRowZeroAtTheTopOfTheTexture()
        {
            var geometry = new VolumeGeometry(2, 2, 1, Vector3d.Zero, Vector3d.UnitX, Vector3d.UnitY, 1, 1, 1);
            var volume = new HounsfieldVolume(geometry, new short[] { 3000, 3000, -1000, -1000 });

            var pixels = SliceImageFactory.AxialPixels(volume, 0, WindowLevel.SoftTissue);

            Assert.That(pixels[0].r, Is.EqualTo(0));     // bottom texture line = last image row (air)
            Assert.That(pixels[2].r, Is.EqualTo(255));   // top texture line = first image row (bone)
        }
    }
}
