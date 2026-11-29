using Godot;
using TankArena.Gameplay.Combat;

namespace TankArena.Presentation.Radar;

/// <summary>
/// Draws a heading-up local radar from tagged authoritative scene nodes. The
/// radar observes gameplay state and never changes simulation outcomes.
/// </summary>
public partial class ArenaRadar : Control
{
    private static readonly StringName TargetGroup = new("radar_targets");
    private static readonly StringName ProjectileGroup = new("radar_projectiles");
    private static readonly StringName GeometryGroup = new("radar_geometry");

    private static readonly Color BorderColor = new(0.25f, 0.72f, 0.82f, 0.9f);
    private static readonly Color GridColor = new(0.2f, 0.36f, 0.43f, 0.65f);
    private static readonly Color GeometryColor = new(0.48f, 0.66f, 0.72f, 0.82f);
    private static readonly Color PlayerColor = new(0.14f, 0.92f, 0.75f, 1.0f);
    private static readonly Color TargetColor = new(0.95f, 0.28f, 0.76f, 1.0f);
    private static readonly Color ProjectileColor = new(1.0f, 0.55f, 0.08f, 1.0f);

    [Export]
    public NodePath PlayerTankPath { get; set; } = new("../../PlayerTank");

    [Export]
    public RadarTuning Tuning { get; set; } = null!;

    [Export]
    public bool AllowUnboundPlayer { get; set; }

    public Node3D BoundPlayerTank => _playerTank;

    private Node3D _playerTank = null!;
    private TankDamageReceiver _playerDamageReceiver = null!;
    private double _refreshTimeRemaining;
    private Vector2 _radarCenter;
    private float _pixelsPerWorldUnit;
    private float _drawableHalfSize;

    public override void _Ready()
    {
        _playerTank = GetNodeOrNull<Node3D>(PlayerTankPath);
        if (Tuning is null || (_playerTank is null && !AllowUnboundPlayer))
        {
            GD.PushError(
                $"{Name} requires a player tank with DamageReceiver and RadarTuning.");
            SetProcess(false);
            return;
        }

        _playerDamageReceiver = _playerTank?.GetNodeOrNull<TankDamageReceiver>("DamageReceiver");
        if (_playerTank is not null && _playerDamageReceiver is null)
        {
            GD.PushError($"{Name} requires the player tank to have DamageReceiver.");
            SetProcess(false);
            return;
        }

        QueueRedraw();
    }

    public void BindPlayerTank(Node3D tank)
    {
        if (ReferenceEquals(_playerTank, tank)) return;
        _playerTank = tank;
        _playerDamageReceiver = tank?.GetNodeOrNull<TankDamageReceiver>("DamageReceiver");
        QueueRedraw();
    }

    public override void _Process(double delta)
    {
        _refreshTimeRemaining -= delta;
        if (_refreshTimeRemaining > 0.0)
        {
            return;
        }

        QueueRedraw();
        _refreshTimeRemaining = Mathf.Max(0.016f, Tuning.RefreshIntervalSeconds);
    }

    public override void _Draw()
    {
        if (Size.X < 2.0f
            || Size.Y < 2.0f
            || _playerTank is null
            || !GodotObject.IsInstanceValid(_playerTank)
            || Tuning is null)
        {
            return;
        }

        _radarCenter = Size * 0.5f;
        _drawableHalfSize = Mathf.Max(1.0f, Mathf.Min(Size.X, Size.Y) * 0.5f - 8.0f);
        _pixelsPerWorldUnit = _drawableHalfSize / Mathf.Max(1.0f, Tuning.WorldRange);

        DrawReferenceGrid();
        DrawMajorGeometry();
        DrawTargets();
        DrawProjectiles();
        DrawPlayerMarker();
    }

    private void DrawReferenceGrid()
    {
        float halfGrid = _drawableHalfSize * 0.5f;

        DrawLine(
            _radarCenter + new Vector2(-_drawableHalfSize, 0.0f),
            _radarCenter + new Vector2(_drawableHalfSize, 0.0f),
            GridColor,
            1.0f,
            true);
        DrawLine(
            _radarCenter + new Vector2(0.0f, -_drawableHalfSize),
            _radarCenter + new Vector2(0.0f, _drawableHalfSize),
            GridColor,
            1.0f,
            true);
        DrawRect(
            new Rect2(
                _radarCenter - new Vector2(halfGrid, halfGrid),
                new Vector2(halfGrid * 2.0f, halfGrid * 2.0f)),
            GridColor,
            false,
            1.0f,
            true);

        DrawLine(
            _radarCenter,
            _radarCenter + new Vector2(0.0f, -_drawableHalfSize),
            BorderColor,
            2.0f,
            true);
    }

