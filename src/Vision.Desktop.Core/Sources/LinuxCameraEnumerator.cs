using System.Globalization;
using System.IO;

namespace Vision.Desktop.Sources;

/// <summary>Wyszukuje kamery V4L2 na podstawie /sys/class/video4linux.</summary>
public static class LinuxCameraEnumerator
{
    public const string SysfsRoot = "/sys/class/video4linux";
    public const string DevRoot = "/dev";

    public static Task<IReadOnlyList<CameraInfo>> FindAllAsync() => Task.FromResult(FindAll());

    public static IReadOnlyList<CameraInfo> FindAll() => FindAll(SysfsRoot, DevRoot);

    public static IReadOnlyList<CameraInfo> FindAll(string sysfsRoot, string devRoot = DevRoot)
    {
        if (!Directory.Exists(sysfsRoot)) return [];

        var found = new List<(int Order, CameraInfo Info)>();
        foreach (var directory in Directory.EnumerateDirectories(sysfsRoot, "video*"))
        {
            var nodeName = Path.GetFileName(directory);
            if (!nodeName.StartsWith("video", StringComparison.Ordinal) ||
                !int.TryParse(nodeName[5..], NumberStyles.None, CultureInfo.InvariantCulture, out int order))
                continue;

            var nameFile = Path.Combine(directory, "name");
            if (!File.Exists(nameFile)) continue;

            string name;
            try
            {
                name = File.ReadAllText(nameFile).Trim();
            }
            catch (IOException)
            {
                continue;
            }

            if (string.IsNullOrWhiteSpace(name) || IsVirtualDevice(name)) continue;

            // Kamery UVC często mają dodatkowy węzeł metadanych (index > 0) – bierzemy tylko główny.
            var indexFile = Path.Combine(directory, "index");
            if (File.Exists(indexFile) &&
                int.TryParse(File.ReadAllText(indexFile).Trim(), out int index) && index != 0)
                continue;

            found.Add((order, new CameraInfo(Path.Combine(devRoot, nodeName), name)));
        }

        return found
            .OrderBy(item => item.Order)
            .Select(item => item.Info)
            .ToList();
    }

    public static bool IsVirtualDevice(string name) =>
        name.Contains("softcam", StringComparison.OrdinalIgnoreCase) ||
        name.Equals("Vision", StringComparison.OrdinalIgnoreCase) ||
        name.StartsWith("Vision ", StringComparison.OrdinalIgnoreCase) ||
        name.Contains("v4l2loopback", StringComparison.OrdinalIgnoreCase);

    public static int ParseDeviceIndex(string deviceId)
    {
        if (int.TryParse(deviceId, NumberStyles.None, CultureInfo.InvariantCulture, out int direct) && direct >= 0)
            return direct;

        var nodeName = Path.GetFileName(deviceId.TrimEnd('/'));
        if (nodeName.StartsWith("video", StringComparison.Ordinal) &&
            int.TryParse(nodeName[5..], NumberStyles.None, CultureInfo.InvariantCulture, out int index) && index >= 0)
            return index;

        throw new ArgumentException($"Invalid V4L2 device id: {deviceId}", nameof(deviceId));
    }
}
