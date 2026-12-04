using System.IO;

namespace DicomVR.Core.Application.Ports
{
    /// <summary>Driven port: decodes one DICOM file. Implemented by the DICOM adapter.</summary>
    public interface IDicomSliceReader
    {
        /// <exception cref="DicomVR.Core.Application.Common.InvalidStudyException">The content is not a supported DICOM image.</exception>
        DicomSlice Read(Stream stream);
    }
}
