using System;
using TankArena.Gameplay.Aim;
using TankArena.Gameplay.Bots;
using TankArena.Gameplay.Combat;
using TankArena.Gameplay.Input;
using TankArena.Gameplay.Movement;
using TankArena.Gameplay.Weapons;
using NumericsVector3 = System.Numerics.Vector3;

namespace TankArena.Gameplay.Tests;

internal static class Program
{
    private const float Tolerance = 0.0001f;
    private const float PhysicsDelta = 1.0f / 60.0f;

    public static int Main()
    {
        try
        {
            ConnectionProtocolTests.Run();
            ServerSettingsTests.Run();
            ServerOperatorTests.Run();
            SavedServerListTests.Run();
            HostInviteAddressesTests.Run();
            PlayerPreferencesTests.Run();
            FfaMatchRulesTests.Run();
            PlayerNameRulesTests.Run();
            CombatToneSynthesisTests.Run();
            PlayerSpawnSlotsTests.Run();
            NetworkIntentBufferTests.Run();
            NetworkFireRequestGateTests.Run();
            NetworkSmoothingTests.Run();
            BotRecoveryTests.Run();
            EncounterTests.Run();
            BotNavigationDodgeTests.Run();
            InputIntentClampsAxes();
            MouseYawMapsToTankTurn();
            NegativeMouseSensitivityIsDisabled();
            TargetSpeedUsesIndependentForwardAndReverseLimits();
            ForwardAccelerationReachesConfiguredSpeed();
            GroundDecelerationStopsWithoutOvershoot();
            DirectionChangeCrossesZeroWithoutOvershoot();
            GroundedJumpAppliesConfiguredImpulse();
            AirborneGravityChangesVerticalVelocity();
            AirborneJumpDoesNotResetVerticalVelocity();
            GroundedTankHasNoResidualVerticalVelocity();
            WeaponRulesAllowAvailableShot();
            WeaponRulesRejectCooldownAndActiveLimit();
            WeaponCooldownStopsAtZero();
            VulnerableTankAcceptsProjectileHit();
            SpawnProtectionRejectsProjectileHit();
            LifecycleRecoveryDetectsInvalidPositions();
            RicochetReflectsAcrossSurfaceNormal();
            RicochetLimitIsEnforced();
            RicochetRejectsInvalidVectors();
            BotSteeringScalesAndClampsTurnInput();
            BotOnlyFiresInsideAimTolerance();
            BotRequiresLineOfSightToFire();
            BotApproachesRetreatsAndHoldsRange();
            BotMovesWhileTurningTowardTarget();
            BotRejectsInvalidRangeConfiguration();

            Console.WriteLine("TankArena gameplay math tests passed.");
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception.Message);
            return 1;
        }
    }

    private static void MouseYawMapsToTankTurn()
    {
        float yawDeltaDegrees = TankAimMath.GetMouseYawDeltaDegrees(
            mouseDeltaX: 100.0f,
            sensitivityDegreesPerPixel: 0.12f);

        AssertNearlyEqual(12.0f, yawDeltaDegrees, "Mouse-driven tank yaw");
    }

    private static void NegativeMouseSensitivityIsDisabled()
    {
        float yawDeltaDegrees = TankAimMath.GetMouseYawDeltaDegrees(
            mouseDeltaX: 100.0f,
            sensitivityDegreesPerPixel: -0.12f);

        AssertNearlyEqual(0.0f, yawDeltaDegrees, "Negative mouse sensitivity");
    }

    private static void InputIntentClampsAxes()
    {
        TankInputIntent intent = new(
            throttle: 2.0f,
            turn: -3.0f,
            jumpPressed: true,
            fireRequested: true,
            lookYawDeltaDegrees: 7.5f);

        AssertNearlyEqual(1.0f, intent.Throttle, nameof(intent.Throttle));
        AssertNearlyEqual(-1.0f, intent.Turn, nameof(intent.Turn));
        Assert(intent.JumpPressed, "JumpPressed should preserve the input value.");
        Assert(intent.FireRequested, "FireRequested should preserve the input value.");
        AssertNearlyEqual(7.5f, intent.LookYawDeltaDegrees, nameof(intent.LookYawDeltaDegrees));
    }

    private static void WeaponRulesAllowAvailableShot()
    {
        Assert(
            TankWeaponRules.CanFire(0.0f, 0, 1),
            "A weapon with no cooldown and an open active slot should fire.");
    }

    private static void WeaponRulesRejectCooldownAndActiveLimit()
    {
        Assert(
            !TankWeaponRules.CanFire(0.01f, 0, 1),
            "A weapon still on cooldown should not fire.");
        Assert(
            !TankWeaponRules.CanFire(0.0f, 1, 1),
            "A weapon at its active projectile limit should not fire.");
    }

    private static void WeaponCooldownStopsAtZero()
    {
        float cooldown = TankWeaponRules.StepCooldown(0.1f, 0.2f);
        AssertNearlyEqual(0.0f, cooldown, "Weapon cooldown floor");
    }

    private static void VulnerableTankAcceptsProjectileHit()
    {
        Assert(
            TankLifecycleRules.CanReceiveProjectileHit(
                isConfigured: true,
                isDestroyed: false,
                isSpawnProtected: false),
            "A configured vulnerable tank should accept a projectile hit.");
    }

    private static void SpawnProtectionRejectsProjectileHit()
    {
        Assert(
            !TankLifecycleRules.CanReceiveProjectileHit(
                isConfigured: true,
                isDestroyed: false,
                isSpawnProtected: true),
            "A spawn-protected tank should reject a projectile hit.");
        Assert(
            !TankLifecycleRules.CanReceiveProjectileHit(
                isConfigured: true,
                isDestroyed: true,
                isSpawnProtected: false),
            "A destroyed tank should reject another projectile hit.");
    }

    private static void LifecycleRecoveryDetectsInvalidPositions()
    {
        Assert(
            TankLifecycleRules.IsOutsideRecoveryBounds(
                worldY: -11.0f,
                planarDistanceFromSpawn: 0.0f,
                minimumWorldY: -10.0f,
                maximumPlanarDistanceFromSpawn: 40.0f),
            "A tank below the recovery height should be recovered.");
        Assert(
            TankLifecycleRules.IsOutsideRecoveryBounds(
                worldY: 0.0f,
                planarDistanceFromSpawn: 41.0f,
                minimumWorldY: -10.0f,
                maximumPlanarDistanceFromSpawn: 40.0f),
            "A tank too far from its spawn should be recovered.");
        Assert(
            !TankLifecycleRules.IsOutsideRecoveryBounds(
                worldY: 0.0f,
                planarDistanceFromSpawn: 10.0f,
                minimumWorldY: -10.0f,
                maximumPlanarDistanceFromSpawn: 40.0f),
            "A tank inside valid world bounds should not be recovered.");
    }

    private static void RicochetReflectsAcrossSurfaceNormal()
    {
        NumericsVector3 reflected = ProjectileRicochetMath.Reflect(
            new NumericsVector3(1.0f, 0.0f, -1.0f),
            NumericsVector3.UnitZ);
        float diagonal = 1.0f / MathF.Sqrt(2.0f);

        AssertNearlyEqual(diagonal, reflected.X, "Ricochet reflected X");
        AssertNearlyEqual(0.0f, reflected.Y, "Ricochet reflected Y");
        AssertNearlyEqual(diagonal, reflected.Z, "Ricochet reflected Z");
    }

    private static void RicochetLimitIsEnforced()
    {
        Assert(
            ProjectileRicochetMath.CanRicochet(0, 3),
            "A fresh projectile should use its available ricochet.");
        Assert(
            ProjectileRicochetMath.CanRicochet(2, 3),
            "A projectile below its ricochet limit should keep reflecting.");
        Assert(
            !ProjectileRicochetMath.CanRicochet(3, 3),
            "A finite exhausted budget must stop reflecting (world passes through).");
        Assert(ProjectileRicochetMath.CanRicochet(1000, -1), "Unlimited bounces must remain available.");
        Assert(!ProjectileRicochetMath.CanRicochet(0, -2), "Invalid negative budget must be rejected.");
        Assert(
            !ProjectileRicochetMath.CanRicochet(-1, 3),
            "A negative ricochet count should be rejected.");
    }

    private static void RicochetRejectsInvalidVectors()
    {
        NumericsVector3 reflected = ProjectileRicochetMath.Reflect(
            NumericsVector3.UnitZ,
            NumericsVector3.Zero);

        Assert(reflected == NumericsVector3.Zero, "A zero surface normal should not reflect.");
    }

    private static void BotSteeringScalesAndClampsTurnInput()
    {
        AssertNearlyEqual(
            0.5f,
            BotSteeringRules.GetTurnInput(15.0f, 30.0f),
            "Bot partial right turn");
        AssertNearlyEqual(
            -1.0f,
            BotSteeringRules.GetTurnInput(-60.0f, 30.0f),
            "Bot clamped left turn");
        AssertNearlyEqual(
            0.0f,
            BotSteeringRules.GetTurnInput(15.0f, 0.0f),
            "Bot invalid full-turn angle");
    }

    private static void BotOnlyFiresInsideAimTolerance()
    {
        Assert(
            BotSteeringRules.ShouldFire(4.5f, 5.0f),
            "Bot should fire when aligned inside its tolerance.");
        Assert(
            !BotSteeringRules.ShouldFire(-5.5f, 5.0f),
            "Bot should hold fire outside its tolerance.");
    }

    private static void BotRequiresLineOfSightToFire()
    {
        Assert(
            BotSteeringRules.ShouldFireAtVisibleTarget(
                headingErrorDegrees: 2.0f,
                fireToleranceDegrees: 5.0f,
                hasLineOfSight: true),
            "Aligned bot should fire at a visible target.");
        Assert(
            !BotSteeringRules.ShouldFireAtVisibleTarget(
                headingErrorDegrees: 2.0f,
                fireToleranceDegrees: 5.0f,
                hasLineOfSight: false),
            "Bot should not fire through blocking geometry.");
        Assert(
            !BotSteeringRules.ShouldFireAtVisibleTarget(
                headingErrorDegrees: 7.0f,
                fireToleranceDegrees: 5.0f,
                hasLineOfSight: true),
            "Visible target still requires aim alignment.");
    }

    private static void BotApproachesRetreatsAndHoldsRange()
    {
        AssertNearlyEqual(
            0.65f,
            GetBotThrottle(targetDistance: 14.0f),
            "Bot approach throttle");
        AssertNearlyEqual(
            -0.55f,
            GetBotThrottle(targetDistance: 4.0f),
            "Bot retreat throttle");
        AssertNearlyEqual(
            0.0f,
            GetBotThrottle(targetDistance: 8.0f),
            "Bot hold-range throttle");
    }

    private static void BotMovesWhileTurningTowardTarget()
    {
        AssertNearlyEqual(
            0.65f,
            GetBotThrottle(targetDistance: 14.0f),
            "Bot throttle while steering");
    }

    private static void BotRejectsInvalidRangeConfiguration()
    {
        float throttle = BotSteeringRules.GetThrottleInput(
            targetDistance: 14.0f,
            retreatDistance: 12.0f,
            approachDistance: 6.0f,
            approachThrottle: 0.65f,
            retreatThrottle: 0.55f);

        AssertNearlyEqual(0.0f, throttle, "Invalid bot range configuration");
    }

    private static float GetBotThrottle(float targetDistance)
    {
        return BotSteeringRules.GetThrottleInput(
            targetDistance: targetDistance,
            retreatDistance: 6.0f,
            approachDistance: 11.0f,
            approachThrottle: 0.65f,
            retreatThrottle: 0.55f);
    }

    private static void TargetSpeedUsesIndependentForwardAndReverseLimits()
    {
        AssertNearlyEqual(14.0f, TankMotorMath.GetTargetSpeed(1.0f, 14.0f, 9.0f), "Full forward speed");
        AssertNearlyEqual(-9.0f, TankMotorMath.GetTargetSpeed(-1.0f, 14.0f, 9.0f), "Full reverse speed");
        AssertNearlyEqual(7.0f, TankMotorMath.GetTargetSpeed(0.5f, 14.0f, 9.0f), "Half forward speed");
        AssertNearlyEqual(-4.5f, TankMotorMath.GetTargetSpeed(-0.5f, 14.0f, 9.0f), "Half reverse speed");
    }

    private static void ForwardAccelerationReachesConfiguredSpeed()
    {
        float speed = 0.0f;

        for (int tick = 0; tick < 42; tick++)
        {
            speed = Step(speed, 1.0f);
        }

        AssertNearlyEqual(14.0f, speed, "Forward acceleration after 0.7 seconds");
    }

    private static void GroundDecelerationStopsWithoutOvershoot()
    {
        float speed = 14.0f;

        for (int tick = 0; tick < 35; tick++)
        {
            speed = Step(speed, 0.0f);
        }

        AssertNearlyEqual(0.0f, speed, "Ground deceleration after 35 ticks");
    }

    private static void DirectionChangeCrossesZeroWithoutOvershoot()
    {
        float speed = 14.0f;

        for (int tick = 0; tick < 69; tick++)
        {
            speed = Step(speed, -1.0f);
        }

        AssertNearlyEqual(-9.0f, speed, "Forward-to-reverse transition after 69 ticks");
    }

    private static void GroundedJumpAppliesConfiguredImpulse()
    {
        float verticalVelocity = TankJumpMath.StepVerticalVelocity(
            currentVerticalVelocity: -2.0f,
            isGrounded: true,
            jumpPressed: true,
            jumpVelocity: 9.0f,
            gravity: 24.0f,
            deltaSeconds: PhysicsDelta);

        AssertNearlyEqual(9.0f, verticalVelocity, "Grounded jump impulse");
    }

    private static void AirborneGravityChangesVerticalVelocity()
    {
        float verticalVelocity = TankJumpMath.StepVerticalVelocity(
            currentVerticalVelocity: 9.0f,
            isGrounded: false,
            jumpPressed: false,
            jumpVelocity: 9.0f,
            gravity: 24.0f,
            deltaSeconds: PhysicsDelta);

        AssertNearlyEqual(8.6f, verticalVelocity, "Airborne gravity after one tick");
    }

    private static void AirborneJumpDoesNotResetVerticalVelocity()
    {
        float verticalVelocity = TankJumpMath.StepVerticalVelocity(
            currentVerticalVelocity: 3.0f,
            isGrounded: false,
            jumpPressed: true,
            jumpVelocity: 9.0f,
            gravity: 24.0f,
            deltaSeconds: PhysicsDelta);

        AssertNearlyEqual(2.6f, verticalVelocity, "Airborne repeated jump input");
    }

    private static void GroundedTankHasNoResidualVerticalVelocity()
    {
        float verticalVelocity = TankJumpMath.StepVerticalVelocity(
            currentVerticalVelocity: -4.0f,
            isGrounded: true,
            jumpPressed: false,
            jumpVelocity: 9.0f,
            gravity: 24.0f,
            deltaSeconds: PhysicsDelta);

        AssertNearlyEqual(0.0f, verticalVelocity, "Grounded vertical velocity");
    }

    private static float Step(float currentSpeed, float throttle)
    {
        return TankMotorMath.StepForwardSpeed(
            currentSpeed,
            throttle,
            maxForwardSpeed: 14.0f,
            maxReverseSpeed: 9.0f,
            acceleration: 20.0f,
            groundDeceleration: 24.0f,
            deltaSeconds: PhysicsDelta);
    }

    private static void AssertNearlyEqual(float expected, float actual, string description)
    {
        if (Math.Abs(expected - actual) > Tolerance)
        {
            throw new InvalidOperationException(
                $"{description}: expected {expected}, received {actual}.");
        }
    }

    private static void Assert(bool condition, string description)
    {
        if (!condition)
        {
            throw new InvalidOperationException(description);
        }
    }
}
