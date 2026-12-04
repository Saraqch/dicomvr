using DicomVR.Core.Domain.Volume;
using UnityEngine;

namespace DicomVR.Unity.Rendering
{
    /// <summary>
    /// Uploads the HU tensor to the GPU as a 3D texture (topic 3.1 → 3.7). Texel (x, y, z) = voxel (j, i, k),
    /// the same memory layout as <see cref="HounsfieldVolume"/>, so no reordering is needed.
    /// <para>R16 encoding: normalized = (HU + 1024) · 16 / 65535. A shader recovers HU = n · 4095.94 − 1024.</para>
    /// </summary>
    public static class VolumeTextureFactory
    {
        public const int HounsfieldOffset = 1024;
        public const int EncodedLevels = 4096;
        public const float HounsfieldPerUnit = 65535f / 16f;

        public static ushort Encode(short hounsfield)
        {
            var v = hounsfield + HounsfieldOffset;
            if (v < 0)
            {
                v = 0;
            }
            else if (v > EncodedLevels - 1)
            {
                v = EncodedLevels - 1;
            }

            return (ushort)(v * 16);
        }

        public static float Decode(float normalized) => normalized * HounsfieldPerUnit - HounsfieldOffset;

        public static Texture3D Create(HounsfieldVolume volume)
        {
            var g = volume.Geometry;
            var voxels = volume.Voxels;
            Texture3D texture;
            if (SystemInfo.SupportsTextureFormat(TextureFormat.R16))
            {
                var data = new ushort[voxels.Length];
                for (var n = 0; n < voxels.Length; n++)
                {
                    data[n] = Encode(voxels[n]);
                }

                texture = new Texture3D(g.Columns, g.Rows, g.Slices, TextureFormat.R16, false);
                texture.SetPixelData(data, 0);
            }
            else
            {
                var data = new float[voxels.Length];
                for (var n = 0; n < voxels.Length; n++)
                {
                    data[n] = Encode(voxels[n]) / 65535f;
                }

                texture = new Texture3D(g.Columns, g.Rows, g.Slices, TextureFormat.RFloat, false);
                texture.SetPixelData(data, 0);
            }

            texture.name = "DicomVR HU volume";
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            texture.Apply(false, true); // release the CPU copy
            return texture;
        }
    }
}
