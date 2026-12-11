using UnityEngine;

namespace DicomVR.Unity.Ui
{
    /// <summary>Colours of the interface. The light theme is meant for projectors.</summary>
    public sealed class Theme
    {
        private const string PreferenceKey = "dicomvr.light";

        public bool IsLight { get; private set; }
        public Color Background { get; private set; }
        public Color Panel { get; private set; }
        public Color Field { get; private set; }
        public Color Border { get; private set; }
        public Color Text { get; private set; }
        public Color Muted { get; private set; }
        public Color Scene { get; private set; }
        public Color Accent { get; private set; }
        public Color Danger { get; private set; }
        public Color Success { get; private set; }
        public Color Warning { get; private set; }

        public static Theme Load() => PlayerPrefs.GetInt(PreferenceKey, 0) == 1 ? Light() : Dark();

        public Theme Toggle()
        {
            PlayerPrefs.SetInt(PreferenceKey, IsLight ? 0 : 1);
            PlayerPrefs.Save();
            return IsLight ? Dark() : Light();
        }

        private static Theme Dark() => new Theme
        {
            Background = Hex(0x0B0D12), Panel = Hex(0x171A21), Field = Hex(0x0F1218), Border = Hex(0x2C313C),
            Text = Hex(0xF2F4F8), Muted = Hex(0x9BA3B2), Scene = Hex(0x000000), Accent = Hex(0x2F8FEA),
            Danger = Hex(0xFF5A52), Success = Hex(0x3DC46E), Warning = Hex(0xF0B429),
        };

        private static Theme Light() => new Theme
        {
            IsLight = true,
            Background = Hex(0xFFFFFF), Panel = Hex(0xF4F6F9), Field = Hex(0xFFFFFF), Border = Hex(0xB9C1CE),
            Text = Hex(0x10141C), Muted = Hex(0x434C5C), Scene = Hex(0xFFFFFF), Accent = Hex(0x0B62C4),
            Danger = Hex(0xC4201A), Success = Hex(0x137A3C), Warning = Hex(0x8F5B00),
        };

        private static Color Hex(int rgb) =>
            new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
    }
}
