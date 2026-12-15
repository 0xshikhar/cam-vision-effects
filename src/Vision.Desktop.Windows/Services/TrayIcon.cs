using System.Drawing;

using Vision.Desktop.Core.Localization;

using Forms = System.Windows.Forms;

namespace Vision.Desktop.Windows.Services;

public sealed class TrayIcon : IDisposable
{
    private readonly Forms.NotifyIcon _icon;
    private readonly Func<bool> _canTeleport;

    public TrayIcon(Func<bool> canTeleport)
    {
        _canTeleport = canTeleport;
        _icon = new Forms.NotifyIcon
        {
            Icon = Icon.ExtractAssociatedIcon(Environment.ProcessPath!) ?? SystemIcons.Application,
            Text = "Vision",
            Visible = true,
        };
        _icon.DoubleClick += (_, _) => ShowRequested?.Invoke();
        _icon.BalloonTipClicked += (_, _) => NotificationClicked?.Invoke();
        BuildMenu();
        Loc.LanguageChanged += BuildMenu;
    }

    public event Action? ShowRequested;

    public event Action? TeleportRequested;

    public event Action? ExitRequested;

    public event Action? NotificationClicked;

    public void ShowNotification(string title, string text) =>
        _icon.ShowBalloonTip(8000, title, text, Forms.ToolTipIcon.Info);

    private void BuildMenu()
    {
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add(Loc.T("Tray.Show"), null, (_, _) => ShowRequested?.Invoke());
        var teleport = menu.Items.Add(Loc.T("Ui.TeleportButton"), null, (_, _) => TeleportRequested?.Invoke());
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(Loc.T("Tray.Exit"), null, (_, _) => ExitRequested?.Invoke());
        menu.Opening += (_, _) => teleport.Enabled = _canTeleport();

        var old = _icon.ContextMenuStrip;
        _icon.ContextMenuStrip = menu;
        old?.Dispose();
    }

    public void Dispose()
    {
        Loc.LanguageChanged -= BuildMenu;
        _icon.Visible = false;
        _icon.ContextMenuStrip?.Dispose();
        _icon.Dispose();
    }
}
