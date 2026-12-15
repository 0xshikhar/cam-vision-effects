using Vision.Desktop.Core.Platform;
using Vision.Desktop.Windows.Platform;
using Vision.Desktop.Core.ViewModels;

namespace Vision.Desktop.Windows.ViewModels;

public sealed class WindowsMainViewModel : MainViewModel
{
    public WindowsMainViewModel() : base(new WindowsPlatform())
    {
        Updates = new UpdatesViewModel(Settings);
    }

    public UpdatesViewModel Updates { get; }

    public override void Start()
    {
        base.Start();
        Updates.Start();
    }

    public override void Dispose()
    {
        base.Dispose();
        Updates.InstallOnExit();
        Updates.Dispose();
    }
}
