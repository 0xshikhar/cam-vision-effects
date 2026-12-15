using System.Globalization;
using System.IO;

namespace Vision.Desktop.Core.Sources;

internal static class Video4LinuxSysfs
{
    public const string DefaultRoot = "/sys/class/video4linux";
    public const string DefaultDevRoot = "/dev";

    public static IEnumerable<(int Order, string NodeName, string Directory, string Name)> EnumerateNodes(string sysfsRoot)
    {
        if (!Directory.Exists(sysfsRoot)) return [];

        var found = new List<(int Order, string NodeName, string Directory, string Name)>();
        foreach (var directory in Directory.EnumerateDirectories(sysfsRoot, "video*"))
        {
            var nodeName = Path.GetFileName(directory);
            if (!int.TryParse(nodeName[5..], NumberStyles.None, CultureInfo.InvariantCulture, out int order))
                continue;

            var name = TryReadTrimmed(Path.Combine(directory, "name"));
            if (string.IsNullOrWhiteSpace(name)) continue;

            found.Add((order, nodeName, directory, name));
        }

        return found.OrderBy(node => node.Order).ToList();
    }

    public static string? TryReadTrimmed(string path)
    {
        try
        {
            return File.ReadAllText(path).Trim();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
