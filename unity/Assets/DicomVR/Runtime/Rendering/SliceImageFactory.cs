using DicomVR.Core.Domain.Imaging;
using DicomVR.Core.Domain.Volume;
using UnityEngine;

namespace DicomVR.Unity.Rendering
{
    /// <summary>
    /// Builds a windowed grey image of one axial slice. Unity textures grow upwards while image rows grow
    /// downwards, so row i is written to texture line H − 1 − i (a window-viewport flip, topic 3.10).
    /// </summary>
    public static class SliceImageFactory
    {
        public static Color32[] AxialPixels(HounsfieldVolume volume, int slice, WindowLevel window)
        {
            var g = volume.Geometry;
            var pixels = new Color32[g.Columns * g.Rows];
            for (var i = 0; i < g.Rows; i++)
            {
                var line = (g.Rows - 1 - i) * g.Columns;
                for (var j = 0; j < g.Columns; j++)
                {
                    var grey = window.ToGrey(volume[i, j, slice]);
                    pixels[line + j] = new Color32(grey, grey, grey, 255);
                }
            }

            return pixels;
        }

        public static void Fill(Texture2D target, HounsfieldVolume volume, int slice, WindowLevel window)
        {
            target.SetPixels32(AxialPixels(volume, slice, window));
            target.Apply(false);
        }

        public static Texture2D CreateTarget(HounsfieldVolume volume) =>
            new Texture2D(volume.Geometry.Columns, volume.Geometry.Rows, TextureFormat.RGBA32, false)
            {
                name = "DicomVR axial slice",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
    }
}
