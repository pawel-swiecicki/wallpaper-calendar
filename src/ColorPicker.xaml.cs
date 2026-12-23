using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace WallpaperCalendar;

/// <summary>Wynik wybieraka. Przezroczystość i rozmycie (w procentach) dotyczą tylko tła kalendarza.</summary>
public sealed record PickedColor(Color Color, int Transparency = 0, int Blur = 0);

/// <summary>Okno wyboru koloru z pipetą. Każdą zmianę zgłasza od razu, żeby było ją widać na podglądzie.</summary>
public partial class ColorPicker : Window
{
    private readonly Action<PickedColor> _changed;
    private Eyedropper? _eyedropper;
    private Color _color;
    // Odcień i nasycenie pamiętane są osobno, bo czerń i szarości ich nie mają.
    private double _hue, _saturation, _value;
    private bool _updating;

    /// <param name="backdrop">Czy pokazać przezroczystość i rozmycie.</param>
    public ColorPicker(string title, PickedColor initial, bool backdrop, Action<PickedColor> changed)
    {
        _changed = changed;
        _updating = true;
        InitializeComponent();
        Title = title;
        BackdropPanel.Visibility = backdrop ? Visibility.Visible : Visibility.Collapsed;
        TransparencySlider.Value = initial.Transparency;
        BlurSlider.Value = initial.Blur;
        _updating = false;

        SetColor(initial.Color, notify: false);
        Loaded += (_, _) => { ShowColor(); Shade.Focus(); };
        Closed += (_, _) => _eyedropper?.Dispose();
    }

    private void SetColor(Color color, bool notify = true)
    {
        _color = color;
        (double hue, double saturation, _value) = ToHsv(color);
        if (_value > 0) _saturation = saturation;
        if (_value > 0 && saturation > 0) _hue = hue;
        ShowColor();
        if (notify) Notify();
    }

    private void SetHsv(double hue, double saturation, double value)
    {
        _hue = Math.Clamp(hue, 0, 360);
        _saturation = Math.Clamp(saturation, 0, 1);
        _value = Math.Clamp(value, 0, 1);
        _color = FromHsv(_hue, _saturation, _value);
        ShowColor();
        Notify();
    }

    private void Notify() => _changed(new PickedColor(_color, (int)TransparencySlider.Value, (int)BlurSlider.Value));

    private void ShowColor()
    {
        _updating = true;
        HueFill.Background = new SolidColorBrush(FromHsv(_hue, 1, 1));
        Current.Background = new SolidColorBrush(_color);
        // Podczas pisania kod zostaje taki, jak go wpisano.
        if (!HexBox.IsKeyboardFocused) HexBox.Text = CalendarStyle.ToHex(_color);
        Canvas.SetLeft(ShadeThumb, _saturation * Shade.ActualWidth);
        Canvas.SetTop(ShadeThumb, (1 - _value) * Shade.ActualHeight);
        Canvas.SetLeft(HueThumb, _hue / 360 * Hue.ActualWidth);
        _updating = false;
    }

    private void OnAreaDown(object sender, MouseButtonEventArgs e)
    {
        var area = (UIElement)sender;
        area.Focus();
        area.CaptureMouse();
        PickFrom(area, e);
        e.Handled = true;
    }

    private void OnAreaMove(object sender, MouseEventArgs e)
    {
        if (((UIElement)sender).IsMouseCaptured) PickFrom((UIElement)sender, e);
    }

    private void OnAreaUp(object sender, MouseButtonEventArgs e) => ((UIElement)sender).ReleaseMouseCapture();

    private void PickFrom(UIElement area, MouseEventArgs e)
    {
        var point = e.GetPosition(area);
        double x = point.X / area.RenderSize.Width, y = point.Y / area.RenderSize.Height;
        if (area == Hue) SetHsv(x * 360, _saturation, _value);
        else SetHsv(_hue, x, 1 - y);
    }

    private void OnAreaKey(object sender, KeyEventArgs e)
    {
        int x = e.Key == Key.Right ? 1 : e.Key == Key.Left ? -1 : 0, y = e.Key == Key.Up ? 1 : e.Key == Key.Down ? -1 : 0;
        if (x == 0 && y == 0) return;
        if (sender == Hue) SetHsv(_hue + 3 * (x + y), _saturation, _value);
        else SetHsv(_hue, _saturation + 0.02 * x, _value + 0.02 * y);
        e.Handled = true;
    }

    private void OnHexChanged(object sender, TextChangedEventArgs e)
    {
        if (_updating || !Regex.IsMatch(HexBox.Text, "^#?[0-9a-fA-F]{6}$")) return;
        SetColor((Color)ColorConverter.ConvertFromString("#" + HexBox.Text.TrimStart('#')));
    }

    private void OnHexLostFocus(object sender, RoutedEventArgs e) => ShowColor();

    private void OnSliderChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!_updating) Notify();
    }

    private void OnEyedropper(object sender, RoutedEventArgs e)
    {
        if (_eyedropper != null) return;
        _eyedropper = new Eyedropper(color =>
        {
            _eyedropper = null;
            PickHint.Visibility = Visibility.Collapsed;
            if (color is { } picked) SetColor(picked);
        });
        PickHint.Visibility = Visibility.Visible;
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        // Klawiatura steruje wtedy tylko pipetą, więc Esc i Enter nie zamykają okna.
        if (_eyedropper == null) return;
        if (e.Key == Key.Escape) _eyedropper.Cancel();
        else if (e.Key == Key.Enter) _eyedropper.Pick();
        e.Handled = true;
    }

    private void OnAccept(object sender, RoutedEventArgs e) => DialogResult = true;

    private static (double Hue, double Saturation, double Value) ToHsv(Color color)
    {
        double r = color.R / 255.0, g = color.G / 255.0, b = color.B / 255.0;
        double max = Math.Max(r, Math.Max(g, b)), delta = max - Math.Min(r, Math.Min(g, b));
        if (delta == 0) return (0, 0, max);
        double hue = max == r ? (g - b) / delta : max == g ? (b - r) / delta + 2 : (r - g) / delta + 4;
        return ((hue * 60 + 360) % 360, delta / max, max);
    }

    private static Color FromHsv(double hue, double saturation, double value)
    {
        byte Channel(double n)
        {
            double k = (n + hue / 60) % 6;
            return (byte)Math.Round(255 * (value - value * saturation * Math.Clamp(Math.Min(k, 4 - k), 0, 1)));
        }
        return Color.FromRgb(Channel(5), Channel(3), Channel(1));
    }
}
