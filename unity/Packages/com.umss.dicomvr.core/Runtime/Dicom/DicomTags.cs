namespace DicomVR.Core.Dicom
{
    /// <summary>Whitelisted DICOM tags, as (group &lt;&lt; 16) | element.</summary>
    internal static class DicomTags
    {
        public const uint TransferSyntaxUid = 0x00020010;
        public const uint StudyDate = 0x00080020;
        public const uint Modality = 0x00080060;
        public const uint SeriesDescription = 0x0008103E;
        public const uint SliceThickness = 0x00180050;
        public const uint StudyInstanceUid = 0x0020000D;
        public const uint SeriesInstanceUid = 0x0020000E;
        public const uint InstanceNumber = 0x00200013;
        public const uint ImagePositionPatient = 0x00200032;
        public const uint ImageOrientationPatient = 0x00200037;
        public const uint SamplesPerPixel = 0x00280002;
        public const uint Rows = 0x00280010;
        public const uint Columns = 0x00280011;
        public const uint PixelSpacing = 0x00280030;
        public const uint BitsAllocated = 0x00280100;
        public const uint BitsStored = 0x00280101;
        public const uint PixelRepresentation = 0x00280103;
        public const uint RescaleIntercept = 0x00281052;
        public const uint RescaleSlope = 0x00281053;
        public const uint PixelData = 0x7FE00010;

        public const uint Item = 0xFFFEE000;
        public const uint ItemDelimitation = 0xFFFEE00D;
        public const uint SequenceDelimitation = 0xFFFEE0DD;

        public const string ExplicitVrLittleEndian = "1.2.840.10008.1.2.1";
        public const string ImplicitVrLittleEndian = "1.2.840.10008.1.2";

        /// <summary>VR of the whitelisted tags, needed for Implicit VR files.</summary>
        public static string ImplicitVr(uint tag)
        {
            switch (tag)
            {
                case StudyDate: return "DA";
                case Modality: return "CS";
                case SeriesDescription: return "LO";
                case SliceThickness:
                case ImagePositionPatient:
                case ImageOrientationPatient:
                case PixelSpacing:
                case RescaleIntercept:
                case RescaleSlope: return "DS";
                case StudyInstanceUid:
                case SeriesInstanceUid: return "UI";
                case InstanceNumber: return "IS";
                case SamplesPerPixel:
                case Rows:
                case Columns:
                case BitsAllocated:
                case BitsStored:
                case PixelRepresentation: return "US";
                case PixelData: return "OW";
                default: return "UN";
            }
        }

        /// <summary>VRs that use a 2-byte reserved field and a 4-byte length in Explicit VR.</summary>
        public static bool HasLongLength(string vr)
        {
            switch (vr)
            {
                case "OB":
                case "OD":
                case "OF":
                case "OL":
                case "OV":
                case "OW":
                case "SQ":
                case "SV":
                case "UC":
                case "UN":
                case "UR":
                case "UT":
                case "UV":
                    return true;
                default:
                    return false;
            }
        }
    }
}
