using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace WallpaperCalendar;

/// <summary>
/// Pobiera kolor z dowolnego miejsca na ekranie. Przy kursorze pokazuje lupę, a kliknięcie przechwytuje,
/// żeby nie trafiło do programu pod kursorem.
/// </summary>
public sealed class Eyedropper : IDisposable
{
    private const int Pixels = 11, Zoom = 12; // lupa: 11 × 11 pikseli ekranu, każdy powiększony 12 razy

    private readonly Action<Color?> _done;
    private readonly HookProc _hookProc; // pole, żeby odśmiecanie nie usunęło funkcji używanej przez system
    private readonly nint _hook;
    private readonly DispatcherTimer _timer;
    private readonly Image _image = new() { Width = Pixels * Zoom, Height = Pixels * Zoom };
    private readonly TextBlock _code = new() { Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, Margin = new(0, 5, 0, 5) };
    private readonly Window _loupe;
    private Color? _picked;
    private bool _finished;

    /// <param name="done">Dostaje wybrany kolor albo null po przerwaniu.</param>
    public Eyedropper(Action<Color?> done)
    {
        _done = done;
        RenderOptions.SetBitmapScalingMode(_image, BitmapScalingMode.NearestNeighbor);
        _loupe = CreateLoupe();
        _hookProc = OnMouse;
        _hook = SetWindowsHookEx(MouseHook, _hookProc, GetModuleHandle(null), 0);
        if (_hook == 0) throw new Win32Exception();

        Mouse.OverrideCursor = Cursors.Cross;
        _timer = new DispatcherTimer(TimeSpan.FromMilliseconds(16), DispatcherPriority.Render, (_, _) => UpdateLoupe(), _loupe.Dispatcher);
        UpdateLoupe();
        _loupe.Show();
        UpdateLoupe();
    }

    /// <summary>Wybiera kolor spod kursora.</summary>
    public void Pick() => Finish(ColorAtCursor());

    public void Cancel() => Finish(null);

    public void Dispose() => Stop();

    private void Finish(Color? color)
    {
        if (_finished) return;
        Stop();
        _done(color);
    }

    private void Stop()
    {
        if (_finished) return;
        _finished = true;
        UnhookWindowsHookEx(_hook);
        _timer.Stop();
        _loupe.Close();
        Mouse.OverrideCursor = null;
    }

    private nint OnMouse(int code, nint message, nint data)
    {
        if (code < 0) return CallNextHookEx(0, code, message, data);
        switch ((int)message)
        {
            case LeftDown:
                _picked = ColorAtCursor();
                return 1;
            // Koniec dopiero po puszczeniu przycisku, inaczej puszczenie trafiłoby do programu pod kursorem.
            case LeftUp when _picked != null:
                _loupe.Dispatcher.BeginInvoke(() => Finish(_picked));
                return 1;
            case RightDown:
                return 1;
            case RightUp:
                _loupe.Dispatcher.BeginInvoke(Cancel);
                return 1;
            default:
                return CallNextHookEx(0, code, message, data);
        }
    }

    private static Color ColorAtCursor()
    {
        GetCursorPos(out var cursor);
        return CenterOf(Capture(cursor));
    }

    private static Color CenterOf(BitmapSource pixels)
    {
        var center = new byte[4];
        pixels.CopyPixels(new Int32Rect(Pixels / 2, Pixels / 2, 1, 1), center, 4, 0);
        return Color.FromRgb(center[2], center[1], center[0]);
    }

