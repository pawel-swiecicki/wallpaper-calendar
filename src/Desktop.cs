using System.Runtime.InteropServices;
using System.Windows;

namespace WallpaperCalendar;

/// <param name="WorkArea">Obszar bez paska zadań, względem lewego górnego rogu ekranu.</param>
public sealed record Monitor(string DevicePath, int Width, int Height, Rect WorkArea, bool IsPrimary);

/// <summary>Lista ekranów i ustawianie tapety przez systemowy interfejs IDesktopWallpaper.</summary>
public static class Desktop
{
    public static List<Monitor> GetMonitors()
    {
        var desktop = Create();
        try
        {
            var monitors = new List<Monitor>();
            desktop.GetMonitorDevicePathCount(out uint count);
            for (uint i = 0; i < count; i++)
            {
                desktop.GetMonitorDevicePathAt(i, out string path);
                // System pamięta też odłączone ekrany; dla nich nie ma prostokąta.
                if (desktop.GetMonitorRECT(path, out var r) != 0 || r.Right <= r.Left || r.Bottom <= r.Top) continue;

                var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
                var work = GetMonitorInfo(MonitorFromRect(ref r, 2), ref info) ? info.Work : r;
                monitors.Add(new Monitor(path, r.Right - r.Left, r.Bottom - r.Top,
                    new Rect(work.Left - r.Left, work.Top - r.Top, work.Right - work.Left, work.Bottom - work.Top),
                    r is { Left: 0, Top: 0 }));
            }
            return monitors;
        }
        finally { Marshal.ReleaseComObject(desktop); }
    }

    public static void SetWallpaper(string monitorPath, string imagePath)
    {
        var desktop = Create();
        try
        {
            // Obraz ma dokładnie rozmiar ekranu, więc przeszkadza tylko rozciąganie jednego na wszystkie.
            desktop.GetPosition(out int position);
            if (position == PositionSpan) desktop.SetPosition(PositionFill);
            desktop.SetWallpaper(monitorPath, imagePath);
        }
        finally { Marshal.ReleaseComObject(desktop); }
    }

    /// <summary>Ścieżka obecnej tapety ekranu; pusta, gdy tłem nie jest obraz.</summary>
    public static string GetWallpaper(string monitorPath)
    {
        var desktop = Create();
        try
        {
            desktop.GetWallpaper(monitorPath, out string path);
            return path ?? "";
        }
        finally { Marshal.ReleaseComObject(desktop); }
    }

    private const int PositionFill = 4, PositionSpan = 5;

    private static IDesktopWallpaper Create() =>
        (IDesktopWallpaper)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("C2CF3110-460E-4fc1-B9D0-8A1C0C9CC4BD"))!)!;

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo { public int Size; public NativeRect Bounds, Work; public uint Flags; }

    [DllImport("user32.dll")]
    private static extern nint MonitorFromRect(ref NativeRect rect, uint flags);

    [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfo(nint monitor, ref MonitorInfo info);

    // Kolejność metod musi odpowiadać shobjidl_core.h; dalsze metody nie są potrzebne.
    [ComImport, Guid("B92B56A9-8B55-4E14-9A89-0199BBB6F93B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IDesktopWallpaper
    {
        void SetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string monitorId, [MarshalAs(UnmanagedType.LPWStr)] string wallpaper);
        void GetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string monitorId, [MarshalAs(UnmanagedType.LPWStr)] out string wallpaper);
        void GetMonitorDevicePathAt(uint index, [MarshalAs(UnmanagedType.LPWStr)] out string monitorId);
        void GetMonitorDevicePathCount(out uint count);
        [PreserveSig] int GetMonitorRECT([MarshalAs(UnmanagedType.LPWStr)] string monitorId, out NativeRect rect);
        void SetBackgroundColor(uint color);
        void GetBackgroundColor(out uint color);
        void SetPosition(int position);
        void GetPosition(out int position);
    }
}
