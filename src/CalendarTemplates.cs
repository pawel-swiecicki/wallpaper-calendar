using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace WallpaperCalendar;

/// <summary>Szablon: nazwa oraz funkcja rysująca kalendarz w podanym obszarze ekranu (bez paska zadań).</summary>
public sealed record CalendarTemplate(string Id, string Name, Action<CalendarCanvas> Draw);

/// <summary>Co kalendarz ma dodatkowo pokazywać.</summary>
public sealed record CalendarOptions(bool MarkToday = false, bool MarkHolidays = false, bool ListHolidays = false,
    CalendarStyle? Style = null);

public static class CalendarTemplates
{
    // Nowy szablon = nowa pozycja na tej liście i metoda rysująca.
    public static readonly IReadOnlyList<CalendarTemplate> All =
    [
        new("karta", "Karta w prawym dolnym rogu", Card),
        new("panel", "Panel z prawej strony", SidePanel),
        new("pasek", "Pasek dni na dole", Strip),
        new("srodek", "Duży na środku", Center),
        new("rog", "Lekki w lewym górnym rogu", Corner),
        new("kolumna", "Kolumna dni po lewej", Column),
        new("trzy", "Trzy miesiące na dole", ThreeMonths),
        new("rok", "Cały rok", FullYear),
    ];

    private static void Card(CalendarCanvas c)
    {
        double u = c.Unit, cell = 50 * u, pad = 30 * u, title = 62 * u;
        double w = 7 * cell + 2 * pad;
        double grid = c.GridHeight(42 * u), list = c.HolidayListHeight(26 * u, 14 * u);
        double h = title + grid + list + 2 * pad;
        double x = c.Area.Right - w - 40 * u, y = c.Area.Bottom - h - 40 * u;

        c.Panel(new Rect(x, y, w, h), 22 * u);
        c.Text(c.MonthName, 28 * u, FontWeights.SemiBold, c.TextBrush, x + pad + 12 * u, y + pad + 16 * u, TextAlignment.Left);
        c.Text(c.Year, 28 * u, FontWeights.Light, c.Muted, x + w - pad - 12 * u, y + pad + 16 * u, TextAlignment.Right);
        c.Grid(x + pad, y + pad + title, cell, 42 * u, 19 * u);
        c.HolidayList(x + pad + 12 * u, y + pad + title + grid + 14 * u, 26 * u, 16 * u);
    }

    private static void SidePanel(CalendarCanvas c)
    {
        double u = c.Unit, cell = 54 * u, w = 7 * cell + 90 * u;
        double x = c.Area.Right - w, cx = x + w / 2;
        double gridH = c.GridHeight(54 * u), blockH = 250 * u + gridH + c.HolidayListHeight(32 * u, 30 * u);
        double y = c.Area.Top + (c.Area.Height - blockH) / 2;

        // Panel sięga do krawędzi obrazu, także pod paskiem zadań.
        c.Panel(new Rect(x, 0, c.Size.Width - x, c.Size.Height), 0);
        c.Text(c.MonthNumber, 150 * u, FontWeights.Light, c.TextBrush, cx, y + 75 * u, TextAlignment.Center);
        c.Text($"{c.MonthName} {c.Year}", 27 * u, FontWeights.Normal, c.Muted, cx, y + 180 * u, TextAlignment.Center);
        c.Grid(cx - 3.5 * cell, y + 250 * u, cell, 54 * u, 21 * u);
        c.HolidayList(cx - 3.5 * cell + 14 * u, y + 280 * u + gridH, 32 * u, 18 * u);
    }

