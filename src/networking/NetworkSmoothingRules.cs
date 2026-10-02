using System;
using System.Collections.Generic;
using TankArena.Gameplay.Input;

namespace TankArena.Networking;

public static class NetworkSmoothingRules
{
    public const double RemoteDelaySeconds = 0.1;
    public const double CorrectionSeconds = 0.08;
    public const float HardCorrectionDistance = 2;
    public const int MaximumSnapshots = 32;
    public const int MaximumPredictionSteps = 120;
    public static float Blend(double start, double end, double target) => end <= start ? 1 : (float)Math.Clamp((target - start) / (end - start), 0, 1);
    public static float AngleDifference(float from, float to) => (float)Math.IEEERemainder(to - from, Math.PI * 2);
    public static float RetainedCorrection(double delta) => (float)Math.Exp(-Math.Max(0, delta) / CorrectionSeconds);
}

public readonly record struct PredictedInput(int Sequence, TankInputIntent Intent);

/// <summary>Bounded local history. Server acknowledgement removes commands already represented by its state.</summary>
public sealed class PendingPredictionInputs
{
    private readonly List<PredictedInput> _steps = new();
    public IReadOnlyList<PredictedInput> Steps => _steps;
    public int OverflowCount { get; private set; }
    public void Add(int sequence, TankInputIntent intent)
    {
        if (_steps.Count == NetworkSmoothingRules.MaximumPredictionSteps) { _steps.RemoveAt(0); OverflowCount++; }
        _steps.Add(new PredictedInput(sequence, intent));
    }
    public void Acknowledge(int sequence) => _steps.RemoveAll(step => step.Sequence <= sequence);
    public void Clear() { _steps.Clear(); OverflowCount = 0; }
}
