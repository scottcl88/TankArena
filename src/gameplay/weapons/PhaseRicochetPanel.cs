using Godot;
using TankArena.Presentation;

namespace TankArena.Gameplay.Weapons;

/// <summary>An arena shot surface with a telegraphed bank/pass cycle.</summary>
public partial class PhaseRicochetPanel : RicochetSurface
{
    [Export] public float CycleSeconds { get; set; } = 10f;
    [Export] public float ReflectSeconds { get; set; } = 5f;
    [Export] public float WarningSeconds { get; set; } = 1f;

    public bool IsReflecting => !ProjectilesPassThrough;
    public bool IsWarning { get; private set; }
    public float PhaseTimeSeconds { get; private set; }
    public bool AdvanceLocally { get; set; } = true;

    private ShotPanelVisual _visual = null!;
    private bool? _displayedReflecting, _displayedWarning;

    public override void _Ready()
    {
        if (CycleSeconds <= 0 || ReflectSeconds <= 0 || ReflectSeconds >= CycleSeconds
            || WarningSeconds < 0 || WarningSeconds >= Mathf.Min(ReflectSeconds, CycleSeconds - ReflectSeconds))
        {
            GD.PushError("PhaseRicochetPanel requires positive reflection/pass intervals and a shorter warning.");
            SetPhysicsProcess(false);
            return;
        }

        _visual = new ShotPanelVisual(this, 6f);
        AddChild(new CollisionShape3D
        {
            Name = "PanelCollision",
            Shape = new BoxShape3D { Size = new Vector3(6, 3, 0.35f) }
        });
        SetPhaseTime(0);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (AdvanceLocally) SetPhaseTime(PhaseTimeSeconds + (float)delta);
    }

    public void SetPhaseTime(float phaseTime)
    {
        if (!float.IsFinite(phaseTime) || CycleSeconds <= 0) return;
        PhaseTimeSeconds = Mathf.PosMod(phaseTime, CycleSeconds);
        RefreshPhase();
    }

    public override void _Process(double delta)
    {
        Camera3D camera = GetViewport().GetCamera3D();
        if (camera is null) return;
        _visual.FaceCamera(camera);
    }

    private void RefreshPhase()
    {
        bool reflecting = PhaseTimeSeconds < ReflectSeconds;
        float remaining = reflecting ? ReflectSeconds - PhaseTimeSeconds : CycleSeconds - PhaseTimeSeconds;
        bool warning = remaining <= WarningSeconds;
        ProjectilesPassThrough = !reflecting;
        IsWarning = warning;
        if (_displayedReflecting == reflecting && _displayedWarning == warning) return;
        _displayedReflecting = reflecting;
        _displayedWarning = warning;
        _visual.SetState(reflecting, warning, false);
    }
}
