using OpenCvSharp;

using Vision.Desktop;
using Vision.Desktop.Gestures;

namespace Vision.Desktop.Tests;

public class GestureTests
{
    [Fact]
    public void Classifier_RecognizesPeaceSign()
    {
        var hand = CreateHand(thumbExtended: false, indexExtended: true, middleExtended: true, ringExtended: false, pinkyExtended: false);
        Assert.Equal(TeleportGesture.Peace, GestureClassifier.Classify(hand));
    }

    [Fact]
    public void Classifier_RecognizesOpenPalm()
    {
        var hand = CreateHand(thumbExtended: true, indexExtended: true, middleExtended: true, ringExtended: true, pinkyExtended: true);
        Assert.Equal(TeleportGesture.OpenPalm, GestureClassifier.Classify(hand));
    }

    [Fact]
    public void Classifier_RecognizesThumbsUp()
    {
        var hand = CreateHand(thumbExtended: true, indexExtended: false, middleExtended: false, ringExtended: false, pinkyExtended: false);
        Assert.Equal(TeleportGesture.ThumbsUp, GestureClassifier.Classify(hand));
    }

    [Fact]
    public void Classifier_ReturnsNullForClosedFistOrSingleFinger()
    {
        var fist = CreateHand(thumbExtended: false, indexExtended: false, middleExtended: false, ringExtended: false, pinkyExtended: false);
        var pointing = CreateHand(thumbExtended: false, indexExtended: true, middleExtended: false, ringExtended: false, pinkyExtended: false);

        Assert.Null(GestureClassifier.Classify(fist));
        Assert.Null(GestureClassifier.Classify(pointing));
    }

    [Fact]
    public void Classifier_IsRotationInvariant()
    {
        var hand = CreateHand(thumbExtended: false, indexExtended: true, middleExtended: true, ringExtended: false, pinkyExtended: false);
        var rotated = Rotate(hand, MathF.PI / 3f);

        Assert.Equal(TeleportGesture.Peace, GestureClassifier.Classify(rotated));
    }

    [Fact]
    public void HoldTracker_RequiresSustainedHoldAndAppliesCooldown()
    {
        var tracker = new GestureHoldTracker(
            holdDuration: TimeSpan.FromMilliseconds(400),
            cooldownDuration: TimeSpan.FromSeconds(2),
            graceDuration: TimeSpan.FromMilliseconds(200));

        Assert.False(tracker.Update(TeleportGesture.Peace, TeleportGesture.Peace, TimeSpan.FromMilliseconds(0), canTrigger: true));
        Assert.False(tracker.Update(TeleportGesture.Peace, TeleportGesture.Peace, TimeSpan.FromMilliseconds(200), canTrigger: true));

        // Brief single missed frame within grace period should preserve hold progress
        Assert.False(tracker.Update(null, TeleportGesture.Peace, TimeSpan.FromMilliseconds(300), canTrigger: true));
        Assert.True(tracker.Update(TeleportGesture.Peace, TeleportGesture.Peace, TimeSpan.FromMilliseconds(420), canTrigger: true));

        // Holding continuously or re-detecting during cooldown must not retrigger
        Assert.False(tracker.Update(TeleportGesture.Peace, TeleportGesture.Peace, TimeSpan.FromMilliseconds(700), canTrigger: true));
        Assert.False(tracker.Update(TeleportGesture.Peace, TeleportGesture.Peace, TimeSpan.FromMilliseconds(1500), canTrigger: true));

        // After cooldown, a fresh hold triggers again
        Assert.False(tracker.Update(TeleportGesture.Peace, TeleportGesture.Peace, TimeSpan.FromMilliseconds(2500), canTrigger: true));
        Assert.True(tracker.Update(TeleportGesture.Peace, TeleportGesture.Peace, TimeSpan.FromMilliseconds(2950), canTrigger: true));
    }