    private static void Strip(CalendarCanvas c)
    {
        double u = c.Unit, w = c.Area.Width * 0.92, cell = w / c.Days;
        double x = c.Area.Left + (c.Area.Width - w) / 2, list = c.HolidayListHeight(0, 40 * u);
        double bottom = c.Area.Bottom - 34 * u - list;
        double number = Math.Min(24 * u, cell * 0.5), label = Math.Min(14 * u, cell * 0.36);

        c.Shade(new Rect(0, bottom - 300 * u, c.Size.Width, c.Size.Height - bottom + 300 * u));
        c.Text($"{c.MonthName} {c.Year}", 42 * u, FontWeights.Light, c.TextBrush, x + cell * 0.25, bottom - 122 * u, TextAlignment.Left);
        for (int day = 1; day <= c.Days; day++)
        {
            double cx = x + (day - 0.5) * cell;
            c.Text(c.WeekdayName(day), label, FontWeights.Normal, c.LabelBrush(day), cx, bottom - 56 * u, TextAlignment.Center);
            c.Day(day, number, cx, bottom - 26 * u, TextAlignment.Center);
        }
        // Pasek jest niski i szeroki, więc święta stoją w jednym wierszu.
        c.HolidayRow(x + cell * 0.25, bottom + 22 * u, 17 * u, 34 * u);
    }

    private static void Center(CalendarCanvas c)
    {
        double u = c.Unit, cell = 104 * u, row = 76 * u;
        double gridH = c.GridHeight(row), h = 150 * u + gridH + c.HolidayListHeight(42 * u, 24 * u);
        double cx = c.Area.Left + c.Area.Width / 2, y = c.Area.Top + (c.Area.Height - h) / 2;

        c.Dim();
        c.Text($"{c.MonthName} {c.Year}", 72 * u, FontWeights.Light, c.TextBrush, cx, y + 45 * u, TextAlignment.Center);
        c.Grid(cx - 3.5 * cell, y + 150 * u, cell, row, 34 * u);
        c.HolidayList(cx - 3.5 * cell + 30 * u, y + 174 * u + gridH, 42 * u, 24 * u);
    }

    private static void Corner(CalendarCanvas c)
    {
        double u = c.Unit, cell = 46 * u, x = c.Area.Left + 56 * u, y = c.Area.Top + 50 * u;

        double grid = c.GridHeight(38 * u), list = c.HolidayListHeight(28 * u, 14 * u);
        c.CornerShade(1050 * u, 760 * u + 1.5 * list);
        c.Text(c.MonthName, 52 * u, FontWeights.Light, c.TextBrush, x, y + 32 * u, TextAlignment.Left);
        c.Text(c.Year, 20 * u, FontWeights.Normal, c.Muted, x + 2 * u, y + 82 * u, TextAlignment.Left);
        c.Grid(x - 12 * u, y + 120 * u, cell, 38 * u, 18 * u);
        c.HolidayList(x, y + 134 * u + grid, 28 * u, 17 * u);
    }

    private static void Column(CalendarCanvas c)
    {
        // Tu nazwy świąt stoją obok dni, bo kolumna zajmuje całą wysokość ekranu.
        bool list = c.HolidayListHeight(1, 0) > 0;
        double u = c.Unit, w = (list ? 400 : 210) * u, x = c.Area.Left + 40 * u;
        double top = c.Area.Top + 40 * u, h = c.Area.Height - 80 * u, title = 92 * u;
        double row = (h - title - 20 * u) / c.Days, size = Math.Min(20 * u, row * 0.68);

        c.Panel(new Rect(x, top, w, h), 22 * u);
        c.Text(c.MonthName, 27 * u, FontWeights.SemiBold, c.TextBrush, x + 28 * u, top + 38 * u, TextAlignment.Left);
        c.Text(c.Year, 17 * u, FontWeights.Normal, c.Muted, x + 28 * u, top + 68 * u, TextAlignment.Left);
        for (int day = 1; day <= c.Days; day++)
        {
            double y = top + title + (day - 0.5) * row;
            c.Day(day, size, x + 58 * u, y, TextAlignment.Right);
            c.Text(c.WeekdayName(day), size * 0.85, FontWeights.Normal, c.LabelBrush(day), x + 82 * u, y, TextAlignment.Left);
            if (list && c.Holidays.TryGetValue(day, out var name))
                c.Text(name, size * 0.85, FontWeights.Normal, c.TextBrush, x + 122 * u, y, TextAlignment.Left);
        }
    }

