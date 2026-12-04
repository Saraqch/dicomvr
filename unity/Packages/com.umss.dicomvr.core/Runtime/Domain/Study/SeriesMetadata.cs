using DicomVR.Core.Domain.Math;

namespace DicomVR.Core.Domain.Study
{
    /// <summary>
    /// Technical description of a loaded series, free of personal data (HU-17, RNF-05).
    /// It only holds a pseudonymous study code; patient name, ID and birth date are never read.
    /// </summary>
    public sealed class SeriesMetadata
    {
        public SeriesMetadata(
            string anonymousStudyCode,
            string modality,
            string seriesDescription,
            int? studyYear,
            int columns, int rows, int slices,
            Vector3d voxelSizeMm,
            short minHounsfield, short maxHounsfield)
        {
            AnonymousStudyCode = anonymousStudyCode;
            Modality = modality ?? string.Empty;
            SeriesDescription = seriesDescription ?? string.Empty;
            StudyYear = studyYear;
            Columns = columns;
            Rows = rows;
            Slices = slices;
            VoxelSizeMm = voxelSizeMm;
            MinHounsfield = minHounsfield;
            MaxHounsfield = maxHounsfield;
        }

        public string AnonymousStudyCode { get; }
        public string Modality { get; }
        public string SeriesDescription { get; }

        /// <summary>Only the year is kept: a full date can help re-identify a patient.</summary>
        public int? StudyYear { get; }

        public int Columns { get; }
        public int Rows { get; }
        public int Slices { get; }
        public Vector3d VoxelSizeMm { get; }
        public short MinHounsfield { get; }
        public short MaxHounsfield { get; }
    }
}