    [Fact]
    public void HoldTracker_ResetsWhenCannotTrigger()
    {
        var tracker = new GestureHoldTracker(holdDuration: TimeSpan.FromMilliseconds(300));

        Assert.False(tracker.Update(TeleportGesture.OpenPalm, TeleportGesture.OpenPalm, TimeSpan.FromMilliseconds(0), canTrigger: true));
        Assert.False(tracker.Update(TeleportGesture.OpenPalm, TeleportGesture.OpenPalm, TimeSpan.FromMilliseconds(200), canTrigger: false));
        Assert.False(tracker.Update(TeleportGesture.OpenPalm, TeleportGesture.OpenPalm, TimeSpan.FromMilliseconds(350), canTrigger: true));
        Assert.True(tracker.Update(TeleportGesture.OpenPalm, TeleportGesture.OpenPalm, TimeSpan.FromMilliseconds(700), canTrigger: true));
    }

    [Fact]
    public void HoldTracker_ResetsAfterGracePeriodAndOnTargetChange()
    {
        var tracker = new GestureHoldTracker(
            holdDuration: TimeSpan.FromMilliseconds(300),
            graceDuration: TimeSpan.FromMilliseconds(150));

        Assert.False(tracker.Update(TeleportGesture.ThumbsUp, TeleportGesture.ThumbsUp, TimeSpan.FromMilliseconds(0), canTrigger: true));
        Assert.False(tracker.Update(null, TeleportGesture.ThumbsUp, TimeSpan.FromMilliseconds(200), canTrigger: true));
        Assert.Equal(0, tracker.HoldProgress);

        Assert.False(tracker.Update(TeleportGesture.ThumbsUp, TeleportGesture.ThumbsUp, TimeSpan.FromMilliseconds(250), canTrigger: true));
        Assert.False(tracker.Update(TeleportGesture.ThumbsUp, TeleportGesture.Peace, TimeSpan.FromMilliseconds(350), canTrigger: true));
        Assert.Equal(0, tracker.HoldProgress);
    }

    [Fact]
    public void Detector_LoadsOnnxModelsAndProcessesFrame()
    {
        using var detector = new HandGestureDetector(AppPaths.PalmModel, AppPaths.HandLandmarkModel, useGpu: true);
        using var blank = new Mat(720, 1280, MatType.CV_8UC3, Scalar.Black);

        var result = detector.Detect(blank);
        Assert.Null(result);
    }

    private static LandmarkPoint[] CreateHand(
        bool thumbExtended,
        bool indexExtended,
        bool middleExtended,
        bool ringExtended,
        bool pinkyExtended)
    {
        var pts = new LandmarkPoint[21];
        pts[0] = new(112, 190, 0); // Wrist

        // Thumb (1..4)
        pts[1] = new(95, 175, 0);
        pts[2] = new(82, 155, 0);
        if (thumbExtended)
        {
            pts[3] = new(62, 138, 0);
            pts[4] = new(44, 122, 0);
        }
        else
        {
            pts[3] = new(92, 148, 0);
            pts[4] = new(105, 145, 0);
        }

        SetFinger(pts, 5, x: 92, extended: indexExtended);
        SetFinger(pts, 9, x: 108, extended: middleExtended);
        SetFinger(pts, 13, x: 124, extended: ringExtended);
        SetFinger(pts, 17, x: 140, extended: pinkyExtended);

        return pts;
    }

    private static void SetFinger(LandmarkPoint[] pts, int mcpIndex, float x, bool extended)
    {
        pts[mcpIndex] = new(x, 125, 0);
        if (extended)
        {
            pts[mcpIndex + 1] = new(x, 95, 0);
            pts[mcpIndex + 2] = new(x, 70, 0);
            pts[mcpIndex + 3] = new(x, 45, 0);
        }
        else
        {
            pts[mcpIndex + 1] = new(x, 108, 0);
            pts[mcpIndex + 2] = new(x, 128, 0);
            pts[mcpIndex + 3] = new(x, 142, 0);
        }
    }

    private static LandmarkPoint[] Rotate(LandmarkPoint[] pts, float radians)
    {
        float cos = MathF.Cos(radians);
        float sin = MathF.Sin(radians);
        var result = new LandmarkPoint[pts.Length];
        for (int i = 0; i < pts.Length; i++)
        {
            float dx = pts[i].X - 112f;
            float dy = pts[i].Y - 112f;
            result[i] = new(112f + dx * cos - dy * sin, 112f + dx * sin + dy * cos, pts[i].Z);
        }
        return result;
    }
}
