namespace Vision.Desktop.VirtualCam;

/// <summary>Konwersja BGR24 (wyjście Vision) do pakowanego YUYV 4:2:2 używanego przez v4l2loopback.</summary>
public static class Bgr24ToYuyv
{
    public const int BytesPerPixel = 2;

    public static int FrameSize(int width, int height) => checked(width * height * BytesPerPixel);

    public static void Convert(ReadOnlySpan<byte> bgr, Span<byte> yuyv, int width, int height)
    {
        if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width));
        if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height));
        if ((width & 1) != 0)
            throw new ArgumentException("YUYV requires an even frame width.", nameof(width));

        int sourceSize = checked(width * height * 3);
        if (bgr.Length < sourceSize)
            throw new ArgumentException($"BGR24 frame needs at least {sourceSize} bytes.", nameof(bgr));

        int targetSize = checked(width * height * 2);
        if (yuyv.Length < targetSize)
            throw new ArgumentException($"YUYV frame needs at least {targetSize} bytes.", nameof(yuyv));

        int rowBytes = width * 3;
        int outRowBytes = width * 2;

        for (int y = 0; y < height; y++)
        {
            int sourceRow = y * rowBytes;
            int targetRow = y * outRowBytes;
            for (int x = 0; x < width; x += 2)
            {
                int p0 = sourceRow + x * 3;
                int p1 = p0 + 3;

                int b0 = bgr[p0], g0 = bgr[p0 + 1], r0 = bgr[p0 + 2];
                int b1 = bgr[p1], g1 = bgr[p1 + 1], r1 = bgr[p1 + 2];

                int y0 = ((66 * r0 + 129 * g0 + 25 * b0 + 128) >> 8) + 16;
                int y1 = ((66 * r1 + 129 * g1 + 25 * b1 + 128) >> 8) + 16;
                int u = ((-38 * (r0 + r1) - 74 * (g0 + g1) + 112 * (b0 + b1) + 256) >> 9) + 128;
                int v = ((112 * (r0 + r1) - 94 * (g0 + g1) - 18 * (b0 + b1) + 256) >> 9) + 128;

                int o = targetRow + x * 2;
                yuyv[o] = Clamp(y0);
                yuyv[o + 1] = Clamp(u);
                yuyv[o + 2] = Clamp(y1);
                yuyv[o + 3] = Clamp(v);
            }
        }
    }

    private static byte Clamp(int value) => (byte)(value < 0 ? 0 : value > 255 ? 255 : value);
}
