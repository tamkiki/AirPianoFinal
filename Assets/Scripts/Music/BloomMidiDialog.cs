using System;
using System.Runtime.InteropServices;
namespace DesertBloom {
    public static class BloomMidiDialog {
        [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)] sealed class OpenFile {
            public int size;public IntPtr owner,instance;public string filter;public IntPtr customFilter;public int maxCustom,index;
            public IntPtr file;public int maxFile;public IntPtr fileTitle;public int maxTitle;public string directory,title;public int flags;
            public short offset,extension;public string defaultExtension;public IntPtr data,hook,template,reserved;public int reserved2,flagsEx;
        }
        [DllImport("comdlg32.dll",CharSet=CharSet.Unicode,ExactSpelling=true,SetLastError=true)] static extern bool GetOpenFileNameW([In,Out]OpenFile dialog);
        public static string Choose() {
#if UNITY_EDITOR
            return UnityEditor.EditorUtility.OpenFilePanelWithFilters("Import melody MIDI","",new[]{"MIDI files","mid,midi"});
#elif UNITY_STANDALONE_WIN
            IntPtr buffer=Marshal.AllocHGlobal(8192);
            try{Marshal.Copy(new byte[8192],0,buffer,8192);var dialog=new OpenFile{size=Marshal.SizeOf(typeof(OpenFile)),owner=System.Diagnostics.Process.GetCurrentProcess().MainWindowHandle,filter="MIDI files\0*.mid;*.midi\0All files\0*.*\0\0",file=buffer,maxFile=4096,index=1,title="Import melody MIDI",defaultExtension="mid",flags=0x00080000|0x00001000|0x00000008};return GetOpenFileNameW(dialog)?Marshal.PtrToStringUni(buffer):"";}finally{Marshal.FreeHGlobal(buffer);}
#else
            throw new PlatformNotSupportedException("MIDI file picker is available in the Windows build.");
#endif
        }
    }
}
