using System;
using System.IO;
using System.Linq;
using DicomVR.Core.Application.Common;
using DicomVR.Core.Application.Ports;
using DicomVR.Core.Dicom;
using DicomVR.Core.Domain.Math;
using DicomVR.Core.Tests.Support;
using NUnit.Framework;

namespace DicomVR.Core.Tests.Dicom
{
    /// <summary>Adapter tests: DICOM Part 10 files written by the writer are read back exactly.</summary>
    public class DicomPart10ReaderTests
    {
        private static DicomSlice Sample() =>
            InMemoryStudy.AxialSlice(z: -42.5, rows: 4, columns: 5, value: (i, j) => (ushort)(1000 + 7 * i + j));

        private static DicomSlice RoundTrip(DicomSlice slice, bool implicitVr = false, DicomPart10Writer writer = null)
        {
            writer = writer ?? new DicomPart10Writer();
            writer.ImplicitVr = implicitVr;
            return new DicomPart10Reader().Read(new MemoryStream(writer.Write(slice)));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Given_AWrittenCtSlice_When_Reading_Then_GeometryAndPixelsAreRecovered(bool implicitVr)
        {
            var original = Sample();

            var read = RoundTrip(original, implicitVr);

            Assert.That(read.Rows, Is.EqualTo(4));
            Assert.That(read.Columns, Is.EqualTo(5));
            Assert.That(read.ImagePosition, Is.EqualTo(new Vector3d(-100, -100, -42.5)));
            Assert.That(read.RowDirection, Is.EqualTo(Vector3d.UnitX));
            Assert.That(read.ColumnDirection, Is.EqualTo(Vector3d.UnitY));
            Assert.That(read.RowSpacing, Is.EqualTo(0.7).Within(1e-9));
            Assert.That(read.ColumnSpacing, Is.EqualTo(0.7).Within(1e-9));
            Assert.That(read.Rescale.Intercept, Is.EqualTo(-1024));
            Assert.That(read.Rescale.Slope, Is.EqualTo(1));
            Assert.That(read.SeriesInstanceUid, Is.EqualTo(original.SeriesInstanceUid));
            Assert.That(read.Modality, Is.EqualTo("CT"));
            Assert.That(read.StudyYear, Is.EqualTo(2024));
            Assert.That(read.RawPixels, Is.EqualTo(original.RawPixels));
        }

        [Test]
        public void Given_SignedPixels_When_Reading_Then_NegativeValuesAreKept()
        {
            var slice = Sample();
            slice.PixelIsSigned = true;
            slice.RawPixels[0] = unchecked((ushort)(short)-1000);

            var read = RoundTrip(slice);

            Assert.That(read.StoredValueAt(0), Is.EqualTo(-1000));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Given_AnUndefinedLengthSequence_When_Reading_Then_ItIsSkipped(bool implicitVr)
        {
            var writer = new DicomPart10Writer()
                .With(0x00081140, "SQ", DicomPart10Writer.UndefinedLengthSequenceWithOneItem(0x00081155, "1.2.3", !implicitVr));

            var read = RoundTrip(Sample(), implicitVr, writer);

            Assert.That(read.HasPixels, Is.True);
        }

        [Test]
        public void Given_AFileWithPatientIdentity_When_Reading_Then_TheIdentityIsNotInTheResult()
        {
            var writer = new DicomPart10Writer()
                .WithText(0x00100010, "PN", "PEREZ^JUAN")
                .WithText(0x00100020, "LO", "CI-1234567")
                .WithText(0x00100030, "DA", "19800101");

            var read = RoundTrip(Sample(), writer: writer);

            var texts = typeof(DicomSlice).GetProperties()
                .Where(p => p.PropertyType == typeof(string))
                .Select(p => (string)p.GetValue(read));
            Assert.That(texts.Any(t => t.Contains("PEREZ") || t.Contains("1234567") || t.Contains("1980")), Is.False);
        }

        [Test]
        public void Given_RandomBytes_When_Reading_Then_ItIsRejectedAsNotDicom()
        {
            var bytes = new byte[500];
            new Random(1).NextBytes(bytes);

            Assert.Throws<InvalidStudyException>(() => new DicomPart10Reader().Read(new MemoryStream(bytes)));
        }

        [Test]
        public void Given_ATruncatedFile_When_Reading_Then_ItIsRejectedWithoutCrashing()
        {
            var bytes = new DicomPart10Writer().Write(Sample());
            var truncated = bytes.Take(bytes.Length - 10).ToArray();

            Assert.Throws<InvalidStudyException>(() => new DicomPart10Reader().Read(new MemoryStream(truncated)));
        }

        [Test]
        public void Given_ACompressedTransferSyntax_When_Reading_Then_ItIsRejectedWithAClearMessage()
        {
            var bytes = new DicomPart10Writer().Write(Sample());
            var text = System.Text.Encoding.ASCII.GetString(bytes);
            var at = text.IndexOf("1.2.840.10008.1.2.1", StringComparison.Ordinal);
            // Same length: "1.2.840.10008.1.2.1" → "1.2.840.10008.1.2.5" (RLE Lossless).
            bytes[at + 18] = (byte)'5';

            var e = Assert.Throws<InvalidStudyException>(() => new DicomPart10Reader().Read(new MemoryStream(bytes)));
            Assert.That(e.Message, Does.Contain("1.2.840.10008.1.2.5"));
        }

        [Test]
        public void Given_CorruptedBytes_When_Reading_Then_OnlyInvalidStudyExceptionIsEverThrown()
        {
            var original = new DicomPart10Writer().Write(Sample());
            var random = new Random(2026);
            for (var round = 0; round < 300; round++)
            {
                var bytes = (byte[])original.Clone();
                for (var flips = 0; flips < 8; flips++)
                {
                    bytes[132 + random.Next(bytes.Length - 132)] = (byte)random.Next(256);
                }

                try
                {
                    new DicomPart10Reader().Read(new MemoryStream(bytes));
                }
                catch (InvalidStudyException)
                {
                    // expected for most corruptions
                }
            }

            Assert.Pass("300 corrupted files handled without unexpected exceptions.");
        }
    }
}
