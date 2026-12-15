using System;

namespace Vision.Desktop.Gestures;

/// <summary>
/// Tracks sustained gesture holds with brief frame-drop tolerance and post-trigger cooldown.
/// </summary>
public sealed class GestureHoldTracker
{
    private readonly TimeSpan _holdDuration;
    private readonly TimeSpan _cooldownDuration;
    private readonly TimeSpan _graceDuration;

    private TeleportGesture? _holdingGesture;
    private TimeSpan _holdStart;
    private TimeSpan _lastSeen;
    private TimeSpan _cooldownUntil = TimeSpan.MinValue;

    public GestureHoldTracker(
        TimeSpan? holdDuration = null,
        TimeSpan? cooldownDuration = null,
        TimeSpan? graceDuration = null)
    {
        _holdDuration = holdDuration ?? TimeSpan.FromMilliseconds(450);
        _cooldownDuration = cooldownDuration ?? TimeSpan.FromSeconds(2);
        _graceDuration = graceDuration ?? TimeSpan.FromMilliseconds(250);
    }

    public double HoldProgress { get; private set; }

    public void Reset()
    {
        _holdingGesture = null;
        HoldProgress = 0;
    }

    public bool Update(TeleportGesture? detected, TeleportGesture target, TimeSpan now, bool canTrigger)
    {
        if (!canTrigger)
        {
            Reset();
            return false;
        }

        if (now < _cooldownUntil)
        {
            Reset();
            return false;
        }

        if (detected == target)
        {
            if (_holdingGesture != target)
            {
                _holdingGesture = target;
                _holdStart = now;
            }

            _lastSeen = now;

            var held = now - _holdStart;
            HoldProgress = _holdDuration > TimeSpan.Zero
                ? Math.Clamp(held.TotalMilliseconds / _holdDuration.TotalMilliseconds, 0, 1)
                : 1;

            if (held >= _holdDuration)
            {
                _cooldownUntil = now + _cooldownDuration;
                Reset();
                return true;
            }

            return false;
        }

        if (_holdingGesture == target && now - _lastSeen <= _graceDuration)
            return false;

        Reset();
        return false;
    }
}
