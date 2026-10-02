using Godot;
using TankArena.Gameplay.Input;

namespace TankArena.Gameplay.Movement;

/// <summary>
/// Applies standard tank movement intent to the authoritative physics body.
/// Presentation nodes remain children and do not determine movement outcomes.
/// </summary>
public partial class TankMotor : CharacterBody3D
{
    [Export]
    public TankMovementTuning Tuning { get; set; } = null!;

    [Export]
    public NodePath IntentSourcePath { get; set; } = new("InputReader");

    [Export]
    public NodePath CollisionShapePath { get; set; } = new("Collision");

    public float ForwardSpeed { get; private set; }

    public bool IsCollisionReady { get; private set; }

    public int LastSlideCollisionCount { get; private set; }

    private ITankIntentSource _intentSource = null!;
    private CollisionShape3D _collisionShape = null!;

    public override void _Ready()
    {
        Node intentSourceNode = GetNodeOrNull<Node>(IntentSourcePath);
        _intentSource = intentSourceNode as ITankIntentSource;
        _collisionShape = GetNodeOrNull<CollisionShape3D>(CollisionShapePath);

        if (_intentSource is null || _collisionShape is null)
        {
            GD.PushError(
                $"{Name} requires an ITankIntentSource and CollisionShape3D.");
            SetPhysicsProcess(false);
            return;
        }

        if (Tuning is null)
        {
            GD.PushError($"{Name} requires a TankMovementTuning resource.");
            SetPhysicsProcess(false);
            return;
        }

        IsCollisionReady = !_collisionShape.Disabled
            && CollisionLayer != 0
            && CollisionMask != 0;
        if (!IsCollisionReady)
        {
            GD.PushError(
                $"{Name} requires an enabled collision shape and non-zero " +
                "collision layer/mask values.");
            SetPhysicsProcess(false);
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        SimulateIntent(_intentSource.CurrentIntent, delta);
    }

    public void SimulateIntent(TankInputIntent intent, double delta, bool? groundedOverride = null)
    {
        float deltaSeconds = (float)delta;
        bool isGrounded = groundedOverride ?? IsOnFloor();
        Vector3 horizontalVelocity = new(Velocity.X, 0.0f, Velocity.Z);

        if (isGrounded)
        {
            ApplyChassisTurn(intent.Turn, deltaSeconds);

            ForwardSpeed = TankMotorMath.StepForwardSpeed(
                ForwardSpeed,
                intent.Throttle,
                Tuning.MaxForwardSpeed,
                Tuning.MaxReverseSpeed,
                Tuning.Acceleration,
                Tuning.GroundDeceleration,
                deltaSeconds);
        }

        ApplyLookYaw(intent.LookYawDeltaDegrees);

        if (isGrounded)
        {
            Vector3 forward = -GlobalTransform.Basis.Z;
            forward.Y = 0.0f;
            forward = forward.Normalized();

            horizontalVelocity = forward * ForwardSpeed;
        }

        float verticalVelocity = TankJumpMath.StepVerticalVelocity(
            Velocity.Y,
            isGrounded,
            intent.JumpPressed,
            Tuning.JumpVelocity,
            Tuning.Gravity,
            deltaSeconds);

        Velocity = new Vector3(
            horizontalVelocity.X,
            verticalVelocity,
            horizontalVelocity.Z);

        MoveAndSlide();
        LastSlideCollisionCount = GetSlideCollisionCount();
    }

    public void RestoreNetworkState(Vector3 position, float heading, Vector3 velocity, float forwardSpeed)
    {
        GlobalPosition = position;
        Rotation = new Vector3(0, heading, 0);
        Velocity = velocity;
        ForwardSpeed = forwardSpeed;
        LastSlideCollisionCount = 0;
    }

    public void SetMovementEnabled(bool enabled)
    {
        ForwardSpeed = 0.0f;
        Velocity = Vector3.Zero;
        LastSlideCollisionCount = 0;
        SetPhysicsProcess(enabled);
    }

    private void ApplyChassisTurn(float turn, float deltaSeconds)
    {
        float yawRadians = Mathf.DegToRad(Tuning.TurnSpeedDegrees) * turn * deltaSeconds;
        RotateY(-yawRadians);
    }

    private void ApplyLookYaw(float yawDeltaDegrees)
    {
        RotateY(-Mathf.DegToRad(yawDeltaDegrees));
    }
}
