namespace Vision.Desktop.Core.Platform;

public interface IPreviewSurface : IDisposable
{
    object Image { get; }

    void Write(byte[] bgrFrame);
}
