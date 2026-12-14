using System.Globalization;
using System.IO;

namespace Vision.Desktop.VirtualCam;

public enum VirtualCameraError
{
    MissingDevice,
    UnsupportedDevice,
    OpenFailed,
    SetupFailed,
}

public sealed class VirtualCameraException : Exception
{
    public VirtualCameraException(VirtualCameraError error, string message)
        : base(message)
    {
        Error = error;
    }

    public VirtualCameraError Error { get; }
}

/// <summary>Wybiera urządzenie v4l2loopback z card_label="Vision" (albo VISION_V4L2_DEVICE).</summary>
public static class V4L2DeviceLocator
{
    public const string CardLabel = "Vision";
    public const string DeviceOverrideVariable = "VISION_V4L2_DEVICE";
    public const string DefaultSysfsRoot = "/sys/class/video4linux";
    public const string DefaultDevRoot = "/dev";

    public static string FindVirtualCameraDevice() =>
        FindVirtualCameraDevice(
            Environment.GetEnvironmentVariable(DeviceOverrideVariable),
            DefaultSysfsRoot,
            DefaultDevRoot);

    public static string FindVirtualCameraDevice(string? explicitDevice, string sysfsRoot, string devRoot)
    {
        if (!string.IsNullOrWhiteSpace(explicitDevice))
        {
            if (!File.Exists(explicitDevice))
                throw new VirtualCameraException(
                    VirtualCameraError.MissingDevice,
                    $"V4L2 device does not exist: {explicitDevice}");
            return explicitDevice;
        }

        if (!Directory.Exists(sysfsRoot))
            throw MissingDevice($"No {CardLabel} v4l2loopback device found ({sysfsRoot} is missing).");

        var candidates = new List<(int Order, string DevicePath)>();
        foreach (var directory in Directory.EnumerateDirectories(sysfsRoot, "video*"))
        {
            var nodeName = Path.GetFileName(directory);
            if (!nodeName.StartsWith("video", StringComparison.Ordinal) ||
                !int.TryParse(nodeName[5..], NumberStyles.None, CultureInfo.InvariantCulture, out int order))
                continue;

            var namePath = Path.Combine(directory, "name");
            if (!File.Exists(namePath)) continue;

            string name;
            try
            {
                name = File.ReadAllText(namePath).Trim();
            }
            catch (IOException)
            {
                continue;
            }

            if (!IsVirtualCardLabel(name)) continue;

            var devicePath = Path.Combine(devRoot, nodeName);
            if (!File.Exists(devicePath)) continue;
            candidates.Add((order, devicePath));
        }

        if (candidates.Count == 0)
            throw MissingDevice(
                $"No {CardLabel} v4l2loopback device found. Load v4l2loopback with card_label=\"{CardLabel}\" (see README).");

        return candidates.OrderBy(candidate => candidate.Order).First().DevicePath;
    }

    public static bool IsVirtualCardLabel(string name) =>
        name.Trim().Equals(CardLabel, StringComparison.OrdinalIgnoreCase) ||
        name.Contains("v4l2loopback", StringComparison.OrdinalIgnoreCase);

    private static VirtualCameraException MissingDevice(string message) =>
        new(VirtualCameraError.MissingDevice, message);
}
