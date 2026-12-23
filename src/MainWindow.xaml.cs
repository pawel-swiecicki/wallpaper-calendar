using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;

namespace WallpaperCalendar;

public partial class MainWindow : Window
{
    private sealed record TemplateItem(CalendarTemplate Template, BitmapSource? Thumbnail)
    {
        public string Name => Template.Name;
        public override string ToString() => Name; // nazwa dla czytników ekranu
    }

    private sealed record MonitorItem(string Name, IReadOnlyList<Monitor> Monitors)
    {
        public override string ToString() => Name;
    }

    private const int PreviewSize = 1200, ThumbnailSize = 440;

    private string? _imagePath;
    private BitmapSource? _image;
    private bool _updating;
    private CalendarStyle _style;
    private (BitmapSource Image, Monitor Monitor, BitmapSource Result)? _background;
    private DispatcherOperation? _pendingPreview;
    // Miniatury odświeżają się po chwili bez zmian, żeby suwaki działały płynnie.
    private readonly DispatcherTimer _thumbnailTimer = new() { Interval = TimeSpan.FromMilliseconds(250) };

    public MainWindow()
    {
        InitializeComponent();
        var settings = WallpaperStore.LoadSettings();

        _updating = true;
        TemplateList.ItemsSource = CalendarTemplates.All.Select(t => new TemplateItem(t, null)).ToList();
        TemplateList.SelectedIndex = Math.Max(0, CalendarTemplates.All.ToList().FindIndex(t => t.Id == settings.TemplateId));
        DailyBox.IsChecked = settings.Daily;
        HolidaysBox.IsChecked = settings.MarkHolidays;
        HolidayListBox.IsChecked = settings.ListHolidays;
        _style = settings.Style ?? new CalendarStyle();
        ShowStyle();
        LoadMonitors();
        _updating = false;

        _thumbnailTimer.Tick += (_, _) => UpdatePreview();

        if (File.Exists(settings.ImagePath)) Loaded += async (_, _) => await OpenImage(settings.ImagePath);
    }

    private void LoadMonitors()
    {
        var monitors = Desktop.GetMonitors();
        var items = monitors.Select((m, i) =>
            new MonitorItem($"Ekran {i + 1}: {m.Width} × {m.Height}{(m.IsPrimary ? " (główny)" : "")}", [m])).ToList();
        if (monitors.Count > 1) items.Insert(0, new MonitorItem("Wszystkie ekrany", monitors));
        MonitorBox.ItemsSource = items;
        MonitorBox.SelectedIndex = 0;
    }

