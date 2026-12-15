namespace Vision.Desktop.Core.Sources;

public enum CameraPixelFormat
{
    Bgr24,
    Bgra32,
}

public interface ICameraSource : IAsyncDisposable
{
    CameraPixelFormat PixelFormat { get; }

    event Action<byte[], int, int>? FrameArrived;

    event Action<string>? Failed;

    Task StartAsync(string id);
}
