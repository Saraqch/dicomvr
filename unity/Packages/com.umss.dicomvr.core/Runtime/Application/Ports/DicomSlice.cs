using DicomVR.Core.Domain.Imaging;
using DicomVR.Core.Domain.Math;

namespace DicomVR.Core.Application.Ports
{
    /// <summary>
    /// One image of a series as delivered by a DICOM reader adapter. It carries only the
    /// whitelisted technical attributes the use cases need; no personal data.
    /// </summary>
    public sealed class DicomSlice
    {
        public string StudyInstanceUid { get; set; } = string.Empty;
        public string SeriesInstanceUid { get; set; } = string.Empty;
        public string Modality { get; set; } = string.Empty;
        public string SeriesDescription { get; set; } = string.Empty;
        public int? StudyYear { get; set; }
        public int InstanceNumber { get; set; }

        public int Rows { get; set; }
        public int Columns { get; set; }

        /// <summary>PixelSpacing[0]: distance between rows (Δy), in mm.</summary>
        public double RowSpacing { get; set; }

        /// <summary>PixelSpacing[1]: distance between columns (Δx), in mm.</summary>
        public double ColumnSpacing { get; set; }

        public double SliceThickness { get; set; }

        /// <summary>ImagePositionPatient: centre of the first pixel, in mm. Null when absent.</summary>
        public Vector3d? ImagePosition { get; set; }

        /// <summary>First triplet of ImageOrientationPatient.</summary>
        public Vector3d RowDirection { get; set; } = Vector3d.UnitX;

        /// <summary>Second triplet of ImageOrientationPatient.</summary>
        public Vector3d ColumnDirection { get; set; } = Vector3d.UnitY;

        public RescaleFunction Rescale { get; set; } = RescaleFunction.Identity;

        public int BitsStored { get; set; } = 16;
        public bool PixelIsSigned { get; set; }

        /// <summary>Raw 16-bit stored values, row by row (Rows × Columns).</summary>
        public ushort[] RawPixels { get; set; }

        public bool HasPixels => RawPixels != null && RawPixels.Length == Rows * Columns && Rows > 0 && Columns > 0;

        /// <summary>Stored value with sign extension when PixelRepresentation = 1.</summary>
        public int StoredValueAt(int index)
        {
            int raw = RawPixels[index];
            if (!PixelIsSigned)
            {
                return BitsStored < 16 ? raw & ((1 << BitsStored) - 1) : raw;
            }

            var shift = 32 - BitsStored;
            return (raw << shift) >> shift;
        }
    }
}
