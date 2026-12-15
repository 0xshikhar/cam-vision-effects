using System;
using System.Diagnostics;

using OpenCvSharp;

using Vision.Desktop.Effects.Teleport;
using Vision.Desktop.Video;

namespace Vision.Desktop.Gestures;

/// <summary>
/// Runs asynchronous, throttled hand-gesture detection on pre-composited camera frames
/// and triggers teleportation when the configured gesture is held steady.
/// </summary>
public sealed class GestureTeleportService : IDisposable
{
    private static readonly TimeSpan SampleInterval = TimeSpan.FromMilliseconds(120);

    private readonly Lock _detectorLock = new();
    private readonly Lock _trackerLock = new();
    private readonly SemaphoreSlim _loadLock = new(1, 1);
    private readonly GestureHoldTracker _tracker = new();
    private readonly byte[] _frameCopy = new byte[OutputFormat.BufferSize];
    private readonly long _startTimestamp = Stopwatch.GetTimestamp();

    private HandGestureDetector? _detector;
    private long _lastSampleTicks;
    private int _busy;
    private volatile bool _disposed;
    private volatile bool _isEnabled;
    private volatile bool _canTrigger;
    private volatile bool _useGpu = true;
    private int _targetGesture = (int)TeleportGesture.Peace;

    public bool IsEnabled
    {
        get => _isEnabled;
        set => _isEnabled = value;
    }

    public bool CanTrigger
    {
        get => _canTrigger;
        set => _canTrigger = value;
    }

    public TeleportGesture TargetGesture
    {
        get => (TeleportGesture)Volatile.Read(ref _targetGesture);
        set => Volatile.Write(ref _targetGesture, (int)value);
    }

    public bool UseGpu
    {
        get => _useGpu;
        set => _useGpu = value;
    }

    public event Action<TeleportGesture>? Triggered;

    public event Action<string>? LoadFailed;

    public async Task EnsureLoadedAsync()
    {
        if (_disposed || !IsEnabled || !CanTrigger || _detector is not null)
            return;

        if (!await TryEnterLoadLockAsync())
            return;

        try
        {
            if (_disposed || !IsEnabled || !CanTrigger || _detector is not null)
                return;

            var detector = await Task.Run(() =>
                new HandGestureDetector(AppPaths.PalmModel, AppPaths.HandLandmarkModel, UseGpu));

            lock (_detectorLock)
            {
                if (_disposed)
                {
                    detector.Dispose();
                    return;
                }
                _detector = detector;
            }
        }
        catch (Exception ex)
        {
            if (!_disposed)
                LoadFailed?.Invoke(ex.Message);
        }
        finally
        {
            TryReleaseLoadLock();
        }
    }

    public async Task ReloadModelAsync()
    {
        if (_disposed || !await TryEnterLoadLockAsync())
            return;

        try
        {
            lock (_detectorLock)
            {
                _detector?.Dispose();
                _detector = null;
            }
        }
        finally
        {
            TryReleaseLoadLock();
        }

        await EnsureLoadedAsync();
    }

    private async Task<bool> TryEnterLoadLockAsync()
    {
        try
        {
            await _loadLock.WaitAsync();
            return !_disposed;
        }
        catch (ObjectDisposedException)
        {
            return false;
        }
    }

    private void TryReleaseLoadLock()
    {
        try
        {
            _loadLock.Release();
        }
        catch (ObjectDisposedException)
        {
        }
    }

    public void Submit(byte[] bgrFrame, TeleportEffect teleport)
    {
        if (_disposed || !IsEnabled || !CanTrigger)
            return;

        bool hasDetector;
        lock (_detectorLock)
            hasDetector = _detector is not null;
        if (!hasDetector)
            return;

        long nowTicks = Stopwatch.GetTimestamp();
        long prevTicks = Volatile.Read(ref _lastSampleTicks);
        if (prevTicks != 0 && Stopwatch.GetElapsedTime(prevTicks, nowTicks) < SampleInterval)
            return;

        if (Interlocked.Exchange(ref _busy, 1) == 1)
            return;

        Volatile.Write(ref _lastSampleTicks, nowTicks);
        Buffer.BlockCopy(bgrFrame, 0, _frameCopy, 0, OutputFormat.BufferSize);

        _ = Task.Run(() =>
        {
            try
            {
                DetectAndUpdate(teleport);
            }
            finally
            {
                Interlocked.Exchange(ref _busy, 0);
            }
        });
    }

    public void ResetTracking()
    {
        lock (_trackerLock)
            _tracker.Reset();
    }

    private void DetectAndUpdate(TeleportEffect teleport)
    {
        TeleportGesture? detected;
        lock (_detectorLock)
        {
            if (_detector is null || _disposed)
                return;

            using var mat = Mat.FromPixelData(OutputFormat.Height, OutputFormat.Width, MatType.CV_8UC3, _frameCopy);
            detected = _detector.Detect(mat);
        }

        var now = Stopwatch.GetElapsedTime(_startTimestamp);
        bool ready = CanTrigger && teleport.Current is TeleportEffect.State.Visible or TeleportEffect.State.Gone;
        bool triggered;
        var target = TargetGesture;
        lock (_trackerLock)
            triggered = _tracker.Update(detected, target, now, ready);

        if (triggered)
        {
            teleport.Toggle();
            Triggered?.Invoke(target);
        }
    }

    public void Dispose()
    {
        _disposed = true;
        lock (_detectorLock)
        {
            _detector?.Dispose();
            _detector = null;
        }
        _loadLock.Dispose();
    }
}
