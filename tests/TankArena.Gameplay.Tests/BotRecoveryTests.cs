using System;
using System.Numerics;
using TankArena.Gameplay.Bots;

namespace TankArena.Gameplay.Tests;

internal static class BotRecoveryTests
{
    public static void Run()
    {
        DetectsThresholdAndBoundsRecovery();
        ProgressAndRangeHoldingDoNotTrigger();
        ReversalsAndAirborneResetObservation();
        AlternatesTurnsAndOpposesBlockedThrottle();
        LifecycleResetClearsManeuverAndHistory();
        InvalidInputsFailClosed();
    }

    private static void DetectsThresholdAndBoundsRecovery()
    {
        var rules = new BotRecoveryRules();
        Step(rules, Vector2.Zero, 0.0);
        Step(rules, new Vector2(0.249f, 0.0f), 0.99);
        Check(!rules.IsRecovering, "Recovery must not start before one second.");
        Step(rules, new Vector2(0.249f, 0.0f), 0.01);
        Check(rules.IsRecovering, "Sub-threshold displacement must trigger at one second.");
        Check(rules.RecoveryThrottle == -0.55f, "Forward blockage must request reverse.");
        for (int tick = 0; tick < 44; tick++)
        {
            Step(rules, Vector2.Zero, 1.0 / 60.0, throttle: 0.0f);
        }
        Check(rules.IsRecovering, "Normal range holding must not cut the maneuver short.");
        Step(rules, Vector2.Zero, 1.0 / 60.0);
        Check(!rules.IsRecovering, "Recovery must end after 45 ticks at 60 Hz.");
        Check(rules.RecoveryThrottle == 0.0f && rules.RecoveryTurn == 0.0f,
            "Completed recovery must clear its commands.");
        Step(rules, Vector2.Zero, 0.0);
        Step(rules, Vector2.Zero, 0.99);
        Check(!rules.IsRecovering, "Each attempt needs a new full detection interval.");
    }

    private static void ProgressAndRangeHoldingDoNotTrigger()
    {
        var rules = new BotRecoveryRules();
        Step(rules, Vector2.Zero, 0.0);
        for (int sample = 1; sample <= 10; sample++)
        {
            Step(rules, new Vector2(sample * 0.25f, 0.0f), 1.0);
            Check(!rules.IsRecovering && rules.StuckSeconds == 0.0,
                "Progress at the exact threshold must clear the timer.");
        }
        Step(rules, new Vector2(2.5f, 0.0f), 0.9);
        Step(rules, new Vector2(2.5f, 0.0f), 10.0, throttle: 0.0f);
        Check(!rules.IsRecovering && rules.StuckSeconds == 0.0,
            "Intentional range holding must reset detection.");
    }

    private static void ReversalsAndAirborneResetObservation()
    {
        var rules = new BotRecoveryRules();
        Step(rules, Vector2.Zero, 0.0);
        Step(rules, Vector2.Zero, 0.9);
        Step(rules, Vector2.Zero, 0.2, throttle: -0.55f);
        Check(!rules.IsRecovering && rules.StuckSeconds == 0.0,
            "Changing drive direction needs a fresh observation.");
        Step(rules, Vector2.Zero, 0.9, throttle: -0.55f);
        Step(rules, Vector2.Zero, 0.2, grounded: false);
        Check(!rules.IsRecovering && rules.StuckSeconds == 0.0,
            "Airborne time must not count as stuck.");
        Trigger(rules);
        Step(rules, Vector2.Zero, 0.1, grounded: false);
        Check(!rules.IsRecovering, "Leaving the ground must clear the maneuver.");
    }

    private static void AlternatesTurnsAndOpposesBlockedThrottle()
    {
        var rules = new BotRecoveryRules();
        Trigger(rules);
        float firstTurn = rules.RecoveryTurn;
        Check(firstTurn == 1.0f, "First attempt must have a deterministic turn.");
        Step(rules, Vector2.Zero, 2.0);
        Check(!rules.IsRecovering, "A long tick must still expire recovery.");
        Trigger(rules, -0.55f);
        Check(rules.RecoveryTurn == -firstTurn, "Next attempt must alternate turn.");
        Check(rules.RecoveryThrottle == 0.55f, "Reverse blockage must request forward.");
    }

    private static void LifecycleResetClearsManeuverAndHistory()
    {
        var rules = new BotRecoveryRules();
        Trigger(rules);
        rules.Reset();
        Check(!rules.IsRecovering && rules.StuckSeconds == 0.0
            && rules.RecoveryTurn == 0.0f && rules.RecoveryThrottle == 0.0f,
            "Lifecycle reset must clear all active recovery state.");
        Trigger(rules);
        Check(rules.RecoveryTurn == 1.0f, "Respawn must restart deterministic turn history.");
    }

    private static void InvalidInputsFailClosed()
    {
        var rules = new BotRecoveryRules();
        Trigger(rules);
        Step(rules, new Vector2(float.NaN, 0.0f), 0.1);
        Check(!rules.IsRecovering, "Invalid position must clear recovery.");
        rules.Step(Vector2.Zero, true, 1.0f, 1.0, 0.25f, 0.0f, 0.75f, 0.55f);
        Check(!rules.IsRecovering, "Zero detection duration must fail closed.");
    }

    private static void Trigger(BotRecoveryRules rules, float throttle = 0.65f)
    {
        Step(rules, Vector2.Zero, 0.0, throttle);
        for (int tick = 0; tick < 60; tick++)
        {
            Step(rules, Vector2.Zero, 1.0 / 60.0, throttle);
        }
        Check(rules.IsRecovering, "Blocked movement must trigger after 60 ticks.");
    }

    private static void Step(BotRecoveryRules rules, Vector2 position, double delta,
        float throttle = 0.65f, bool grounded = true)
    {
        rules.Step(position, grounded, throttle, delta, 0.25f, 1.0f, 0.75f, 0.55f);
    }

    private static void Check(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }
}
