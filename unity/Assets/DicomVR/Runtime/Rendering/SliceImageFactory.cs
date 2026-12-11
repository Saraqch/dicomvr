using DicomVR.Core.Domain.Imaging;
using UnityEngine;

namespace DicomVR.Unity.Rendering
{
    /// <summary>
    /// Builds a windowed grey image of one slice. Unity textures grow upwards while image rows grow
    /// downwards, so row y is written to texture line H − 1 − y.
    /// </summary>
    public static class SliceImageFactory
    {
        /// <param name="mask">Voxels with HU in this range are painted red.</param>
        public static void Fill(
            Texture2D target, short[] hounsfield, Color32[] buffer, WindowLevel window, (int Min, int Max)? mask)
        {
            int w = target.width, h = target.height;
            for (var y = 0; y < h; y++)
            {
                var line = (h - 1 - y) * w;
                for (var x = 0; x < w; x++)
                {
                    var hu = hounsfield[y * w + x];
                    var grey = window.ToGrey(hu);
                    var selected = mask.HasValue && hu >= mask.Value.Min && hu <= mask.Value.Max;
                    buffer[line + x] = selected
                        ? new Color32((byte)(140 + grey * 115 / 255), (byte)(grey / 3), (byte)(grey / 3), 255)
                        : new Color32(grey, grey, grey, 255);
                }
            }

            target.SetPixels32(buffer);
            target.Apply(false);
        }
    }
}
