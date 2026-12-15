using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace Vision.Desktop.Windows.Services;

public sealed partial class GlobalHotkey : IDisposable
{
    private const int WmHotkey = 0x0312;
    private const int HotkeyId = 0x5649;
    private const uint ModAlt = 0x0001;
    private const uint ModControl = 0x0002;
    private const uint ModNoRepeat = 0x4000;
    private const uint KeyT = 0x54;

    private readonly nint _handle;
    private readonly HwndSource _source;
    private bool _registered;

    public GlobalHotkey(Window window)
    {
        _handle = new WindowInteropHelper(window).EnsureHandle();
        _source = HwndSource.FromHwnd(_handle);
        _source.AddHook(Hook);
    }

    public static string Text => "Ctrl+Alt+T";

    public event Action? Pressed;

    public bool TrySetEnabled(bool enabled)
    {
        if (enabled == _registered) return true;

        if (enabled)
        {
            _registered = RegisterHotKey(_handle, HotkeyId, ModControl | ModAlt | ModNoRepeat, KeyT);
            return _registered;
        }

        UnregisterHotKey(_handle, HotkeyId);
        _registered = false;
        return true;
    }

    private nint Hook(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
    {
        if (msg == WmHotkey && wParam == HotkeyId)
        {
            Pressed?.Invoke();
            handled = true;
        }
        return 0;
    }

    public void Dispose()
    {
        TrySetEnabled(false);
        _source.RemoveHook(Hook);
    }

    [LibraryImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool RegisterHotKey(nint hWnd, int id, uint fsModifiers, uint vk);

    [LibraryImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool UnregisterHotKey(nint hWnd, int id);
}