    private static void ThreeMonths(CalendarCanvas c)
    {
        CalendarCanvas[] months = [c.Month(-1), c, c.Month(1)];
        // Na wąskich ekranach całość jest pomniejszana, żeby zmieściła się na szerokość.
        double u = Math.Min(c.Unit, c.Area.Width * 0.94 / 1154);
        double cell = 46 * u, row = 38 * u, pad = 40 * u, gap = 54 * u, title = 58 * u;
        double w = 3 * 7 * cell + 2 * gap + 2 * pad;
        double grid = months.Max(m => m.GridHeight(row)), list = months.Max(m => m.HolidayListHeight(26 * u, 14 * u));
        double h = title + grid + list + 2 * pad;
        double left = c.Area.Left + (c.Area.Width - w) / 2, y = c.Area.Bottom - h - 40 * u;

        c.Panel(new Rect(left, y, w, h), 22 * u);
        for (int i = 0; i < months.Length; i++)
        {
            var month = months[i];
            double x = left + pad + i * (7 * cell + gap);
            month.Text($"{month.MonthName} {month.Year}", 25 * u, month == c ? FontWeights.SemiBold : FontWeights.Normal,
                month == c ? c.TextBrush : c.Muted, x + 12 * u, y + pad + 16 * u, TextAlignment.Left);
            month.Grid(x, y + pad + title, cell, row, 18 * u);
            month.HolidayList(x + 12 * u, y + pad + title + grid + 14 * u, 26 * u, 16 * u);
        }
    }

    private static void FullYear(CalendarCanvas c)
    {
        var months = c.YearMonths();
        bool portrait = c.Area.Height > c.Area.Width;
        int columns = portrait ? 3 : 4, rows = 12 / columns;
        int holidays = months.Sum(m => m.HolidayListHeight(1, 0) > 0 ? m.Holidays.Count : 0);

        // Wymiary w jednostkach; lista świąt stoi obok miesięcy, a na ekranie pionowym pod nimi.
        const double cell = 38, row = 31, name = 40, gapX = 54, gapY = 24, heading = 96, listRow = 36;
        double monthW = 7 * cell, monthH = name + 7 * row;
        double yearW = columns * monthW + (columns - 1) * gapX, yearH = heading + rows * monthH + (rows - 1) * gapY;
        int listRows = portrait ? (holidays + 1) / 2 : holidays;
        double w = yearW + (holidays > 0 && !portrait ? gapX + 290 : 0);
        double h = yearH + (holidays > 0 && portrait ? 40 + listRows * listRow : 0);

        double u = Math.Min(c.Unit, Math.Min(c.Area.Width * 0.95 / w, c.Area.Height * 0.95 / h));
        double left = c.Area.Left + (c.Area.Width - w * u) / 2, top = c.Area.Top + (c.Area.Height - h * u) / 2;

        c.Dim();
        c.Text(c.Year, 62 * u, FontWeights.Light, c.TextBrush, left + 10 * u, top + 34 * u, TextAlignment.Left);
        for (int i = 0; i < months.Length; i++)
        {
            double x = left + i % columns * (monthW + gapX) * u;
            double y = top + (heading + i / columns * (monthH + gapY)) * u;
            c.Text(months[i].MonthName, 21 * u, FontWeights.SemiBold, c.TextBrush, x + 10 * u, y + 14 * u, TextAlignment.Left);
            months[i].Grid(x, y + name * u, cell * u, row * u, 16.5 * u);
        }

        int index = 0;
        foreach (var month in months.Where(m => m.HolidayListHeight(1, 0) > 0))
        {
            foreach (int day in month.Holidays.Keys)
            {
                double x = portrait ? left + (10 + index / listRows * (yearW / 2)) * u : left + (yearW + gapX) * u;
                double y = portrait ? top + (yearH + 40 + index % listRows * listRow) * u : top + (heading + index * listRow) * u;
                month.HolidayLine(day, x, y + 14 * u, 17 * u);
                index++;
            }
        }
    }
}