    private async void OnChoose(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Wybierz obraz tapety",
            Filter = "Obrazy|*.jpg;*.jpeg;*.png;*.bmp;*.gif;*.tif;*.tiff;*.webp;*.heic;*.avif|Wszystkie pliki|*.*",
        };
        if (dialog.ShowDialog(this) == true) await OpenImage(dialog.FileName);
    }

    private async void OnDrop(object sender, DragEventArgs e)
    {
        if (ChooseButton.IsEnabled && e.Data.GetData(DataFormats.FileDrop) is string[] { Length: > 0 } files)
            await OpenImage(files[0]);
    }

    private async Task OpenImage(string path)
    {
        if (WallpaperStore.Contains(path))
        {
            StatusText.Text = "Ten obraz ma już narysowany kalendarz. Wybierz oryginalną tapetę.";
            return;
        }

        await RunBusy("Wczytuję obraz…", "Nie udało się otworzyć obrazu", async () =>
        {
            _image = await Task.Run(() => WallpaperRenderer.Load(path));
            _imagePath = path;
            FileText.Text = path;
            FileText.ToolTip = path;
            UpdatePreview();
            return "";
        });
    }

    private void OnOptionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_updating && _image != null) UpdatePreview(thumbnails: sender == MonitorBox);
    }

    private void OnCalendarOptionChanged(object sender, RoutedEventArgs e)
    {
        if (!_updating) UpdatePreview();
    }

    private void OnChooseColor(object sender, RoutedEventArgs e)
    {
        Color? Choose(Color current) => ColorDialog.Show(this, current);

        if (sender == TextButton && Choose(_style.TextColor) is { } text)
            _style = _style with { Text = CalendarStyle.ToHex(text) };
        else if (sender == HolidayButton && Choose(_style.HolidayColor) is { } holiday)
            _style = _style with { Holiday = CalendarStyle.ToHex(holiday) };
        else if (sender == SaturdayButton && Choose(_style.SaturdayColor) is { } saturday)
            _style = _style with { Saturday = CalendarStyle.ToHex(saturday) };
        else if (sender == BackgroundButton && Choose(_style.BackgroundColor) is { } background)
            _style = _style with { Background = CalendarStyle.ToHex(background) };
        else return;

        ShowStyle();
        UpdatePreview();
    }

    private void OnResetStyle(object sender, RoutedEventArgs e)
    {
        _style = new CalendarStyle();
        ShowStyle();
        UpdatePreview();
    }

    private void OnStyleSliderChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_updating || !IsInitialized) return;
        _style = _style with { Transparency = (int)TransparencySlider.Value, Blur = (int)BlurSlider.Value };

        // Podczas przeciągania rysowany jest tylko najnowszy stan.
        if (_pendingPreview is not { Status: DispatcherOperationStatus.Pending })
            _pendingPreview = Dispatcher.BeginInvoke(DispatcherPriority.Background, () => UpdatePreview(thumbnails: false));
        _thumbnailTimer.Stop();
        _thumbnailTimer.Start();
    }

    /// <summary>Pokazuje bieżący wygląd na przyciskach i suwakach.</summary>
    private void ShowStyle()
    {
        bool updating = _updating;
        _updating = true;
        TextSwatch.Background = new SolidColorBrush(_style.TextColor);
        HolidaySwatch.Background = new SolidColorBrush(_style.HolidayColor);
        SaturdaySwatch.Background = new SolidColorBrush(_style.SaturdayColor);
        BackgroundSwatch.Background = new SolidColorBrush(_style.BackgroundColor);
        TransparencySlider.Value = _style.Transparency;
        BlurSlider.Value = _style.Blur;
        _updating = updating;
    }

    private ScreenSettings ReadScreenSettings(CalendarTemplate template) => new(_imagePath ?? "", template.Id,
        DailyBox.IsChecked == true, HolidaysBox.IsChecked == true, HolidayListBox.IsChecked == true, _style);

    private void UpdatePreview(bool thumbnails = true)
    {
        if (_image == null || MonitorBox.SelectedItem is not MonitorItem { Monitors.Count: > 0 } target) return;
        var monitor = target.Monitors.FirstOrDefault(m => m.IsPrimary) ?? target.Monitors[0];

        // Podgląd i miniatury powstają z pomniejszonego tła, a nie za każdym razem z pełnego zdjęcia.
        if (_background is not { } cached || cached.Image != _image || cached.Monitor != monitor)
            _background = cached = (_image, monitor, RenderScaled(_image, null, monitor, PreviewSize));

        if (thumbnails)
        {
            _thumbnailTimer.Stop();
            var background = RenderScaled(cached.Result, null, monitor, ThumbnailSize);
            int selected = TemplateList.SelectedIndex;
            _updating = true;
            TemplateList.ItemsSource = CalendarTemplates.All
                .Select(t => new TemplateItem(t, RenderScaled(background, t, monitor, ThumbnailSize))).ToList();
            TemplateList.SelectedIndex = selected;
            _updating = false;
        }

        if (TemplateList.SelectedItem is TemplateItem item)
            Preview.Source = RenderScaled(cached.Result, item.Template, monitor, PreviewSize);
        StatusText.Text = "";
    }

    private BitmapSource RenderScaled(BitmapSource image, CalendarTemplate? template, Monitor monitor, int longerSide)
    {
        var options = template == null ? new CalendarOptions() : ReadScreenSettings(template).ToOptions();
        double scale = (double)longerSide / Math.Max(monitor.Width, monitor.Height);
        var area = monitor.WorkArea;
        area.Scale(scale, scale);
        return WallpaperRenderer.Render(image, template,
            (int)Math.Round(monitor.Width * scale), (int)Math.Round(monitor.Height * scale), area, DateTime.Today, options);
    }

    private async void OnApply(object sender, RoutedEventArgs e)
    {
        if (_image is not { } image || TemplateList.SelectedItem is not TemplateItem item
            || MonitorBox.SelectedItem is not MonitorItem target) return;

        await RunBusy("Ustawiam tapetę…", "Nie udało się ustawić tapety", async () =>
        {
            var screen = ReadScreenSettings(item.Template);
            await Task.Run(() => WallpaperStore.Apply(target.Monitors, image, item.Template, screen));
            return "Gotowe, tapeta ustawiona.";
        });
    }

    /// <summary>Blokuje okno na czas pracy i pokazuje wynik albo błąd w pasku stanu.</summary>
    private async Task RunBusy(string progress, string failure, Func<Task<string>> work)
    {
        StatusText.Text = progress;
        SetBusy(true);
        try { StatusText.Text = await work(); }
        catch (Exception ex) { StatusText.Text = $"{failure}: {ex.Message}"; }
        finally { SetBusy(false); }
    }

    private void SetBusy(bool busy)
    {
        ChooseButton.IsEnabled = TemplateList.IsEnabled = MonitorBox.IsEnabled = DailyBox.IsEnabled =
            HolidaysBox.IsEnabled = HolidayListBox.IsEnabled = StylePanel.IsEnabled = !busy;
        ApplyButton.IsEnabled = !busy && _image != null;
        Cursor = busy ? Cursors.Wait : null;
    }
}
