using System;
using DicomVR.Core.Domain.Math;
using DicomVR.Core.Domain.Volume;

namespace DicomVR.Core.Tests.Support
{
    /// <summary>Small volumes with values that are easy to check by hand.</summary>
    internal static class TestVolumes
    {
        public static HounsfieldVolume Create(
            int columns, int rows, int slices, Func<int, int, int, int> hu,
            double dx = 1, double dy = 1, double dz = 1, Vector3d origin = default)
        {
            var geometry = new VolumeGeometry(
                columns, rows, slices, origin, Vector3d.UnitX, Vector3d.UnitY, dx, dy, dz);
            var voxels = new short[columns * rows * slices];
            var n = 0;
            for (var k = 0; k < slices; k++)
            {
                for (var i = 0; i < rows; i++)
                {
                    for (var j = 0; j < columns; j++)
                    {
                        voxels[n++] = (short)hu(i, j, k);
                    }
                }
            }

            return new HounsfieldVolume(geometry, voxels);
        }

        /// <summary>Ball of 300 HU in the middle of a 40³ volume of air.</summary>
        public static HounsfieldVolume Ball(double radius) => Create(40, 40, 40, (i, j, k) =>
            Math.Sqrt((i - 20) * (i - 20) + (j - 20) * (j - 20) + (k - 20) * (k - 20)) <= radius ? 300 : -1000);
    }
}
