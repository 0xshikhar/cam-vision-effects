using System.IO;
using System.Text;

namespace Vision.Desktop.Services;

/// <summary>Autostart w XDG: ~/.config/autostart/vision.desktop.</summary>
public static class LinuxAutostart
{
    public const string EntryFileName = "vision.desktop";

    public static string GetEntryPath(string? configDirectory = null)
    {
        var baseDirectory = configDirectory ?? Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        return Path.Combine(baseDirectory, "autostart", EntryFileName);
    }

    public static string BuildDesktopEntry(string executablePath)
    {
        var lines = new[]
        {
            "[Desktop Entry]",
            "Type=Application",
            "Name=Vision",
            "Comment=Turn your phone or webcam into a smart camera",
            $"Exec={QuoteExec(executablePath)}",
            "Terminal=false",
            "Categories=AudioVideo;Video;",
            "X-GNOME-Autostart-enabled=true",
        };
        return string.Join('\n', lines) + "\n";
    }

    public static bool IsEnabled(string executablePath, string? configDirectory = null)
    {
        try
        {
            var path = GetEntryPath(configDirectory);
            if (!File.Exists(path)) return false;
            var content = File.ReadAllText(path);
            return content.Contains($"Exec={QuoteExec(executablePath)}", StringComparison.Ordinal);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    public static void SetEnabled(bool enabled, string executablePath, string? configDirectory = null)
    {
        var path = GetEntryPath(configDirectory);
        if (!enabled)
        {
            if (File.Exists(path))
                File.Delete(path);
            return;
        }

        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);
        File.WriteAllText(path, BuildDesktopEntry(executablePath));
    }

    internal static string QuoteExec(string executablePath)
    {
        bool needsQuoting = executablePath.Any(c => char.IsWhiteSpace(c) || "\"'\\><~|&;$*?#()`".Contains(c));
        if (!needsQuoting)
            return executablePath;

        var builder = new StringBuilder(executablePath.Length + 2);
        builder.Append('"');
        foreach (char c in executablePath)
        {
            if (c is '\\' or '"' or '`' or '$')
                builder.Append('\\');
            builder.Append(c);
        }
        builder.Append('"');
        return builder.ToString();
    }
}
