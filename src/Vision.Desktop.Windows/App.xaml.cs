using System.Windows;

using Vision.Desktop.Core.Localization;
using Vision.Desktop.Windows.Localization;
using Vision.Desktop.Core.Settings;

namespace Vision.Desktop.Windows;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        Loc.Initialize(AppSettings.Load().Language);
        base.OnStartup(e);
    }
}
