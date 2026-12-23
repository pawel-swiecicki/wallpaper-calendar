using System.Diagnostics;
using System.IO;
using System.Security;
using System.Security.Principal;
using System.Text;

namespace WallpaperCalendar;

/// <summary>Zadanie w Harmonogramie zadań Windows, które odświeża tapety po północy i po zalogowaniu.</summary>
public static class DailyTask
{
    public const string RefreshArgument = "--odswiez";
    private static readonly string Name = $"KalendarzNaTapecie-{Environment.UserName}";

    public static void Register()
    {
        string user = WindowsIdentity.GetCurrent().User!.Value;
        string exe = SecurityElement.Escape(Environment.ProcessPath!);
        // StartWhenAvailable: gdy o północy komputer był wyłączony lub uśpiony, zadanie rusza później.
        string xml = $"""
            <?xml version="1.0" encoding="UTF-16"?>
            <Task version="1.2" xmlns="http://schemas.microsoft.com/windows/2004/02/mit/task">
              <RegistrationInfo>
                <Description>Codziennie odświeża kalendarz na tapecie pulpitu.</Description>
              </RegistrationInfo>
              <Triggers>
                <CalendarTrigger>
                  <StartBoundary>2026-01-01T00:00:05</StartBoundary>
                  <ScheduleByDay><DaysInterval>1</DaysInterval></ScheduleByDay>
                </CalendarTrigger>
                <LogonTrigger>
                  <UserId>{user}</UserId>
                  <Delay>PT15S</Delay>
                </LogonTrigger>
              </Triggers>
              <Principals>
                <Principal id="Author">
                  <UserId>{user}</UserId>
                  <LogonType>InteractiveToken</LogonType>
                  <RunLevel>LeastPrivilege</RunLevel>
                </Principal>
              </Principals>
              <Settings>
                <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>
                <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>
                <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>
                <StartWhenAvailable>true</StartWhenAvailable>
                <RestartOnFailure><Interval>PT1M</Interval><Count>3</Count></RestartOnFailure>
                <ExecutionTimeLimit>PT5M</ExecutionTimeLimit>
              </Settings>
              <Actions Context="Author">
                <Exec><Command>{exe}</Command><Arguments>{RefreshArgument}</Arguments></Exec>
              </Actions>
            </Task>
            """;

        string file = Path.GetTempFileName();
        try
        {
            File.WriteAllText(file, xml, Encoding.Unicode);
            var (exitCode, error) = Run("/Create", "/TN", Name, "/XML", file, "/F");
            if (exitCode != 0) throw new InvalidOperationException($"tapeta jest ustawiona, ale nie włączono codziennego odświeżania. {error}");
        }
        finally { File.Delete(file); }
    }

    public static void Unregister()
    {
        if (Run("/Query", "/TN", Name).ExitCode != 0) return; // nie ma czego usuwać
        var (exitCode, error) = Run("/Delete", "/TN", Name, "/F");
        if (exitCode != 0) throw new InvalidOperationException($"tapeta jest ustawiona, ale nie wyłączono codziennego odświeżania. {error}");
    }

    private static (int ExitCode, string Error) Run(params string[] arguments)
    {
        var start = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "schtasks.exe"), arguments)
        {
            CreateNoWindow = true, RedirectStandardError = true,
        };
        using var process = Process.Start(start)!;
        string error = process.StandardError.ReadToEnd().Trim();
        process.WaitForExit();
        return (process.ExitCode, error);
    }
}
