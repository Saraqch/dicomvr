using System.Collections.Generic;
using DicomVR.Core.Domain.Study;
using DicomVR.Core.Domain.Volume;

namespace DicomVR.Core.Application.Features.LoadSeries
{
    public sealed class LoadSeriesResult
    {
        public LoadSeriesResult(HounsfieldVolume volume, SeriesMetadata metadata, IReadOnlyList<string> warnings)
        {
            Volume = volume;
            Metadata = metadata;
            Warnings = warnings;
        }

        /// <summary>Tensor in HU with its voxel-to-patient geometry (HU-01, HU-02).</summary>
        public HounsfieldVolume Volume { get; }

        /// <summary>Anonymized metadata (HU-17).</summary>
        public SeriesMetadata Metadata { get; }

        /// <summary>Human-readable notes in Spanish (skipped files, ignored series, ...).</summary>
        public IReadOnlyList<string> Warnings { get; }
    }
}
