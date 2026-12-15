namespace Vision.Desktop.Core.VirtualCam;

public interface IVirtualCamera : IDisposable
{
    bool IsInUse { get; }

    void Send(byte[] frame);
}