    private void DrawMajorGeometry()
    {
        foreach (Node node in GetTree().GetNodesInGroup(GeometryGroup))
        {
            if (node is not Node3D body || body.GetWorld3D() != _playerTank.GetWorld3D())
            {
                continue;
            }

            CollisionShape3D collision =
                body.GetNodeOrNull<CollisionShape3D>("Collision")
                ?? body.GetNodeOrNull<CollisionShape3D>("PanelCollision");
            if (collision?.Shape is not BoxShape3D boxShape)
            {
                continue;
            }

            Vector3 halfSize = boxShape.Size * 0.5f;
            Vector3[] localCorners =
            {
                new(-halfSize.X, 0.0f, -halfSize.Z),
                new(halfSize.X, 0.0f, -halfSize.Z),
                new(halfSize.X, 0.0f, halfSize.Z),
                new(-halfSize.X, 0.0f, halfSize.Z),
            };

            Vector2[] radarOutline = new Vector2[5];
            for (int index = 0; index < localCorners.Length; index++)
            {
                Vector3 worldCorner = collision.GlobalTransform * localCorners[index];
                radarOutline[index] = WorldToRadar(worldCorner);
            }

            radarOutline[4] = radarOutline[0];
            DrawPolyline(
                radarOutline,
                GeometryColor,
                Mathf.Max(0.5f, Tuning.GeometryLineWidth),
                true);
        }
    }

    private void DrawTargets()
    {
        foreach (Node node in GetTree().GetNodesInGroup(TargetGroup))
        {
            if (node is not Node3D target || target.GetWorld3D() != _playerTank.GetWorld3D())
            {
                continue;
            }

            if (ReferenceEquals(target, _playerTank)) continue;

            TankDamageReceiver receiver =
                target.GetNodeOrNull<TankDamageReceiver>("DamageReceiver");
            if (receiver is not null && receiver.IsDestroyed)
            {
                continue;
            }

            Vector2 radarPosition = WorldToRadar(target.GlobalPosition);
            if (!IsInsideRadar(radarPosition))
            {
                continue;
            }

            DrawCircle(
                radarPosition,
                Mathf.Max(1.0f, Tuning.TargetMarkerRadius),
                GetTargetColor(target),
                true,
                -1.0f,
                true);
        }
    }

    private static Color GetTargetColor(Node target)
    {
        Variant configured = target.GetMeta("radar_color", TargetColor);
        return configured.VariantType == Variant.Type.Color ? configured.AsColor() : TargetColor;
    }

    private void DrawProjectiles()
    {
        foreach (Node node in GetTree().GetNodesInGroup(ProjectileGroup))
        {
            if (node is not Node3D projectile || projectile.GetWorld3D() != _playerTank.GetWorld3D())
            {
                continue;
            }

            Vector2 radarPosition = WorldToRadar(projectile.GlobalPosition);
            if (!IsInsideRadar(radarPosition))
            {
                continue;
            }

            DrawCircle(
                radarPosition,
                Mathf.Max(1.0f, Tuning.ProjectileMarkerRadius),
                ProjectileColor,
                true,
                -1.0f,
                true);
        }
    }

    private void DrawPlayerMarker()
    {
        if (_playerDamageReceiver is null || _playerDamageReceiver.IsDestroyed)
        {
            return;
        }

        Vector2[] playerTriangle =
        {
            _radarCenter + new Vector2(0.0f, -8.0f),
            _radarCenter + new Vector2(6.0f, 6.0f),
            _radarCenter + new Vector2(-6.0f, 6.0f),
        };

        DrawColoredPolygon(playerTriangle, PlayerColor);
    }

    private Vector2 WorldToRadar(Vector3 worldPosition)
    {
        Vector3 localPosition = _playerTank.ToLocal(worldPosition);
        return _radarCenter
            + new Vector2(localPosition.X, localPosition.Z) * _pixelsPerWorldUnit;
    }

    private bool IsInsideRadar(Vector2 radarPosition)
    {
        Vector2 offset = radarPosition - _radarCenter;
        return Mathf.Abs(offset.X) <= _drawableHalfSize
            && Mathf.Abs(offset.Y) <= _drawableHalfSize;
    }

}
