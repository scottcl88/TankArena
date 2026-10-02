using System;
using TankArena.Gameplay.Input;
using TankArena.Networking;

namespace TankArena.Gameplay.Tests;

internal static class NetworkSmoothingTests
{
    public static void Run()
    {
        Check(NetworkSmoothingRules.Blend(1, 2, 0) == 0, "Playback extrapolated backwards");
        Check(NetworkSmoothingRules.Blend(1, 2, 3) == 1, "Playback extrapolated past available state");
        Check(NetworkSmoothingRules.Blend(1, 2, 1.5) == 0.5f, "Interpolation midpoint incorrect");
        Check(NetworkSmoothingRules.Blend(2, 2, 2) == 1, "Single snapshot undefined");
        float difference = NetworkSmoothingRules.AngleDifference(179 * MathF.PI / 180, -179 * MathF.PI / 180);
        Check(Math.Abs(difference - 2 * MathF.PI / 180) < 0.00001f, "Heading took long path across wrap");
        float oneFrame = NetworkSmoothingRules.RetainedCorrection(0.1);
        float twoFrames = MathF.Pow(NetworkSmoothingRules.RetainedCorrection(0.05), 2);
        Check(Math.Abs(oneFrame - twoFrames) < 0.00001f && oneFrame > 0 && oneFrame < 1, "Correction depends on frame count");
        var history = new PendingPredictionInputs();
        for (int i = 1; i <= 125; i++) history.Add(i, TankInputIntent.None);
        Check(history.Steps.Count == 120 && history.OverflowCount == 5 && history.Steps[0].Sequence == 6, "Prediction history unbounded");
        history.Acknowledge(100);
        Check(history.Steps.Count == 25 && history.Steps[0].Sequence == 101, "Acknowledged commands replayed");
        history.Acknowledge(99);
        Check(history.Steps.Count == 25, "Older ack changed pending history");
        history.Acknowledge(125);
        Check(history.Steps.Count == 0, "Latest ack did not clear history");
        history.Add(126, new TankInputIntent(1, 0, true, false, 2));
        Check(history.Steps[0].Intent.JumpPressed && history.Steps[0].Intent.LookYawDeltaDegrees == 2, "History lost one-shot intent");
        history.Clear();
        Check(history.OverflowCount == 0 && history.Steps.Count == 0, "Reset retained prediction history");
    }
    private static void Check(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
