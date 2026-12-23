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

        var target = new Rect((width - w) / 2, (height - h) / 2, w, h);
        double blur = (options.Style ?? new CalendarStyle()).BlurAmount;
        // Promień zależy od rozmiaru ekranu, więc podgląd wygląda tak samo jak tapeta.
        var blurred = template == null || blur == 0 ? null : Blur(image, target, width, height, blur * 40 * Math.Min(width, height) / 1080);

        var visual = new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(visual, BitmapScalingMode.HighQuality);
        using (var dc = visual.RenderOpen())
        {
            // Czarny spód na wypadek przezroczystego PNG.
            dc.DrawRectangle(Brushes.Black, null, new Rect(0, 0, width, height));
            dc.DrawImage(image, target);
            template?.Draw(new CalendarCanvas(dc, new Size(width, height), workArea, today, options, blurred));
        }

        var result = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        result.Render(visual);
        result.Freeze();
        return result;
    }

    /// <summary>Rozmywa wykadrowany obraz metodą Gaussa. Zwraca pędzel, który pokrywa cały ekran.</summary>
    private static ImageBrush Blur(BitmapSource image, Rect target, int width, int height, double sigma)
    {
        // Mocne rozmycie liczone jest na pomniejszonym obrazie: wynik jest ten sam, a praca dużo krótsza.
        double shrink = Math.Max(1, sigma / 2);
        int w = Math.Max(1, (int)Math.Ceiling(width / shrink)), h = Math.Max(1, (int)Math.Ceiling(height / shrink));
        double sx = (double)w / width, sy = (double)h / height;
        sigma *= sx;

        var visual = new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(visual, BitmapScalingMode.HighQuality);
        using (var dc = visual.RenderOpen())
        {
            dc.DrawRectangle(Brushes.Black, null, new Rect(0, 0, w, h));
            dc.DrawImage(image, new Rect(target.X * sx, target.Y * sy, target.Width * sx, target.Height * sy));
        }
        var small = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
        small.Render(visual);
        var pixels = new byte[w * h * 4];
        small.CopyPixels(pixels, w * 4, 0);

        int radius = (int)Math.Ceiling(sigma * 3);
        var kernel = Enumerable.Range(-radius, 2 * radius + 1).Select(i => (float)Math.Exp(-i * i / (2 * sigma * sigma))).ToArray();
        float sum = kernel.Sum();
        for (int i = 0; i < kernel.Length; i++) kernel[i] /= sum;

        pixels = BlurRows(pixels, w, h, kernel); // każde przejście zamienia wiersze z kolumnami
        pixels = BlurRows(pixels, h, w, kernel);

        var result = BitmapSource.Create(w, h, 96, 96, PixelFormats.Pbgra32, null, pixels, w * 4);
        var brush = new ImageBrush(result) { ViewportUnits = BrushMappingMode.Absolute, Viewport = new Rect(0, 0, width, height), Stretch = Stretch.Fill };
        brush.Freeze();
        return brush;
    }

    private static byte[] BlurRows(byte[] source, int width, int height, float[] kernel)
    {
        var result = new byte[source.Length];
        int radius = kernel.Length / 2;
        Parallel.For(0, height, y =>
        {
            for (int x = 0; x < width; x++)
            {
                float b = 0, g = 0, r = 0;
                for (int k = 0; k < kernel.Length; k++)
                {
                    int i = (y * width + Math.Clamp(x + k - radius, 0, width - 1)) * 4;
                    b += source[i] * kernel[k];
                    g += source[i + 1] * kernel[k];
                    r += source[i + 2] * kernel[k];
                }
                int o = (x * height + y) * 4;
                result[o] = (byte)(b + 0.5f);
                result[o + 1] = (byte)(g + 0.5f);
                result[o + 2] = (byte)(r + 0.5f);
                result[o + 3] = 255;
            }
        });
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
