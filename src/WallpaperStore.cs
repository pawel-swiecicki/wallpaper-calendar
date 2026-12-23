using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Windows.Media.Imaging;

namespace WallpaperCalendar;

/// <summary>Z czego powstała tapeta ekranu i czy odświeżać ją codziennie.</summary>
public sealed record ScreenSettings(string ImagePath, string TemplateId, bool Daily,
    bool MarkHolidays = false, bool ListHolidays = false, CalendarStyle? Style = null)
{
    // Bez codziennego odświeżania zaznaczenie dnia nazajutrz byłoby błędne.
    public CalendarOptions ToOptions() => new(MarkToday: Daily, MarkHolidays, ListHolidays, Style);
}

/// <param name="ImagePath">Ostatnio użyty obraz.</param>
/// <param name="Screens">Ustawienia ekranów według ich ścieżek systemowych.</param>
public sealed record Settings(
    string? ImagePath = null, string? TemplateId = null, bool Daily = true,
    bool MarkHolidays = true, bool ListHolidays = false, Dictionary<string, ScreenSettings>? Screens = null,
    CalendarStyle? Style = null);

/// <summary>
/// Folder aplikacji z ustawieniami i wygenerowanymi tapetami. To nie %TEMP%, bo czyszczenie dysku
/// usunęłoby plik, z którego Windows nadal korzysta.
/// </summary>
public static class WallpaperStore
{
    private static readonly string Folder =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "KalendarzNaTapecie");
    private static readonly string SettingsFile = Path.Combine(Folder, "ustawienia.json");

    public static bool Contains(string path) =>
        path.Length > 0 && string.Equals(Path.GetDirectoryName(Path.GetFullPath(path)), Folder, StringComparison.OrdinalIgnoreCase);

    /// <summary>Rysuje i ustawia tapetę na podanych ekranach, zapamiętuje wybór i włącza lub wyłącza zadanie systemowe.</summary>
    public static void Apply(IReadOnlyList<Monitor> monitors, BitmapSource image, CalendarTemplate template, ScreenSettings screen)
    {
        var screens = LoadSettings().Screens ?? [];
        foreach (var monitor in monitors)
        {
            Apply(monitor, image, template, screen.ToOptions());
            screens[monitor.DevicePath] = screen;
        }
        SaveSettings(new Settings(screen.ImagePath, screen.TemplateId, screen.Daily,
            screen.MarkHolidays, screen.ListHolidays, screens, screen.Style));

        if (screens.Values.Any(s => s.Daily)) DailyTask.Register();
        else DailyTask.Unregister();
    }

    /// <summary>Odświeża tapety z włączonym odświeżaniem. Pomija ekrany, na których ktoś ustawił już inną tapetę.</summary>
    public static void Refresh()
    {
        var screens = LoadSettings().Screens ?? [];
        var errors = new List<string>();
        foreach (var monitor in Desktop.GetMonitors())
        {
            if (!screens.TryGetValue(monitor.DevicePath, out var screen) || !screen.Daily) continue;
            try
            {
                if (!Contains(Desktop.GetWallpaper(monitor.DevicePath))) continue;
                var template = CalendarTemplates.All.FirstOrDefault(t => t.Id == screen.TemplateId) ?? CalendarTemplates.All[0];
                Apply(monitor, WallpaperRenderer.Load(screen.ImagePath), template, screen.ToOptions());
            }
            catch (Exception e) { errors.Add($"{screen.ImagePath}: {e.Message}"); } // pozostałe ekrany mają się odświeżyć
        }
        if (errors.Count > 0) throw new InvalidOperationException(string.Join(Environment.NewLine, errors));
    }

    /// <summary>Zostawia ślad po nieudanym odświeżeniu, bo działa ono bez okna.</summary>
    public static void LogError(Exception error)
    {
        Directory.CreateDirectory(Folder);
        File.WriteAllText(Path.Combine(Folder, "ostatni-blad.txt"), $"{DateTime.Now:yyyy-MM-dd HH:mm}{Environment.NewLine}{error}");
    }

    /// <summary>Zapisuje obraz, ustawia go na ekranie i usuwa poprzedni plik tego ekranu.</summary>
    private static void Apply(Monitor monitor, BitmapSource source, CalendarTemplate template, CalendarOptions options)
    {
        var image = WallpaperRenderer.Render(source, template, monitor.Width, monitor.Height, monitor.WorkArea, DateTime.Today, options);
        Directory.CreateDirectory(Folder);
        string key = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(monitor.DevicePath)))[..8];
        // Nowa nazwa za każdym razem: przy tej samej ścieżce Windows potrafi pokazać stary obraz.
        string file = Path.Combine(Folder, $"tapeta-{key}-{DateTime.Now:yyyyMMddHHmmssfff}.png");
        WallpaperRenderer.SavePng(image, file);
        Desktop.SetWallpaper(monitor.DevicePath, file);

        foreach (string old in Directory.GetFiles(Folder, $"tapeta-{key}-*.png"))
        {
            if (old == file) continue;
            try { File.Delete(old); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } // usunie go następne ustawienie
        }
    }

    public static Settings LoadSettings()
    {
        try { return JsonSerializer.Deserialize<Settings>(File.ReadAllText(SettingsFile)) ?? new Settings(); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException) { return new Settings(); }
    }

    private static void SaveSettings(Settings settings)
    {
        Directory.CreateDirectory(Folder);
        File.WriteAllText(SettingsFile, JsonSerializer.Serialize(settings));
    }
}
