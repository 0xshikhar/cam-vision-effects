using Vision.Desktop.Core.Video;
using Vision.Desktop.Core.Localization;
using Vision.Desktop.Windows.Localization;
using Vision.Desktop.Core.VirtualCam;

namespace Vision.Desktop.Windows.VirtualCam;

public sealed class SoftcamCamera : IVirtualCamera
{
    private readonly nint _handle;
    private readonly Lock _lock = new();
    private bool _disposed;

    public SoftcamCamera()
    {
        _handle = SoftcamNative.scCreateCamera(OutputFormat.Width, OutputFormat.Height, OutputFormat.FrameRate);
        if (_handle == 0)
            throw new InvalidOperationException(Loc.T("VirtualCam.CreateFailed"));
    }

    public void Send(byte[] frame)
    {
        lock (_lock)
        {
            if (!_disposed)
                SoftcamNative.scSendFrame(_handle, frame);
        }
    }

    public bool IsConnected
    {
        get
        {
            lock (_lock)
            {
                return !_disposed && SoftcamNative.scIsConnected(_handle);
            }
        }
    }

    public bool IsInUse
    {
        get
        {
            try
            {
                return IsConnected;
            }
            catch (EntryPointNotFoundException)
            {
                return false;
            }
        }
    }

    public void Dispose()
    {
        lock (_lock)
        {
            if (_disposed) return;
            _disposed = true;
            SoftcamNative.scDeleteCamera(_handle);
        }
    }
}