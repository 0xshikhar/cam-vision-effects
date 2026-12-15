using Vision.Desktop.Core.Services;

namespace Vision.Desktop.Core.Tests;

public class LinuxAutostartTests : IDisposable
{
    private readonly string _config = Path.Combine(Path.GetTempPath(), "vision-autostart-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        try { Directory.Delete(_config, recursive: true); } catch { }
    }

    [Fact]
    public void BuildDesktopEntry_UsesExecAndStandardFields()
    {
        string entry = LinuxAutostart.BuildDesktopEntry("/opt/vision/Vision");

        Assert.Contains("[Desktop Entry]", entry);
        Assert.Contains("Type=Application", entry);
        Assert.Contains("Name=Vision", entry);
        Assert.Contains("Exec=/opt/vision/Vision", entry);
        Assert.Contains("Terminal=false", entry);
        Assert.EndsWith("\n", entry);
    }

    [Fact]
    public void BuildDesktopEntry_QuotesAndEscapesExecutableWithSpacesAndSpecialChars()
    {
        string entry = LinuxAutostart.BuildDesktopEntry("/home/user/My Apps/vision$1");

        Assert.Contains("Exec=\"/home/user/My Apps/vision\\$1\"", entry);
    }

    [Fact]
    public void SetEnabled_CreatesAndRemovesXdgAutostartEntry()
    {
        string executable = "/home/user/.local/bin/Vision";

        Assert.False(LinuxAutostart.IsEnabled(executable, _config));
        LinuxAutostart.SetEnabled(true, executable, _config);

        string expectedPath = Path.Combine(_config, "autostart", "vision.desktop");
        Assert.Equal(expectedPath, LinuxAutostart.GetEntryPath(_config));
        Assert.True(File.Exists(expectedPath));
        Assert.True(LinuxAutostart.IsEnabled(executable, _config));
        Assert.Contains($"Exec={executable}", File.ReadAllText(expectedPath));

        LinuxAutostart.SetEnabled(false, executable, _config);
        Assert.False(File.Exists(expectedPath));
        Assert.False(LinuxAutostart.IsEnabled(executable, _config));
    }
}
