using DicomVR.Core.Application.Common;
using DicomVR.Core.Domain.Planning;
using DicomVR.Core.Domain.Segmentation;
using DicomVR.Core.Domain.Volume;

namespace DicomVR.Core.Application.Features.SegmentStructure
{
    /// <summary>HU-21: separates a structure by an HU threshold and builds its surface.</summary>
    public sealed class SegmentStructureHandler
    {
        private const long FullResolutionVoxels = 16L * 1024 * 1024;
        private const int SmoothingPasses = 2;

        /// <param name="seed">Voxel inside the structure; without it the largest region is used.</param>
        public CriticalStructure Handle(
            HounsfieldVolume volume, string name, int minimumHu, int maximumHu, VoxelCoordinate? seed)
        {
            var mask = VoxelMask.Threshold(volume, minimumHu, maximumHu);
            mask = seed.HasValue ? mask.ConnectedTo(seed.Value) : mask.LargestRegion();
            if (mask.Count == 0)
            {
                throw new InvalidStudyException("Ningún vóxel está dentro del umbral.");
            }

            var step = volume.Geometry.VoxelCount > FullResolutionVoxels ? 2 : 1;
            var mesh = MarchingCubes.Smooth(MarchingCubes.Extract(volume, mask, minimumHu, maximumHu, step), SmoothingPasses);
            if (mesh.TriangleCount == 0)
            {
                throw new InvalidStudyException("La estructura es demasiado pequeña para crear su malla.");
            }

            return new CriticalStructure(name, minimumHu, maximumHu, mesh);
        }
    }
}