/// <summary>Dane miesiąca i wspólne elementy rysunku, z których korzystają szablony.</summary>
public sealed class CalendarCanvas
{
    private static readonly CultureInfo Polish = CultureInfo.GetCultureInfo("pl-PL");
    private static readonly string[] Weekdays = ["Pn", "Wt", "Śr", "Cz", "Pt", "So", "Nd"];
    private static readonly FontFamily Font = new("Segoe UI Variable Display, Segoe UI");

    private readonly DrawingContext _dc;
    private readonly DateTime _date;
    private readonly DateTime _firstDay;
    private readonly CalendarOptions _options;
    private readonly int _today; // 0: bez zaznaczenia
    private readonly Color _background;
    private readonly double _opacity;
    private readonly ImageBrush? _blurred;

    /// <param name="blurred">Rozmyty obraz tapety, widoczny pod tłem kalendarza; null: bez rozmycia.</param>
    public CalendarCanvas(DrawingContext dc, Size size, Rect area, DateTime today, CalendarOptions options, ImageBrush? blurred = null)
        : this(dc, size, area, today, options, blurred, today) { }

    private CalendarCanvas(DrawingContext dc, Size size, Rect area, DateTime today, CalendarOptions options,
        ImageBrush? blurred, DateTime month)
    {
        _dc = dc;
        Size = size;
        Area = area;
        _firstDay = new DateTime(month.Year, month.Month, 1);
        Days = DateTime.DaysInMonth(month.Year, month.Month);
        _date = today;
        _today = options.MarkToday && _firstDay == new DateTime(today.Year, today.Month, 1) ? today.Day : 0;
        _options = options;
        _blurred = blurred;

        var style = options.Style ?? new CalendarStyle();
        var text = style.TextColor;
        TextBrush = Solid(text);
        Muted = Solid(Color.FromArgb(0xC8, text.R, text.G, text.B));
        HolidayBrush = Solid(style.HolidayColor);
        SaturdayBrush = Solid(style.SaturdayColor);
        _background = style.BackgroundColor;
        _opacity = style.Opacity;
        Holidays = PolishHolidays.InMonth(month.Year, month.Month);
    }

    /// <summary>To samo płótno dla miesiąca odległego o podaną liczbę miesięcy.</summary>
    public CalendarCanvas Month(int offset) => new(_dc, Size, Area, _date, _options, _blurred, _firstDay.AddMonths(offset));

    /// <summary>Płótna dla wszystkich miesięcy tego roku.</summary>
    public CalendarCanvas[] YearMonths() => [.. Enumerable.Range(1, 12).Select(month => Month(month - _firstDay.Month))];

    public Size Size { get; }
    /// <summary>Część ekranu, której nie zasłania pasek zadań.</summary>
    public Rect Area { get; }
    /// <summary>Jednostka miary: 1 piksel na ekranie o krótszym boku 1080.</summary>
    public double Unit => Math.Min(Size.Width, Size.Height) / 1080;

    public int Days { get; }
    public IReadOnlyDictionary<int, string> Holidays { get; }
    public string Year => _firstDay.Year.ToString();
    public string MonthNumber => _firstDay.Month.ToString("00");
    public string MonthName
    {
        get
        {
            string name = Polish.DateTimeFormat.GetMonthName(_firstDay.Month);
            return char.ToUpper(name[0], Polish) + name[1..];
        }
    }

    public Brush TextBrush { get; }
    /// <summary>Kolor tekstu, ale słabszy: dla roku i nazw dni.</summary>
    public Brush Muted { get; }
    private SolidColorBrush HolidayBrush { get; }
    private SolidColorBrush SaturdayBrush { get; }

