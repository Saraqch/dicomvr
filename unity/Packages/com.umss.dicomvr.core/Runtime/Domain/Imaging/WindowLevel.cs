using System;

namespace DicomVR.Core.Domain.Imaging
{
    /// <summary>
    /// Windowing (WL/WW): grey = 255 · (HU − (WL − WW/2)) / WW, clamped to [0, 255] (topic 3.1).
    /// </summary>
    public readonly struct WindowLevel
    {
        public readonly double Level;
        public readonly double Width;

        public WindowLevel(double level, double width)
        {
            if (!(width > 0))
            {
                throw new ArgumentException("Window width must be positive.", nameof(width));
            }

            Level = level;
            Width = width;
        }

        public static WindowLevel Lung => new WindowLevel(-600, 1500);
        public static WindowLevel SoftTissue => new WindowLevel(40, 400);
        public static WindowLevel Bone => new WindowLevel(400, 1800);

        public byte ToGrey(double hounsfield)
        {
            var grey = 255.0 * (hounsfield - (Level - Width / 2.0)) / Width;
            if (grey <= 0)
            {
                return 0;
            }

            if (grey >= 255)
            {
                return 255;
            }

            return (byte)System.Math.Round(grey);
        }
    }
}
