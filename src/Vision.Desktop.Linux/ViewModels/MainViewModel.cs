using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;

using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Vision.Desktop.Localization;
using Vision.Desktop.Networking;
using Vision.Desktop.Services;
using Vision.Desktop.Settings;
using Vision.Desktop.Sources;
using Vision.Desktop.Video;
using Vision.Desktop.VirtualCam;
using Vision.Protocol;

namespace Vision.Desktop.ViewModels;

public sealed partial class MainViewModel : ObservableObject, IDisposable
{
    private readonly FrameReceiver _receiver = new(Ports.Frames);
    private readonly DiscoveryResponder _discovery = new(Ports.Frames);
    private readonly FramePipeline _pipeline = new();
    private readonly DispatcherTimer _statsTimer = new() { Interval = TimeSpan.FromSeconds(1) };

    private readonly WriteableBitmap _previewBitmap = new(
        new PixelSize(OutputFormat.Width, OutputFormat.Height),
        new Vector(96, 96),
        PixelFormat.Bgra8888,
        AlphaFormat.Opaque);
    private readonly byte[] _previewBuffer = new byte[OutputFormat.BufferSize];
    private readonly byte[] _previewBgra = new byte[OutputFormat.Width * OutputFormat.Height * 4];
    private readonly byte[] _blankFrame = new byte[OutputFormat.BufferSize];

    private V4L2VirtualCamera? _virtualCamera;
    private int _previewPending;
    private int _frameCount;
    private long _byteCount;
    private readonly AppSettings _settings = AppSettings.Load();
    private readonly SemaphoreSlim _switchLock = new(1, 1);
    private LinuxLocalCamera? _camera;
    private volatile VideoSourceItem _source = VideoSourceItem.Phone;
    private string _phoneStatus = string.Empty;
    private volatile bool _outputEnabled;
    private volatile bool _phoneConnected;
    private volatile bool _cameraRunning;
    private Func<string> _virtualCameraText = () => string.Empty;

    public SourcesViewModel Sources { get; }

    public BackgroundsViewModel Backgrounds { get; }

    public TeleportStylesViewModel TeleportStyles { get; }

