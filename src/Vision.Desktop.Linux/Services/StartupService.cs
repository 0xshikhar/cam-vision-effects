namespace Vision.Desktop.Services;

/// <summary>Linux: wpis XDG w ~/.config/autostart/vision.desktop.</summary>
public static class StartupService
{
    private static string Executable => Environment.ProcessPath ?? "vision";

    public static bool IsEnabled => LinuxAutostart.IsEnabled(Executable);

    public static void SetEnabled(bool enabled) => LinuxAutostart.SetEnabled(enabled, Executable);
}
