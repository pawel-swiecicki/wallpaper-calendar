using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace WallpaperCalendar;

/// <summary>Systemowe okno wyboru koloru; WPF nie ma własnego.</summary>
public static class ColorDialog
{
    private const int RgbInit = 0x1, FullOpen = 0x2;

    // Kolory niestandardowe z okna, pamiętane do zamknięcia aplikacji.
    private static readonly int[] CustomColors = Enumerable.Repeat(0xFFFFFF, 16).ToArray();

    /// <summary>Zwraca wybrany kolor albo null, gdy okno zamknięto bez wyboru.</summary>
    public static Color? Show(Window owner, Color initial)
    {
        var custom = GCHandle.Alloc(CustomColors, GCHandleType.Pinned);
        try
        {
            var data = new ChooseColorData
            {
                Size = Marshal.SizeOf<ChooseColorData>(),
                Owner = new WindowInteropHelper(owner).Handle,
                Result = initial.R | initial.G << 8 | initial.B << 16,
                CustomColors = custom.AddrOfPinnedObject(),
                Flags = RgbInit | FullOpen,
            };
            return ChooseColor(ref data)
                ? Color.FromRgb((byte)data.Result, (byte)(data.Result >> 8), (byte)(data.Result >> 16))
                : null;
        }
        finally { custom.Free(); }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ChooseColorData
    {
        public int Size;
        public nint Owner, Instance;
        public int Result;
        public nint CustomColors;
        public int Flags;
        public nint CustomData, Hook, TemplateName;
    }

    [DllImport("comdlg32.dll", EntryPoint = "ChooseColorW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ChooseColor(ref ChooseColorData data);
}
