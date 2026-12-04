using System.Linq;
using DicomVR.Core.Application.Common;
using DicomVR.Core.Application.Features.LoadSeries;
using DicomVR.Core.Domain.Math;
using DicomVR.Core.Tests.Support;
using NUnit.Framework;

namespace DicomVR.Core.Tests.Application
{
    /// <summary>HU-01: load a folder with a DICOM series and sort the slices by position.</summary>
    public class LoadSeriesTests
    {
        private static LoadSeriesResult Load(InMemoryStudy study) =>
            new LoadSeriesHandler(study, study).Handle();

        [Test]
        public void Given_SlicesInRandomFileOrder_When_Loading_Then_TheyAreSortedAlongTheSliceNormal()
        {
            var study = new InMemoryStudy()
                .Add("c.dcm", InMemoryStudy.AxialSlice(z: 5))
                .Add("a.dcm", InMemoryStudy.AxialSlice(z: -5))
                .Add("b.dcm", InMemoryStudy.AxialSlice(z: 0));

            var result = Load(study);

            // Stored value = 1024 + z, rescale -1024 → HU = z.
            Assert.That(result.Volume[0, 0, 0], Is.EqualTo(-5));
            Assert.That(result.Volume[0, 0, 1], Is.EqualTo(0));
            Assert.That(result.Volume[0, 0, 2], Is.EqualTo(5));
        }

        [Test]
        public void Given_SortedSlices_When_Loading_Then_GeometryUsesFirstPositionAndMeasuredSpacing()
        {
            var study = new InMemoryStudy()
                .Add("1", InMemoryStudy.AxialSlice(z: 10))
                .Add("2", InMemoryStudy.AxialSlice(z: 12.5))
                .Add("3", InMemoryStudy.AxialSlice(z: 15));

            var g = Load(study).Volume.Geometry;

            Assert.That(g.Slices, Is.EqualTo(3));
            Assert.That(g.Rows, Is.EqualTo(2));
            Assert.That(g.Columns, Is.EqualTo(3));
            Assert.That(g.SliceSpacing, Is.EqualTo(2.5).Within(1e-9));
            Assert.That(g.Origin, Is.EqualTo(new Vector3d(-100, -100, 10)));
        }

        [Test]
        public void Given_PixelValues_When_Loading_Then_RowsAndColumnsKeepTheirPlace()
        {
            var study = new InMemoryStudy()
                .Add("1", InMemoryStudy.AxialSlice(z: 0, value: (i, j) => (ushort)(1024 + 10 * i + j)))
                .Add("2", InMemoryStudy.AxialSlice(z: 1, value: (i, j) => (ushort)(1024 + 10 * i + j)));

            var volume = Load(study).Volume;

            Assert.That(volume[row: 1, column: 2, slice: 1], Is.EqualTo(12));
        }

        [Test]
        public void Given_NonDicomFiles_When_Loading_Then_TheyAreSkippedWithAWarning()
        {
            var study = new InMemoryStudy()
                .Add("1", InMemoryStudy.AxialSlice(z: 0))
                .AddBroken("notes.txt")
                .Add("2", InMemoryStudy.AxialSlice(z: 1));

            var result = Load(study);

            Assert.That(result.Volume.Geometry.Slices, Is.EqualTo(2));
            Assert.That(result.Warnings.Any(w => w.Contains("notes.txt")), Is.True);
        }

        [Test]
        public void Given_TwoSeries_When_Loading_Then_TheLargestIsChosenAndTheOtherReported()
        {
            var study = new InMemoryStudy()
                .Add("scout", InMemoryStudy.AxialSlice(z: 0, series: "9.9"))
                .Add("1", InMemoryStudy.AxialSlice(z: 0))
                .Add("2", InMemoryStudy.AxialSlice(z: 1))
                .Add("3", InMemoryStudy.AxialSlice(z: 2));

            var result = Load(study);

            Assert.That(result.Volume.Geometry.Slices, Is.EqualTo(3));
            Assert.That(result.Warnings.Any(w => w.Contains("serie")), Is.True);
        }

        [Test]
        public void Given_DuplicatedPositions_When_Loading_Then_DuplicatesAreDropped()
        {
            var study = new InMemoryStudy()
                .Add("1", InMemoryStudy.AxialSlice(z: 0))
                .Add("1b", InMemoryStudy.AxialSlice(z: 0))
                .Add("2", InMemoryStudy.AxialSlice(z: 1));

            Assert.That(Load(study).Volume.Geometry.Slices, Is.EqualTo(2));
        }

        [Test]
        public void Given_IrregularSpacing_When_Loading_Then_TheStudyIsRejected()
        {
            var study = new InMemoryStudy()
                .Add("1", InMemoryStudy.AxialSlice(z: 0))
                .Add("2", InMemoryStudy.AxialSlice(z: 1))
                .Add("3", InMemoryStudy.AxialSlice(z: 5));

            Assert.Throws<InvalidStudyException>(() => Load(study));
        }

        [Test]
        public void Given_SlicesWithDifferentSize_When_Loading_Then_TheStudyIsRejected()
        {
            var study = new InMemoryStudy()
                .Add("1", InMemoryStudy.AxialSlice(z: 0))
                .Add("2", InMemoryStudy.AxialSlice(z: 1, rows: 4));

            Assert.Throws<InvalidStudyException>(() => Load(study));
        }

        [Test]
        public void Given_AnEmptyFolder_When_Loading_Then_TheStudyIsRejected()
        {
            Assert.Throws<InvalidStudyException>(() => Load(new InMemoryStudy()));
        }

        [Test]
        public void Given_ASingleSlice_When_Loading_Then_SliceThicknessIsUsedAsSpacing()
        {
            var result = Load(new InMemoryStudy().Add("1", InMemoryStudy.AxialSlice(z: 0)));

            Assert.That(result.Volume.Geometry.SliceSpacing, Is.EqualTo(2.5));
        }
    }
}
