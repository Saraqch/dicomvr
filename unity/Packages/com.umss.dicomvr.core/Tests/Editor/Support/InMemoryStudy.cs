using System.Collections.Generic;
using System.IO;
using DicomVR.Core.Application.Common;
using DicomVR.Core.Application.Ports;
using DicomVR.Core.Domain.Imaging;
using DicomVR.Core.Domain.Math;

namespace DicomVR.Core.Tests.Support
{
    /// <summary>
    /// Test doubles for the driven ports: each "file" is a prepared DicomSlice (or a broken file).
    /// The file content is the key into the dictionary, so the reader can find the slice again.
    /// </summary>
    public sealed class InMemoryStudy : IStudyFileSource, IDicomSliceReader
    {
        private readonly List<string> _ids = new List<string>();
        private readonly Dictionary<string, DicomSlice> _slices = new Dictionary<string, DicomSlice>();

        public InMemoryStudy Add(string fileName, DicomSlice slice)
        {
            _ids.Add(fileName);
            _slices[fileName] = slice;
            return this;
        }

        public InMemoryStudy AddBroken(string fileName)
        {
            _ids.Add(fileName);
            return this;
        }

        public IReadOnlyList<string> ListFiles() => _ids;

        public Stream Open(string fileId) => new MemoryStream(System.Text.Encoding.UTF8.GetBytes(fileId));

        public string DisplayName(string fileId) => fileId;

        public DicomSlice Read(Stream stream)
        {
            var key = new StreamReader(stream).ReadToEnd();
            if (!_slices.TryGetValue(key, out var slice))
            {
                throw new InvalidStudyException("Not a DICOM file.");
            }

            return slice;
        }

        /// <summary>Axial slice at height z whose stored values are value(i, j).</summary>
        public static DicomSlice AxialSlice(
            double z, int rows = 2, int columns = 3, string series = "1.2.3.4", int instance = 0,
            System.Func<int, int, ushort> value = null)
        {
            var pixels = new ushort[rows * columns];
            for (var i = 0; i < rows; i++)
            {
                for (var j = 0; j < columns; j++)
                {
                    pixels[i * columns + j] = value == null ? (ushort)(1024 + (int)z) : value(i, j);
                }
            }

            return new DicomSlice
            {
                StudyInstanceUid = "1.2.840.99999.1",
                SeriesInstanceUid = series,
                Modality = "CT",
                SeriesDescription = "Torax",
                StudyYear = 2024,
                InstanceNumber = instance,
                Rows = rows,
                Columns = columns,
                RowSpacing = 0.7,
                ColumnSpacing = 0.7,
                SliceThickness = 2.5,
                ImagePosition = new Vector3d(-100, -100, z),
                RowDirection = Vector3d.UnitX,
                ColumnDirection = Vector3d.UnitY,
                Rescale = new RescaleFunction(1, -1024),
                RawPixels = pixels,
            };
        }
    }
}