    /// <summary>Kolumna dnia w tygodniu zaczynającym się w poniedziałek (0-6).</summary>
    private int ColumnOf(int day) => ((int)_firstDay.DayOfWeek + 6 + day - 1) % 7;
    public string WeekdayName(int day) => Weekdays[ColumnOf(day)];
    public Brush DayBrush(int day) => IsHoliday(day) ? HolidayBrush : ColumnOf(day) == 5 ? SaturdayBrush : TextBrush;
    public Brush LabelBrush(int day) => IsHoliday(day) ? HolidayBrush : ColumnOf(day) == 5 ? SaturdayBrush : Muted;
    private bool IsHoliday(int day) => ColumnOf(day) == 6 || (_options.MarkHolidays && Holidays.ContainsKey(day));

    private int Weeks => (ColumnOf(1) + Days + 6) / 7;
    public double GridHeight(double row) => (Weeks + 1) * row;

    public void Grid(double x, double y, double cell, double row, double fontSize)
    {
        for (int i = 0; i < 7; i++)
            Text(Weekdays[i], fontSize * 0.78, FontWeights.Normal, i == 6 ? HolidayBrush : i == 5 ? SaturdayBrush : Muted,
                x + (i + 0.5) * cell, y + row / 2, TextAlignment.Center);

        for (int day = 1; day <= Days; day++)
        {
            int week = (ColumnOf(1) + day - 1) / 7;
            Day(day, fontSize, x + (ColumnOf(day) + 0.5) * cell, y + (week + 1.5) * row, TextAlignment.Center);
        }
    }

    /// <summary>Wysokość listy świąt z odstępem nad nią; 0, gdy lista jest wyłączona lub miesiąc nie ma świąt.</summary>
    public double HolidayListHeight(double row, double gap) =>
        _options.ListHolidays && Holidays.Count > 0 ? Holidays.Count * row + gap : 0;

    /// <summary>Lista świąt: data i nazwa w osobnych wierszach.</summary>
    public void HolidayList(double x, double y, double row, double size)
    {
        if (!_options.ListHolidays) return;
        foreach (int day in Holidays.Keys)
        {
            HolidayLine(day, x, y + row / 2, size);
            y += row;
        }
    }

    /// <summary>Jeden wiersz listy: data i nazwa święta z podanego dnia.</summary>
    public void HolidayLine(int day, double x, double centerY, double size)
    {
        Text(ShortDate(day), size, FontWeights.SemiBold, DayBrush(day), x, centerY, TextAlignment.Left);
        Text(Holidays[day], size, FontWeights.Normal, TextBrush, x + size * 3.4, centerY, TextAlignment.Left);
    }

    /// <summary>Święta w jednym wierszu, jedno za drugim.</summary>
    public void HolidayRow(double x, double centerY, double size, double gap)
    {
        if (!_options.ListHolidays) return;
        foreach (var (day, name) in Holidays)
        {
            Text(ShortDate(day), size, FontWeights.SemiBold, DayBrush(day), x, centerY, TextAlignment.Left);
            x += size * 3.2;
            Text(name, size, FontWeights.Normal, TextBrush, x, centerY, TextAlignment.Left);
            x += Format(name, size, FontWeights.Normal, TextBrush).Width + gap;
        }
    }

    private string ShortDate(int day) => $"{day}.{_firstDay.Month:00}";

