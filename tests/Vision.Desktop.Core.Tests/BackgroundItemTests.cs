using System.Runtime.CompilerServices;

using Vision.Desktop.Core.Backgrounds;

namespace Vision.Desktop.Core.Tests;

public class BackgroundItemTests
{
    [Fact]
    public void RemovedItem_IsCollectable()
    {
        var item = CreateUnreferencedItem();

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        Assert.False(item.IsAlive);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference CreateUnreferencedItem() =>
        new(new BackgroundItem { Name = "beach", FilePath = "/tmp/beach.png" });
}