    /// <summary>Kopiuje z ekranu piksele wokół podanego punktu.</summary>
    private static BitmapSource Capture(NativePoint center)
    {
        nint screen = GetDC(0), memory = CreateCompatibleDC(screen), bitmap = CreateCompatibleBitmap(screen, Pixels, Pixels);
        nint previous = SelectObject(memory, bitmap);
        try
        {
            BitBlt(memory, 0, 0, Pixels, Pixels, screen, center.X - Pixels / 2, center.Y - Pixels / 2, SourceCopy);
            SelectObject(memory, previous);
            var source = Imaging.CreateBitmapSourceFromHBitmap(bitmap, 0, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            return new FormatConvertedBitmap(source, PixelFormats.Bgr32, null, 0);
        }
        finally
        {
            DeleteObject(bitmap);
            DeleteDC(memory);
            ReleaseDC(0, screen);
        }
    }

    private Window CreateLoupe()
    {
        var marker = new Rectangle { Width = Zoom + 4, Height = Zoom + 4, Stroke = Brushes.White, StrokeThickness = 2 };
        var outline = new Rectangle { Width = Zoom + 6, Height = Zoom + 6, Stroke = Brushes.Black, StrokeThickness = 1 };
        var window = new Window
        {
            WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, AllowsTransparency = true, Background = Brushes.Transparent,
            SizeToContent = SizeToContent.WidthAndHeight, Topmost = true, ShowInTaskbar = false, ShowActivated = false, IsHitTestVisible = false,
            Content = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(0x20, 0x20, 0x20)), BorderBrush = Brushes.Gray, BorderThickness = new(1),
                Child = new StackPanel { Children = { new Grid { Children = { _image, marker, outline } }, _code } },
            },
        };
        window.SourceInitialized += (_, _) =>
        {
            nint handle = new WindowInteropHelper(window).Handle;
            SetWindowLong(handle, ExtendedStyle, GetWindowLong(handle, ExtendedStyle) | ClickThrough | NoActivate | ToolWindow);
        };
        return window;
    }

    private void UpdateLoupe()
    {
        GetCursorPos(out var cursor);
        var pixels = Capture(cursor);
        _image.Source = pixels;
        _code.Text = CalendarStyle.ToHex(CenterOf(pixels));

        nint handle = new WindowInteropHelper(_loupe).Handle;
        if (handle == 0) return;
        // Lupa stoi obok kursora, a przy krawędzi ekranu przechodzi na drugą stronę, więc nigdy nie widać jej w niej samej.
        GetWindowRect(handle, out var size);
        int width = size.Right - size.Left, height = size.Bottom - size.Top, gap = 24;
        var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        GetMonitorInfo(MonitorFromPoint(cursor, 2), ref info);
        int x = cursor.X + gap + width > info.Bounds.Right ? cursor.X - gap - width : cursor.X + gap;
        int y = cursor.Y + gap + height > info.Bounds.Bottom ? cursor.Y - gap - height : cursor.Y + gap;
        SetWindowPos(handle, -1, x, y, 0, 0, KeepSize | KeepInactive);
    }

    private const int MouseHook = 14, LeftDown = 0x201, LeftUp = 0x202, RightDown = 0x204, RightUp = 0x205;
    private const int ExtendedStyle = -20, ClickThrough = 0x20, ToolWindow = 0x80, NoActivate = 0x8000000;
    private const int SourceCopy = 0xCC0020;
    private const uint KeepSize = 0x1, KeepInactive = 0x10;

    private delegate nint HookProc(int code, nint message, nint data);

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint { public int X, Y; }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo { public int Size; public NativeRect Bounds, Work; public uint Flags; }

    [DllImport("user32.dll", EntryPoint = "SetWindowsHookExW", SetLastError = true)]
    private static extern nint SetWindowsHookEx(int type, HookProc proc, nint module, uint thread);
    [DllImport("user32.dll")] private static extern bool UnhookWindowsHookEx(nint hook);
    [DllImport("user32.dll")] private static extern nint CallNextHookEx(nint hook, int code, nint message, nint data);
    [DllImport("kernel32.dll", EntryPoint = "GetModuleHandleW", CharSet = CharSet.Unicode)] private static extern nint GetModuleHandle(string? name);
    [DllImport("user32.dll")] private static extern bool GetCursorPos(out NativePoint point);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(nint window, out NativeRect rect);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(nint window, nint after, int x, int y, int width, int height, uint flags);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] private static extern int GetWindowLong(nint window, int index);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongW")] private static extern int SetWindowLong(nint window, int index, int value);
    [DllImport("user32.dll")] private static extern nint MonitorFromPoint(NativePoint point, uint flags);
    [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW")] private static extern bool GetMonitorInfo(nint monitor, ref MonitorInfo info);
    [DllImport("user32.dll")] private static extern nint GetDC(nint window);
    [DllImport("user32.dll")] private static extern int ReleaseDC(nint window, nint dc);
    [DllImport("gdi32.dll")] private static extern nint CreateCompatibleDC(nint dc);
    [DllImport("gdi32.dll")] private static extern nint CreateCompatibleBitmap(nint dc, int width, int height);
    [DllImport("gdi32.dll")] private static extern nint SelectObject(nint dc, nint item);
    [DllImport("gdi32.dll")] private static extern bool BitBlt(nint target, int x, int y, int width, int height, nint source, int sourceX, int sourceY, int operation);
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(nint item);
    [DllImport("gdi32.dll")] private static extern bool DeleteDC(nint dc);
}
