using System.Collections.Generic;
using System.IO;

namespace DicomVR.Core.Application.Ports
{
    /// <summary>
    /// Driven port: where the files of a study come from (a folder on disk, a test fixture, ...).
    /// </summary>
    public interface IStudyFileSource
    {
        /// <summary>Opaque identifiers of the candidate files.</summary>
        IReadOnlyList<string> ListFiles();

        Stream Open(string fileId);

        /// <summary>Short name safe to show in messages (no folder path, which may contain a patient name).</summary>
        string DisplayName(string fileId);
    }
}
