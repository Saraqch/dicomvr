using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DicomVR.Core.Application.Common;
using DicomVR.Core.Application.Ports;

namespace DicomVR.Core.Dicom
{
    /// <summary>
    /// Adapter of <see cref="IStudyFileSource"/> over a local folder. Only the top level is listed;
    /// hidden files and files above <see cref="DicomPart10Reader.MaxFileBytes"/> are ignored.
    /// </summary>
    public sealed class FolderStudySource : IStudyFileSource
    {
        private readonly string _folder;

        public FolderStudySource(string folder)
        {
            if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
            {
                throw new InvalidStudyException("La carpeta indicada no existe.");
            }

            _folder = Path.GetFullPath(folder);
        }

        public IReadOnlyList<string> ListFiles() =>
            Directory.EnumerateFiles(_folder, "*", SearchOption.TopDirectoryOnly)
                .Select(path => new FileInfo(path))
                .Where(f => (f.Attributes & FileAttributes.Hidden) == 0 && f.Length <= DicomPart10Reader.MaxFileBytes)
                .Select(f => f.Name)
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToList();

        public Stream Open(string fileId)
        {
            // fileId must be a plain file name inside the folder: reject traversal such as "..\secret".
            if (string.IsNullOrEmpty(fileId) || fileId != Path.GetFileName(fileId))
            {
                throw new InvalidStudyException("Nombre de archivo inválido.");
            }

            return new FileStream(Path.Combine(_folder, fileId), FileMode.Open, FileAccess.Read, FileShare.Read);
        }

        public string DisplayName(string fileId) => Path.GetFileName(fileId);
    }
}
