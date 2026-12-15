namespace Vision.Desktop.Core.Tests;

/// <summary>
/// A fact that needs Linux (libc P/Invoke or Unix file modes). Reported as
/// skipped on other platforms so a Windows run does not count it as passed.
/// </summary>
public sealed class LinuxFactAttribute : FactAttribute
{
    public LinuxFactAttribute()
    {
        if (!OperatingSystem.IsLinux())
            Skip = "Requires Linux.";
    }
}
