using Vision.Desktop.Core.Services;
using Vision.Desktop.Core.Sources;
using Vision.Desktop.Core.VirtualCam;

namespace Vision.Desktop.Core.Platform;

public interface IDesktopPlatform
{
    IPreviewSurface Preview { get; }

    IFilePickerService FilePicker { get; }

    bool IsStartupEnabled { get; }

    string TeleportHotkeyText { get; }

    void Post(Action action);

    Task<IReadOnlyList<CameraInfo>> FindCamerasAsync();

    ICameraSource CreateCamera();

    IVirtualCamera CreateVirtualCamera();

    string DescribeVirtualCameraError(Exception error);

    object CreateColorBrush(byte red, byte green, byte blue);

    void SetStartupEnabled(bool enabled);
}
