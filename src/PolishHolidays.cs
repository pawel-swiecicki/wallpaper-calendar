namespace WallpaperCalendar;

/// <summary>Święta ustawowo wolne od pracy w Polsce.</summary>
public static class PolishHolidays
{
    /// <summary>Święta podanego miesiąca: numer dnia i nazwa.</summary>
    public static SortedDictionary<int, string> InMonth(int year, int month)
    {
        var easter = Easter(year);
        List<(DateTime Date, string Name)> all =
        [
            (new(year, 1, 1), "Nowy Rok"),
            (new(year, 1, 6), "Święto Trzech Króli"),
            (easter, "Wielkanoc"),
            (easter.AddDays(1), "Poniedziałek Wielkanocny"),
            (new(year, 5, 1), "Święto Pracy"),
            (new(year, 5, 3), "Święto Konstytucji 3 Maja"),
            (easter.AddDays(49), "Zesłanie Ducha Świętego"),
            (easter.AddDays(60), "Boże Ciało"),
            (new(year, 8, 15), "Wniebowzięcie NMP"),
            (new(year, 11, 1), "Wszystkich Świętych"),
            (new(year, 11, 11), "Święto Niepodległości"),
            (new(year, 12, 25), "Boże Narodzenie (1. dzień)"),
            (new(year, 12, 26), "Boże Narodzenie (2. dzień)"),
        ];
        if (year >= 2025) all.Add((new(year, 12, 24), "Wigilia")); // wolna od pracy od 2025 r.

        var result = new SortedDictionary<int, string>();
        foreach (var (date, name) in all.Where(h => h.Date.Month == month))
            // Dwa święta mogą wypaść tego samego dnia.
            result[date.Day] = result.TryGetValue(date.Day, out var other) ? $"{other}, {name}" : name;
        return result;
    }

    /// <summary>Niedziela Wielkanocna w kalendarzu gregoriańskim (algorytm Meeusa).</summary>
    public static DateTime Easter(int year)
    {
        int a = year % 19, b = year / 100, c = year % 100;
        int d = b / 4, e = b % 4, f = (b + 8) / 25, g = (b - f + 1) / 3;
        int h = (19 * a + b - d - g + 15) % 30;
        int i = c / 4, k = c % 4;
        int l = (32 + 2 * e + 2 * i - h - k) % 7;
        int m = (a + 11 * h + 22 * l) / 451;
        int n = h + l - 7 * m + 114;
        return new DateTime(year, n / 31, n % 31 + 1);
    }
}
