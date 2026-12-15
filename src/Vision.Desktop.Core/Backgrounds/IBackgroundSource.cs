namespace Vision.Desktop.Core.Backgrounds;

public interface IBackgroundSource : IDisposable
{
    byte[]? CurrentFrame { get; }
}