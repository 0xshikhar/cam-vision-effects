using OpenCvSharp;

namespace Vision.Desktop.Core.Effects.Teleport;

public sealed class Sprite(Mat color, Mat alpha) : IDisposable
{
    public Mat Color { get; } = color;
    public Mat Alpha { get; } = alpha;

    public void Dispose()
    {
        Color.Dispose();
        Alpha.Dispose();
    }
}
