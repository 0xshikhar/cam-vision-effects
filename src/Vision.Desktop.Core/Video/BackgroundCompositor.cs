using System.Runtime.InteropServices;

using OpenCvSharp;

using Vision.Desktop.Core.Backgrounds;
using Vision.Desktop.Core.Effects.Teleport;
using Vision.Desktop.Core.Segmentation;

namespace Vision.Desktop.Core.Video;

public sealed class BackgroundCompositor(BackgroundMatter matter) : IDisposable
{
    private const int W = OutputFormat.Width;
    private const int H = OutputFormat.Height;

    private readonly Mat _small = new();
    private readonly Mat _weightsSmall = new();
    private readonly Mat _weights = new();
    private readonly Mat _inverse = new();
    private readonly Mat _blended = new();
    private readonly Mat _blurSmall = new();
    private readonly Mat _blurred = new();
    private readonly byte[] _smallBytes = new byte[BackgroundMatter.Width * BackgroundMatter.Height * 3];
    private IBackgroundSource? _background;
    private volatile int _blurStrength;

    public string Provider => matter.Provider;

    public double MattingMs => matter.LastMs;

    public int BlurStrength
    {
        get => _blurStrength;
        set => _blurStrength = Math.Clamp(value, 0, 100);
    }

    public IBackgroundSource? ReplaceBackground(IBackgroundSource? background) =>
        Interlocked.Exchange(ref _background, background);

    public void Apply(byte[] frame, TeleportEffect teleport)
    {
        var source = _background;
        if (source is null)
        {
            if (_blurStrength > 0)
                ApplyBlur(frame, _blurStrength);
            return;
        }

        var backgroundFrame = source.CurrentFrame;
        if (backgroundFrame is null) return;

        var effect = teleport.Advance();

        using var person = Mat.FromPixelData(H, W, MatType.CV_8UC3, frame);
        using var background = Mat.FromPixelData(H, W, MatType.CV_8UC3, backgroundFrame);

        if (effect.IsHidden)
        {
            background.CopyTo(person);
            teleport.Overlay(person, effect);
            return;
        }

        ComputePersonMask(person);

        if (effect.IsActive)
            teleport.Transform(person, _weights, effect);

        _weights.ConvertTo(_inverse, MatType.CV_32F, -1.0, 1.0);
        Cv2.BlendLinear(person, background, _weights, _inverse, _blended);
        _blended.CopyTo(person);

        if (effect.IsActive)
            teleport.Overlay(person, effect);
    }

    private void ApplyBlur(byte[] frame, int strength)
    {
        using var person = Mat.FromPixelData(H, W, MatType.CV_8UC3, frame);
        ComputePersonMask(person);

        Cv2.Resize(person, _blurSmall, new Size(W / 4, H / 4), 0, 0, InterpolationFlags.Area);
        double sigma = 1 + strength * 0.12;
        Cv2.GaussianBlur(_blurSmall, _blurSmall, new Size(0, 0), sigma);
        Cv2.Resize(_blurSmall, _blurred, new Size(W, H), 0, 0, InterpolationFlags.Linear);

        _weights.ConvertTo(_inverse, MatType.CV_32F, -1.0, 1.0);
        Cv2.BlendLinear(person, _blurred, _weights, _inverse, _blended);
        _blended.CopyTo(person);
    }

    private void ComputePersonMask(Mat person)
    {
        Cv2.Resize(person, _small, new Size(BackgroundMatter.Width, BackgroundMatter.Height), 0, 0, InterpolationFlags.Area);
        Marshal.Copy(_small.Data, _smallBytes, 0, _smallBytes.Length);
        var alpha = matter.Process(_smallBytes);

        using (var alphaSmall = Mat.FromPixelData(BackgroundMatter.Height, BackgroundMatter.Width, MatType.CV_8UC1, alpha))
            alphaSmall.ConvertTo(_weightsSmall, MatType.CV_32F, 1.0 / 255);
        Cv2.Resize(_weightsSmall, _weights, new Size(W, H), 0, 0, InterpolationFlags.Linear);
    }

    public void Dispose()
    {
        ReplaceBackground(null)?.Dispose();
        matter.Dispose();
        _small.Dispose();
        _weightsSmall.Dispose();
        _weights.Dispose();
        _inverse.Dispose();
        _blended.Dispose();
        _blurSmall.Dispose();
        _blurred.Dispose();
    }
}