    public MainViewModel(IFilePickerService filePicker)
    {
        Status = Loc.T("App.Starting");
        Stats = string.Empty;
        VirtualCameraStatus = string.Empty;

        Sources = new SourcesViewModel(_settings, LinuxCameraEnumerator.FindAllAsync);
        Sources.StatusChanged += s => Dispatcher.UIThread.Post(() => Status = s);
        Sources.SourceChanged += item => _ = SwitchSourceAsync(item);

        Backgrounds = new BackgroundsViewModel(_pipeline, _settings, filePicker);
        Backgrounds.StatusChanged += s => Dispatcher.UIThread.Post(() => Status = s);

        TeleportStyles = new TeleportStylesViewModel(_pipeline.Teleport, _settings);
        Backgrounds.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(BackgroundsViewModel.IsActive))
            {
                TeleportCommand.NotifyCanExecuteChanged();
                OnPropertyChanged(nameof(TeleportHint));
            }
        };

        _pipeline.StageFailed += message => Dispatcher.UIThread.Post(() =>
        {
            Backgrounds.Reset();
            Status = message;
        });
        _receiver.FrameReceived += OnFrameReceived;
        _receiver.Connected += () =>
        {
            _phoneConnected = true;
            NotifySourceState();
        };
        _receiver.Disconnected += () =>
        {
            _phoneConnected = false;
            NotifySourceState();
            if (_source.IsPhone)
                ClearOutput();
        };
        _receiver.StatusChanged += s => Dispatcher.UIThread.Post(() =>
        {
            _phoneStatus = s;
            if (_source.IsPhone)
                Status = s;
        });
        _pipeline.FrameReady += OnFrameComposed;
        _statsTimer.Tick += (_, _) => UpdateStats();
        Loc.LanguageChanged += OnLanguageChanged;
    }

    public WriteableBitmap Preview => _previewBitmap;

    public event Action? PreviewUpdated;

    [ObservableProperty]
    public partial string Status { get; set; }

    [ObservableProperty]
    public partial string Stats { get; set; }

    [ObservableProperty]
    public partial string VirtualCameraStatus { get; set; }

    [ObservableProperty]
    public partial bool IsVirtualCameraActive { get; set; }

    public string? ActivePanel
    {
        get;
        set
        {
            if (!SetProperty(ref field, value)) return;

            OnPropertyChanged(nameof(IsPanelOpen));
            OnPropertyChanged(nameof(IsBackgroundsPanel));
            OnPropertyChanged(nameof(IsTeleportPanel));
            OnPropertyChanged(nameof(IsHelpPanel));
            OnPropertyChanged(nameof(IsSettingsPanel));
        }
    }

    public bool IsPanelOpen => ActivePanel is not null;
    public bool IsBackgroundsPanel => ActivePanel == "Backgrounds";
    public bool IsTeleportPanel => ActivePanel == "Teleport";
    public bool IsHelpPanel => ActivePanel == "Help";
    public bool IsSettingsPanel => ActivePanel == "Settings";

    public string TeleportHint => CanTeleport()
        ? Loc.T("Teleport.HintReady")
        : Loc.T("Teleport.HintNeedsBackground");

    public bool MirrorCameras
    {
        get => _settings.MirrorCameras;
        set
        {
            if (_settings.MirrorCameras == value) return;
            _settings.MirrorCameras = value;
            _settings.Save();
            OnPropertyChanged();
        }
    }

    public bool MirrorPhone
    {
        get => _settings.MirrorPhone;
        set
        {
            if (_settings.MirrorPhone == value) return;
            _settings.MirrorPhone = value;
            _settings.Save();
            OnPropertyChanged();
        }
    }

    public bool StartWithSystem
    {
        get => StartupService.IsEnabled;
        set
        {
            try
            {
                StartupService.SetEnabled(value);
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or IOException)
            {
                Status = Loc.T("Startup.Failed", ex.Message);
            }
            OnPropertyChanged();
        }
    }

    public bool StartMinimized
    {
        get => _settings.StartMinimized;
        set
        {
            if (_settings.StartMinimized == value) return;
            _settings.StartMinimized = value;
            _settings.Save();
            OnPropertyChanged();
        }
    }

    public bool RememberSession
    {
        get => _settings.RememberSession;
        set
        {
            if (_settings.RememberSession == value) return;
            _settings.RememberSession = value;
            _settings.Save();
            OnPropertyChanged();
        }
    }

    public IReadOnlyList<LocalizedText> MattingDevices { get; } =
    [
        new(() => Loc.T("Matting.Gpu")),
        new(() => Loc.T("Matting.Cpu")),
    ];

    private static readonly string?[] LanguageCodes = [null, .. Loc.Languages.Select(l => l.Code)];

    public IReadOnlyList<LocalizedText> Languages { get; } =
    [
        new(() => Loc.T("Language.Auto")),
        .. Loc.Languages.Select(l => new LocalizedText(() => l.NativeName)),
    ];

    public int LanguageIndex
    {
        get => Math.Max(0, Array.IndexOf(LanguageCodes, _settings.Language));
        set
        {
            if (value < 0 || value >= LanguageCodes.Length || LanguageCodes[value] == _settings.Language) return;
            _settings.Language = LanguageCodes[value];
            _settings.Save();
            OnPropertyChanged();
            Loc.SetLanguage(_settings.Language);
        }
    }

    public int MattingDeviceIndex
    {
        get => _settings.UseGpu ? 0 : 1;
        set
        {
            if (value < 0) return;
            bool useGpu = value == 0;
            if (_settings.UseGpu == useGpu) return;
            _settings.UseGpu = useGpu;
            _settings.Save();
            OnPropertyChanged();
            _ = Backgrounds.ReloadModelAsync();
        }
    }

    public string AppVersion { get; } = "Vision " + (Assembly.GetEntryAssembly()?
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? string.Empty);

    public void Start()
    {
        if (!_settings.RememberSession)
        {
            _settings.LastBackground = null;
            _settings.LastSource = null;
        }

        StartVirtualCamera();
        _receiver.Start();
        _discovery.Start();
        _statsTimer.Start();
        Backgrounds.Load();
        TeleportStyles.Load();
        _ = Sources.LoadAsync();
    }

    [RelayCommand]
    private void RotateRight() => _pipeline.RotateClockwise();

    [RelayCommand]
    private void RotateLeft() => _pipeline.RotateCounterClockwise();

    [RelayCommand]
    private void Mirror() => _pipeline.ToggleMirror();

    [RelayCommand]
    private void ResetImage()
    {
        _pipeline.ResetRotation();
        _pipeline.SetMirror(DefaultMirror(_source));
    }

    [RelayCommand]
    private void TogglePanel(string panel) => ActivePanel = ActivePanel == panel ? null : panel;

    [RelayCommand]
    private void OpenRepository() =>
        Process.Start(new ProcessStartInfo("https://github.com/adamosmanski/Vision") { UseShellExecute = true });

    [RelayCommand]
    private void OpenSupport() =>
        Process.Start(new ProcessStartInfo("https://buycoffee.to/laos144") { UseShellExecute = true });

    private bool DefaultMirror(VideoSourceItem source) => source.IsPhone ? _settings.MirrorPhone : _settings.MirrorCameras;

    private void StartVirtualCamera()
    {
        try
        {
            _virtualCamera = new V4L2VirtualCamera();
            _virtualCameraText = () => Loc.T("VirtualCam.Active");
            IsVirtualCameraActive = true;
        }
        catch (VirtualCameraException ex) when (ex.Error == VirtualCameraError.MissingDevice)
        {
            _virtualCameraText = () => Loc.T("VirtualCam.LinuxMissing");
        }
        catch (VirtualCameraException ex)
        {
            _virtualCameraText = () => Loc.T("VirtualCam.Error", ex.Message);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            _virtualCameraText = () => Loc.T("VirtualCam.Error", ex.Message);
        }
        VirtualCameraStatus = _virtualCameraText();
    }

    private void SendVirtualCamera(byte[] frame)
    {
        var camera = _virtualCamera;
        if (camera is null) return;

        try
        {
            camera.Send(frame);
        }
        catch (VirtualCameraException ex)
        {
            if (Interlocked.CompareExchange(ref _virtualCamera, null, camera) == camera)
            {
                camera.Dispose();
                _virtualCameraText = () => Loc.T("VirtualCam.Error", ex.Message);
            }

            Dispatcher.UIThread.Post(() =>
            {
                IsVirtualCameraActive = false;
                VirtualCameraStatus = _virtualCameraText();
            });
        }
    }

    private void OnLanguageChanged()
    {
        VirtualCameraStatus = _virtualCameraText();
        OnPropertyChanged(nameof(TeleportHint));

        if (_source.IsPhone)
            Status = string.IsNullOrEmpty(_phoneStatus) ? Loc.T("Phone.Waiting") : _phoneStatus;
        else if (_camera is not null)
            Status = Loc.T("Camera.Active", _source.Name);
    }

    [RelayCommand(CanExecute = nameof(CanTeleport))]
    private void Teleport() => _pipeline.Teleport.Toggle();

    private bool CanTeleport() => Backgrounds.IsActive;

    private async Task SwitchSourceAsync(VideoSourceItem item)
    {
        await _switchLock.WaitAsync();
        try
        {
            _source = item;
            await StopCameraAsync();
            NotifySourceState();
            ClearOutput();
            _pipeline.ResetRotation();
            _pipeline.SetMirror(DefaultMirror(item));

            if (item.IsPhone)
            {
                Status = string.IsNullOrEmpty(_phoneStatus) ? Loc.T("Phone.Waiting") : _phoneStatus;
                return;
            }

            Status = Loc.T("Camera.Starting", item.Name);
            var camera = new LinuxLocalCamera();
            camera.FrameArrived += OnCameraFrame;
            camera.Failed += message =>
            {
                _cameraRunning = false;
                NotifySourceState();
                ClearOutput();
                Dispatcher.UIThread.Post(() => Status = Loc.T("Camera.Stopped", message));
            };

            try
            {
                await camera.StartAsync(item.Id);
                _camera = camera;
                _cameraRunning = true;
                NotifySourceState();
                Status = Loc.T("Camera.Active", item.Name);
            }
            catch (Exception ex)
            {
                camera.FrameArrived -= OnCameraFrame;
                await camera.DisposeAsync();
                Status = Loc.T("Camera.StartFailed", ex.Message);
            }
        }
        finally
        {
            _switchLock.Release();
        }
    }

    private async Task StopCameraAsync()
    {
        if (_camera is null) return;

        _cameraRunning = false;
        _camera.FrameArrived -= OnCameraFrame;
        await _camera.DisposeAsync();
        _camera = null;
    }

    private void OnCameraFrame(byte[] bgr, int width, int height)
    {
        _outputEnabled = true;
        Interlocked.Increment(ref _frameCount);
        _pipeline.SubmitBgr(bgr, width, height);
    }

    private void OnFrameReceived(byte[] jpeg, int deviceRotation)
    {
        if (!_source.IsPhone) return;

        _outputEnabled = true;
        Interlocked.Increment(ref _frameCount);
        Interlocked.Add(ref _byteCount, jpeg.Length);
        _pipeline.Submit(jpeg, deviceRotation);
    }

    private void OnFrameComposed(byte[] frame)
    {
        // Klatka, która dokończyła się już po rozłączeniu, nie może przywrócić starego obrazu.
        if (!_outputEnabled) return;

        SendVirtualCamera(frame);

        if (Interlocked.Exchange(ref _previewPending, 1) == 1) return;

        Buffer.BlockCopy(frame, 0, _previewBuffer, 0, OutputFormat.BufferSize);
        Dispatcher.UIThread.Post(() =>
        {
            if (_outputEnabled)
                WritePreview(_previewBuffer);
            Interlocked.Exchange(ref _previewPending, 0);
        });
    }

    private void WritePreview(byte[] frame)
    {
        // Avalonia nie ma publicznego PixelFormat.Bgr24; konwertujemy BGR24 -> BGRA8888 dla WriteableBitmap.
        for (int source = 0, target = 0; source < frame.Length; source += 3, target += 4)
        {
            _previewBgra[target] = frame[source];
            _previewBgra[target + 1] = frame[source + 1];
            _previewBgra[target + 2] = frame[source + 2];
            _previewBgra[target + 3] = 255;
        }

        const int sourceStride = OutputFormat.Width * 4;
        using (var framebuffer = _previewBitmap.Lock())
        {
            if (framebuffer.RowBytes == sourceStride)
            {
                Marshal.Copy(_previewBgra, 0, framebuffer.Address, _previewBgra.Length);
            }
            else
            {
                for (int y = 0; y < OutputFormat.Height; y++)
                    Marshal.Copy(_previewBgra, y * sourceStride, framebuffer.Address + y * framebuffer.RowBytes, sourceStride);
            }
        }
        OnPropertyChanged(nameof(Preview));
        PreviewUpdated?.Invoke();
    }

    /// <summary>Czy wybrane źródło (telefon lub kamera komputera) jest teraz połączone – kropka na pasku stanu.</summary>
    public bool IsSourceConnected => _source.IsPhone ? _phoneConnected : _cameraRunning;

    private void NotifySourceState() =>
        Dispatcher.UIThread.Post(() => OnPropertyChanged(nameof(IsSourceConnected)));

    private void ClearOutput()
    {
        _outputEnabled = false;
        SendVirtualCamera(_blankFrame);
        Dispatcher.UIThread.Post(() => WritePreview(_blankFrame));
    }

    private void UpdateStats()
    {
        var frames = Interlocked.Exchange(ref _frameCount, 0);
        var bytes = Interlocked.Exchange(ref _byteCount, 0);
        var bandwidth = _source.IsPhone ? $" · {bytes * 8 / 1_000_000.0:F1} Mb/s" : string.Empty;
        Stats = Loc.T("Stats.Format", frames, bandwidth, _pipeline.ProcessingMs, _pipeline.MattingMs);
    }

    public void Dispose()
    {
        _outputEnabled = false;
        _statsTimer.Stop();
        Loc.LanguageChanged -= OnLanguageChanged;
        if (_camera is { } camera)
        {
            camera.FrameArrived -= OnCameraFrame;
            Task.Run(() => camera.DisposeAsync().AsTask()).Wait(TimeSpan.FromSeconds(2));
        }
        _receiver.Dispose();
        _discovery.Dispose();
        _virtualCamera?.Dispose();
        Backgrounds.Dispose();
        _pipeline.Dispose();
        _previewBitmap.Dispose();
    }
}