    /// <summary>Rysuje numer dnia; dzisiejszy stoi na kole w kolorze dnia.</summary>
    public void Day(int day, double size, double x, double centerY, TextAlignment align)
    {
        string text = $"{day}";
        if (day != _today)
        {
            Text(text, size, FontWeights.SemiBold, DayBrush(day), x, centerY, align);
            return;
        }

        var circle = DayBrush(day);
        var digits = Format(text, size, FontWeights.Bold, ContrastTo(((SolidColorBrush)circle).Color));
        double left = align switch
        {
            TextAlignment.Center => x - digits.Width / 2,
            TextAlignment.Right => x - digits.Width,
            _ => x,
        };
        var origin = new Point(left, centerY - digits.Height / 2);

        // Cyfry stoją w linii z sąsiednimi dniami, a koło ma środek w środku ich kształtu:
        // wysokość wiersza obejmuje też miejsce na ogonki liter, więc jej środek leży gdzie indziej.
        var shape = digits.BuildGeometry(origin).Bounds;
        var center = new Point(shape.X + shape.Width / 2, shape.Y + shape.Height / 2);
        _dc.DrawEllipse(circle, null, center, size * 0.8, size * 0.8);
        _dc.DrawText(digits, origin);
    }

    /// <summary>Rysuje tekst wyśrodkowany w pionie na <paramref name="centerY"/>.</summary>
    public void Text(string text, double size, FontWeight weight, Brush brush, double x, double centerY, TextAlignment align)
    {
        var formatted = Format(text, size, weight, brush);
        double left = align switch
        {
            TextAlignment.Center => x - formatted.Width / 2,
            TextAlignment.Right => x - formatted.Width,
            _ => x,
        };
        _dc.DrawText(formatted, new Point(left, centerY - formatted.Height / 2));
    }

    private static FormattedText Format(string text, double size, FontWeight weight, Brush brush) =>
        new(text, Polish, FlowDirection.LeftToRight,
            new Typeface(Font, FontStyles.Normal, weight, FontStretches.Normal), size, brush, 1.0);

    public void Panel(Rect rect, double radius)
    {
        if (_blurred != null) _dc.DrawRoundedRectangle(_blurred, null, rect, radius, radius);
        _dc.DrawRoundedRectangle(Solid(BackgroundAt(_opacity)), null, rect, radius, radius);
    }

    /// <summary>Tło na całym ekranie.</summary>
    public void Dim() => Panel(new Rect(Size), 0);

    /// <summary>Tło narastające ku dołowi.</summary>
    public void Shade(Rect rect) => Fade(rect, stops => new LinearGradientBrush(stops, 90), fromEdge: false);

    /// <summary>Tło w lewym górnym rogu, zanikające ku środkowi ekranu.</summary>
    public void CornerShade(double width, double height) => Fade(new Rect(0, 0, width, height), stops => new RadialGradientBrush(stops)
    {
        Center = new Point(0, 0), GradientOrigin = new Point(0, 0), RadiusX = 1, RadiusY = 1,
    }, fromEdge: true);

    private void Fade(Rect rect, Func<GradientStopCollection, Brush> gradient, bool fromEdge)
    {
        // Trzy punkty: pełne tło, połowa drogi i miejsce, w którym tło znika.
        GradientStopCollection Stops(Color full, Color half, Color none) =>
        [
            new(full, fromEdge ? 0 : 1), new(half, 0.5), new(none, fromEdge ? 1 : 0),
        ];

        if (_blurred != null)
        {
            _dc.PushOpacityMask(gradient(Stops(Colors.Black, Colors.Black, Colors.Transparent)));
            _dc.DrawRectangle(_blurred, null, rect);
            _dc.Pop();
        }
        // Bez krawędzi panelu tekst potrzebuje trochę mocniejszego tła.
        _dc.DrawRectangle(gradient(Stops(BackgroundAt(_opacity * 1.3), BackgroundAt(_opacity * 1.05), BackgroundAt(0))), null, rect);
    }

    private Color BackgroundAt(double opacity) =>
        Color.FromArgb((byte)(Math.Min(1, opacity) * 255), _background.R, _background.G, _background.B);

    private static Brush ContrastTo(Color color) =>
        0.299 * color.R + 0.587 * color.G + 0.114 * color.B > 140 ? Solid(Color.FromRgb(0x10, 0x14, 0x1C)) : Brushes.White;

    private static SolidColorBrush Solid(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }
}
