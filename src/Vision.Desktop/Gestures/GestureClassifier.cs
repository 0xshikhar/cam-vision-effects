using System;

namespace Vision.Desktop.Gestures;

public readonly record struct LandmarkPoint(float X, float Y, float Z);

/// <summary>
/// Classifies 21-point MediaPipe hand landmarks into discrete trigger gestures.
/// </summary>
public static class GestureClassifier
{
    public const int LandmarkCount = 21;

    private const int Wrist = 0;
    private const int ThumbMcp = 2;
    private const int ThumbIp = 3;
    private const int ThumbTip = 4;
    private const int IndexMcp = 5;
    private const int IndexPip = 6;
    private const int IndexTip = 8;
    private const int MiddleMcp = 9;
    private const int MiddlePip = 10;
    private const int MiddleTip = 12;
    private const int RingMcp = 13;
    private const int RingPip = 14;
    private const int RingTip = 16;
    private const int PinkyMcp = 17;
    private const int PinkyPip = 18;
    private const int PinkyTip = 20;

    public static TeleportGesture? Classify(ReadOnlySpan<LandmarkPoint> landmarks)
    {
        if (landmarks.Length < LandmarkCount)
            return null;

        float palmScale = Distance2D(landmarks[Wrist], landmarks[MiddleMcp]);
        if (palmScale < 1e-3f)
            return null;

        bool indexExtended = IsFingerExtended(landmarks, IndexMcp, IndexPip, IndexTip);
        bool middleExtended = IsFingerExtended(landmarks, MiddleMcp, MiddlePip, MiddleTip);
        bool ringExtended = IsFingerExtended(landmarks, RingMcp, RingPip, RingTip);
        bool pinkyExtended = IsFingerExtended(landmarks, PinkyMcp, PinkyPip, PinkyTip);

        bool indexCurled = IsFingerCurled(landmarks, IndexMcp, IndexPip, IndexTip);
        bool middleCurled = IsFingerCurled(landmarks, MiddleMcp, MiddlePip, MiddleTip);
        bool ringCurled = IsFingerCurled(landmarks, RingMcp, RingPip, RingTip);
        bool pinkyCurled = IsFingerCurled(landmarks, PinkyMcp, PinkyPip, PinkyTip);

        bool thumbExtended = IsThumbExtended(landmarks, palmScale);

        if (indexExtended && middleExtended && ringCurled && pinkyCurled)
            return TeleportGesture.Peace;

        if (thumbExtended && indexExtended && middleExtended && ringExtended && pinkyExtended)
            return TeleportGesture.OpenPalm;

        if (thumbExtended && indexCurled && middleCurled && ringCurled && pinkyCurled)
            return TeleportGesture.ThumbsUp;

        return null;
    }

    private static bool IsFingerExtended(ReadOnlySpan<LandmarkPoint> landmarks, int mcp, int pip, int tip)
    {
        float wristToTip = Distance2D(landmarks[Wrist], landmarks[tip]);
        float wristToPip = Distance2D(landmarks[Wrist], landmarks[pip]);
        float mcpToTip = Distance2D(landmarks[mcp], landmarks[tip]);
        float mcpToPip = Distance2D(landmarks[mcp], landmarks[pip]);

        return wristToTip > wristToPip * 1.12f && mcpToTip > mcpToPip * 1.15f;
    }

    private static bool IsFingerCurled(ReadOnlySpan<LandmarkPoint> landmarks, int mcp, int pip, int tip)
    {
        float wristToTip = Distance2D(landmarks[Wrist], landmarks[tip]);
        float wristToPip = Distance2D(landmarks[Wrist], landmarks[pip]);
        float mcpToTip = Distance2D(landmarks[mcp], landmarks[tip]);
        float mcpToPip = Distance2D(landmarks[mcp], landmarks[pip]);

        return wristToTip < wristToPip * 1.05f || mcpToTip < mcpToPip * 1.05f;
    }

    private static bool IsThumbExtended(ReadOnlySpan<LandmarkPoint> landmarks, float palmScale)
    {
        float tipToPinkyMcp = Distance2D(landmarks[ThumbTip], landmarks[PinkyMcp]);
        float mcpToPinkyMcp = Distance2D(landmarks[ThumbMcp], landmarks[PinkyMcp]);
        float tipToIndexMcp = Distance2D(landmarks[ThumbTip], landmarks[IndexMcp]);
        float tipToIp = Distance2D(landmarks[ThumbTip], landmarks[ThumbIp]);

        return tipToPinkyMcp > mcpToPinkyMcp * 1.20f
            && tipToIndexMcp > palmScale * 0.45f
            && tipToIp > palmScale * 0.15f;
    }

    private static float Distance2D(in LandmarkPoint a, in LandmarkPoint b)
    {
        float dx = a.X - b.X;
        float dy = a.Y - b.Y;
        return MathF.Sqrt(dx * dx + dy * dy);
    }
}
