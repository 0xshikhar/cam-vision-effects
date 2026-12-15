using System.Globalization;
using System.IO;

namespace Vision.Desktop.Sources;

public static class LinuxCameraEnumerator
{
    public const string SysfsRoot = Video4LinuxSysfs.DefaultRoot;
    public const string DevRoot = Video4LinuxSysfs.DefaultDevRoot;

    public static Task<IReadOnlyList<CameraInfo>> FindAllAsync() => Task.FromResult(FindAll());

    public static IReadOnlyList<CameraInfo> FindAll() => FindAll(SysfsRoot, DevRoot);

    public static IReadOnlyList<CameraInfo> FindAll(string sysfsRoot, string devRoot = DevRoot)
    {
        if (!Directory.Exists(sysfsRoot)) return [];

        var cameras = new List<CameraInfo>();
        foreach (var (_, nodeName, directory, name) in Video4LinuxSysfs.EnumerateNodes(sysfsRoot))
        {
            if (IsVirtualDevice(name)) continue;

            // Kamery UVC często mają dodatkowy węzeł metadanych (index > 0) – bierzemy tylko główny.
            var indexFile = Path.Combine(directory, "index");
            if (File.Exists(indexFile))
            {
                var indexText = Video4LinuxSysfs.TryReadTrimmed(indexFile);
                if (indexText is null ||
                    (int.TryParse(indexText, NumberStyles.None, CultureInfo.InvariantCulture, out int index) && index != 0))
                    continue;
            }

            cameras.Add(new CameraInfo(Path.Combine(devRoot, nodeName), name));
        }

        return cameras;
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
