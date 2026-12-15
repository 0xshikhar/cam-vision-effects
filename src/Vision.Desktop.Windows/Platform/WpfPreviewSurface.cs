using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

using Vision.Desktop.Core.Video;
using Vision.Desktop.Core.Platform;

namespace Vision.Desktop.Windows.Platform;

public sealed class WpfPreviewSurface : IPreviewSurface
{
    private readonly WriteableBitmap _bitmap = new(OutputFormat.Width, OutputFormat.Height, 96, 96, PixelFormats.Bgr24, null);

    public object Image => _bitmap;

    public void Write(byte[] bgrFrame) =>
        _bitmap.WritePixels(new Int32Rect(0, 0, OutputFormat.Width, OutputFormat.Height), bgrFrame, OutputFormat.Stride, 0);

    public void Dispose()
    {
    }
}
