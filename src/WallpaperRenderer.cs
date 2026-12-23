using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace WallpaperCalendar;

public static class WallpaperRenderer
{
    /// <summary>Wczytuje obraz do pamięci (plik nie zostaje zablokowany) i obraca go zgodnie z EXIF.</summary>
    public static BitmapSource Load(string path)
    {
        using var stream = File.OpenRead(path);
        var frame = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];

        // Ujednolicone 96 DPI: rozmiar obrazu w jednostkach WPF równa się liczbie pikseli.
        BitmapSource image = new FormatConvertedBitmap(frame, PixelFormats.Pbgra32, null, 0);
        Transform? orientation = ReadOrientation(frame) switch
        {
            3 => new RotateTransform(180),
            6 => new RotateTransform(90),
            8 => new RotateTransform(270),
            _ => null,
        };
        if (orientation != null) image = new TransformedBitmap(image, orientation);

        image = new CachedBitmap(image, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        image.Freeze();
        return image;
    }

    private static int ReadOrientation(BitmapFrame frame)
    {
        try
        {
            return (frame.Metadata as BitmapMetadata)?.GetQuery("System.Photo.Orientation") is ushort value ? value : 1;
        }
        catch (Exception e) when (e is NotSupportedException or InvalidOperationException or ArgumentException or IOException)
        {
            return 1; // format bez metadanych
        }
    }

    /// <summary>Kadruje obraz do rozmiaru ekranu i rysuje na nim kalendarz. Bez szablonu powstaje samo tło.</summary>
    /// <param name="workArea">Obszar bez paska zadań, w pikselach obrazu wynikowego.</param>
    public static BitmapSource Render(BitmapSource image, CalendarTemplate? template, int width, int height, Rect workArea,
        DateTime today, CalendarOptions options)
    {
        double scale = Math.Max((double)width / image.PixelWidth, (double)height / image.PixelHeight);
        double w = image.PixelWidth * scale, h = image.PixelHeight * scale;

        var visual = new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(visual, BitmapScalingMode.HighQuality);
        using (var dc = visual.RenderOpen())
        {
            // Czarny spód na wypadek przezroczystego PNG.
            dc.DrawRectangle(Brushes.Black, null, new Rect(0, 0, width, height));
            dc.DrawImage(image, new Rect((width - w) / 2, (height - h) / 2, w, h));
            template?.Draw(new CalendarCanvas(dc, new Size(width, height), workArea, today, options));
        }

        var result = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        result.Render(visual);
        result.Freeze();
        return result;
    }

    public static void SavePng(BitmapSource image, string path)
    {
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image));
        using var stream = File.Create(path);
        encoder.Save(stream);
    }
}
