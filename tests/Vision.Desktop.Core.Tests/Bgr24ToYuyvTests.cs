using Vision.Desktop.VirtualCam;

namespace Vision.Desktop.Core.Tests;

public class Bgr24ToYuyvTests
{
    private static (byte Y, byte U, byte V) ConvertSolid(int width, int height, byte b, byte g, byte r)
    {
        var bgr = new byte[width * height * 3];
        for (int i = 0; i < bgr.Length; i += 3)
        {
            bgr[i] = b;
            bgr[i + 1] = g;
            bgr[i + 2] = r;
        }

        var yuyv = new byte[width * height * 2];
        Bgr24ToYuyv.Convert(bgr, yuyv, width, height);
        return (yuyv[0], yuyv[1], yuyv[3]);
    }

    [Fact]
    public void Black_ConvertsToLimitedRangeYuyv()
    {
        var (y, u, v) = ConvertSolid(4, 2, 0, 0, 0);
        Assert.Equal(16, y);
        Assert.Equal(128, u);
        Assert.Equal(128, v);
    }

    [Fact]
    public void White_ConvertsToLimitedRangeYuyv()
    {
        var (y, u, v) = ConvertSolid(4, 2, 255, 255, 255);
        Assert.InRange(y, 233, 236);
        Assert.InRange(u, 126, 130);
        Assert.InRange(v, 126, 130);
    }

    [Theory]
    [InlineData(0, 0, 255, 80, 90, 238)] // red BGR
    [InlineData(0, 255, 0, 143, 54, 34)] // green
    [InlineData(255, 0, 0, 40, 238, 110)] // blue
    public void PrimaryColors_ConvertNearExpectedValues(byte b, byte g, byte r, int y, int u, int v)
    {
        var actual = ConvertSolid(2, 1, b, g, r);
        Assert.InRange(actual.Y, y - 4, y + 4);
        Assert.InRange(actual.U, u - 4, u + 4);
        Assert.InRange(actual.V, v - 4, v + 4);
    }

    [Fact]
    public void Pair_IsY0UY1V_WithAveragedChroma()
    {
        var bgr = new byte[]
        {
            0, 0, 0,          // black
            255, 255, 255,    // white
        };
        var yuyv = new byte[4];

        Bgr24ToYuyv.Convert(bgr, yuyv, 2, 1);

        Assert.Equal(16, yuyv[0]);
        Assert.InRange(yuyv[1], 126, 130);
        Assert.InRange(yuyv[2], 233, 236);
        Assert.InRange(yuyv[3], 126, 130);
    }

    [Fact]
    public void OddWidth_IsRejected()
    {
        var bgr = new byte[3 * 3];
        var yuyv = new byte[3 * 2];
        Assert.Throws<ArgumentException>(() => Bgr24ToYuyv.Convert(bgr, yuyv, 3, 1));
    }

    [Fact]
    public void UndersizedOutput_IsRejected()
    {
        var bgr = new byte[2 * 2 * 3];
        var yuyv = new byte[2 * 2 * 2 - 1];
        Assert.Throws<ArgumentException>(() => Bgr24ToYuyv.Convert(bgr, yuyv, 2, 2));
    }
}
