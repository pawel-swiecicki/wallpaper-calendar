using System.Text.Json.Serialization;
using System.Windows.Media;

namespace WallpaperCalendar;

/// <summary>Wygląd kalendarza. Kolory są zapisane jako #RRGGBB, a przezroczystość i rozmycie tła w procentach.</summary>
public sealed record CalendarStyle(
    string Text = CalendarStyle.DefaultText, string Holiday = CalendarStyle.DefaultHoliday,
    string Saturday = CalendarStyle.DefaultSaturday, string Background = CalendarStyle.DefaultBackground,
    int Transparency = 40, int Blur = 0)
{
    private const string DefaultText = "#FFFFFF", DefaultHoliday = "#FF9A8A", DefaultSaturday = "#CDCED0", DefaultBackground = "#10141C";

    [JsonIgnore] public Color TextColor => Parse(Text, DefaultText);
    [JsonIgnore] public Color HolidayColor => Parse(Holiday, DefaultHoliday);
    [JsonIgnore] public Color SaturdayColor => Parse(Saturday, DefaultSaturday);
    [JsonIgnore] public Color BackgroundColor => Parse(Background, DefaultBackground);
    /// <summary>Krycie tła od 0 do 1.</summary>
    [JsonIgnore] public double Opacity => 1 - Math.Clamp(Transparency, 0, 100) / 100.0;
    /// <summary>Siła rozmycia od 0 do 1.</summary>
    [JsonIgnore] public double BlurAmount => Math.Clamp(Blur, 0, 100) / 100.0;

    public static string ToHex(Color color) => $"#{color.R:X2}{color.G:X2}{color.B:X2}";

    // Plik ustawień można zmienić ręcznie, więc błędny kolor zastępuje domyślny.
    private static Color Parse(string? value, string fallback)
    {
        try
        {
            if (ColorConverter.ConvertFromString(value) is Color color) return Color.FromRgb(color.R, color.G, color.B);
        }
        catch (Exception e) when (e is FormatException or NotSupportedException) { }
        return (Color)ColorConverter.ConvertFromString(fallback);
    }
}
