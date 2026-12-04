using System;
using System.IO;
using DicomVR.Core.Application.Common;
using DicomVR.Core.Application.Features.LoadSeries;
using DicomVR.Core.Dicom;
using DicomVR.Core.Domain.Math;
using DicomVR.Core.Domain.Volume;
using DicomVR.Core.Tests.Support;
using NUnit.Framework;

namespace DicomVR.Core.Tests.Dicom
{
    /// <summary>
    /// CU-01 end to end through the real adapters: a folder of DICOM files becomes a HU tensor
    /// whose voxels are placed in millimetres.
    /// </summary>
    public class LoadStudyFromFolderTests
    {
        private string _folder;

        [SetUp]
        public void CreateFolder()
        {
            _folder = Path.Combine(Path.GetTempPath(), "dicomvr-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_folder);
        }

        [TearDown]
        public void DeleteFolder()
        {
            if (Directory.Exists(_folder))
            {
                Directory.Delete(_folder, recursive: true);
            }
        }

        [Test]
        public void Given_AFolderWithASeries_When_Loading_Then_TheVolumeIsBuiltAndPlacedInMillimetres()
        {
            var writer = new DicomPart10Writer();
            // Files named in reverse order on purpose: sorting must use ImagePositionPatient.
            for (var k = 0; k < 4; k++)
            {
                var slice = InMemoryStudy.AxialSlice(z: 10 + 5 * k, rows: 3, columns: 3, instance: k);
                File.WriteAllBytes(Path.Combine(_folder, $"IM{9 - k}"), writer.Write(slice));
            }

            File.WriteAllText(Path.Combine(_folder, "LEEME.txt"), "not dicom");

            var result = new LoadSeriesHandler(new FolderStudySource(_folder), new DicomPart10Reader()).Handle();

            var geometry = result.Volume.Geometry;
            Assert.That(geometry.Slices, Is.EqualTo(4));
            Assert.That(geometry.SliceSpacing, Is.EqualTo(5).Within(1e-9));
            Assert.That(result.Volume[0, 0, 3], Is.EqualTo(25)); // HU = z of the last slice
            var corner = geometry.VoxelToPatient(new VoxelCoordinate(row: 2, column: 2, slice: 3));
            Assert.That(corner.ApproximatelyEquals(new Vector3d(-100 + 2 * 0.7, -100 + 2 * 0.7, 25), 0.01), Is.True, corner.ToString());
            Assert.That(result.Warnings, Has.Some.Contains("LEEME.txt"));
        }

        [Test]
        public void Given_AMissingFolder_When_Loading_Then_ItIsRejected()
        {
            Assert.Throws<InvalidStudyException>(() => new FolderStudySource(Path.Combine(_folder, "nope")));
        }

        [Test]
        public void Given_APathTraversalName_When_Opening_Then_ItIsRejected()
        {
            var source = new FolderStudySource(_folder);

            Assert.Throws<InvalidStudyException>(() => source.Open(Path.Combine("..", "secret.dcm")));
        }
    }
}
