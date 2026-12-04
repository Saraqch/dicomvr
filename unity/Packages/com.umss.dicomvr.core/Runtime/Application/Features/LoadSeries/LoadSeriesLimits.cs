namespace DicomVR.Core.Application.Features.LoadSeries
{
    /// <summary>Upper bounds that protect the application from oversized or malicious input.</summary>
    public sealed class LoadSeriesLimits
    {
        public int MaxFiles { get; set; } = 4000;

        /// <summary>512 × 512 × 1024 voxels ≈ 512 MB of 16-bit HU.</summary>
        public long MaxVoxels { get; set; } = 512L * 512 * 1024;

        /// <summary>Allowed relative deviation between consecutive slice gaps.</summary>
        public double SpacingTolerance { get; set; } = 0.1;

        public static LoadSeriesLimits Default => new LoadSeriesLimits();
    }
}
