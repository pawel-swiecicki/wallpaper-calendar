using System.Windows;

namespace WallpaperCalendar;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if (!e.Args.Contains(DailyTask.RefreshArgument))
        {
            new MainWindow().Show();
            return;
        }

        // Uruchomienie z Harmonogramu zadań: bez okna, wynik widać w kodzie wyjścia.
        int exitCode = 0;
        try { WallpaperStore.Refresh(); }
        catch (Exception ex)
        {
            exitCode = 1;
            WallpaperStore.LogError(ex);
        }
        Shutdown(exitCode);
    }
}
