using System.Linq;
using DicomVR.Core.Application.Common;
using DicomVR.Core.Application.Features.LoadSeries;
using DicomVR.Core.Tests.Support;
using NUnit.Framework;

namespace DicomVR.Core.Tests.Application
{
    /// <summary>HU-17: show the study metadata without personal data of the patient.</summary>
    public class StudyMetadataTests
    {
        [Test]
        public void Given_ALoadedSeries_When_ReadingMetadata_Then_OnlyTechnicalDataAndAPseudonymAreExposed()
        {
            var study = new InMemoryStudy()
                .Add("1", InMemoryStudy.AxialSlice(z: 0))
                .Add("2", InMemoryStudy.AxialSlice(z: 2.5));

            var metadata = new LoadSeriesHandler(study, study).Handle().Metadata;

            Assert.That(metadata.AnonymousStudyCode, Does.StartWith("EST-"));
            Assert.That(metadata.AnonymousStudyCode, Does.Not.Contain("1.2.840"));
            Assert.That(metadata.Modality, Is.EqualTo("CT"));
            Assert.That(metadata.StudyYear, Is.EqualTo(2024));
            Assert.That(metadata.Slices, Is.EqualTo(2));
            Assert.That(metadata.VoxelSizeMm.Z, Is.EqualTo(2.5).Within(1e-9));
        }

        [Test]
        public void Metadata_HasNoPropertyThatCouldHoldPatientIdentity()
        {
            var forbidden = new[] { "patient", "name", "birth", "address", "physician" };
            var names = typeof(DicomVR.Core.Domain.Study.SeriesMetadata).GetProperties().Select(p => p.Name.ToLowerInvariant());

            Assert.That(names.Where(n => forbidden.Any(n.Contains)), Is.Empty);
        }

        [Test]
        public void Pseudonym_IsStableAndDoesNotRevealTheUid()
        {
            var a = Pseudonym.ForStudy("1.2.840.113619.2.55.3");

            Assert.That(Pseudonym.ForStudy("1.2.840.113619.2.55.3"), Is.EqualTo(a));
            Assert.That(Pseudonym.ForStudy("1.2.840.113619.2.55.4"), Is.Not.EqualTo(a));
            Assert.That(a.Length, Is.EqualTo(14));
        }
    }
}
