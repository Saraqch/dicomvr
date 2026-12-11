using System;
using System.Runtime.InteropServices;
using System.Text;

namespace DicomVR.Unity.Persistence
{
    /// <summary>Native Windows dialogs to choose folders and files.</summary>
    public static class WindowsDialogs
    {
        private const string PlanFilter = "Plan quirúrgico (*.json)\0*.json\0\0";

        public static string ChooseFolder(string title)
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            OleInitialize(IntPtr.Zero);
            var info = new BrowseInfo
            {
                hwndOwner = GetActiveWindow(),
                lpszTitle = title,
                pszDisplayName = new string('\0', 260),
                ulFlags = 0x0001 | 0x0010 | 0x0040, // only folders, edit box, new style
            };
            var list = SHBrowseForFolder(ref info);
            if (list == IntPtr.Zero)
            {
                return null;
            }

            var path = new StringBuilder(1024);
            var ok = SHGetPathFromIDList(list, path);
            Marshal.FreeCoTaskMem(list);
            return ok ? path.ToString() : null;
#else
            return null;
#endif
        }

        public static string ChoosePlanToSave(string suggested) => ChooseFile(suggested, true);

        public static string ChoosePlanToOpen() => ChooseFile(string.Empty, false);

        private static string ChooseFile(string suggested, bool save)
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            var data = new OpenFileName
            {
                hwndOwner = GetActiveWindow(),
                lpstrFilter = PlanFilter,
                lpstrFile = suggested.PadRight(1024, '\0'),
                nMaxFile = 1024,
                lpstrDefExt = "json",
                Flags = save ? 0x0000000A : 0x00001808, // keep current folder + overwrite prompt / must exist
            };
            data.lStructSize = Marshal.SizeOf(data);
            var ok = save ? GetSaveFileName(data) : GetOpenFileName(data);
            return ok ? data.lpstrFile.Split('\0')[0] : null;
#else
            return null;
#endif
        }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct BrowseInfo
        {
            public IntPtr hwndOwner;
            public IntPtr pidlRoot;
            public string pszDisplayName;
            public string lpszTitle;
            public uint ulFlags;
            public IntPtr lpfn;
            public IntPtr lParam;
            public int iImage;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private sealed class OpenFileName
        {
            public int lStructSize;
            public IntPtr hwndOwner;
            public IntPtr hInstance;
            public string lpstrFilter;
            public string lpstrCustomFilter;
            public int nMaxCustFilter;
            public int nFilterIndex;
            public string lpstrFile;
            public int nMaxFile;
            public string lpstrFileTitle;
            public int nMaxFileTitle;
            public string lpstrInitialDir;
            public string lpstrTitle;
            public int Flags;
            public short nFileOffset;
            public short nFileExtension;
            public string lpstrDefExt;
            public IntPtr lCustData;
            public IntPtr lpfnHook;
            public string lpTemplateName;
            public IntPtr pvReserved;
            public int dwReserved;
            public int FlagsEx;
        }

        [DllImport("user32.dll")]
        private static extern IntPtr GetActiveWindow();

        [DllImport("ole32.dll")]
        private static extern int OleInitialize(IntPtr reserved);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SHBrowseForFolder(ref BrowseInfo info);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern bool SHGetPathFromIDList(IntPtr list, StringBuilder path);

        [DllImport("comdlg32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetSaveFileNameW")]
        private static extern bool GetSaveFileName([In, Out] OpenFileName data);

        [DllImport("comdlg32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetOpenFileNameW")]
        private static extern bool GetOpenFileName([In, Out] OpenFileName data);
#endif
    }
}
