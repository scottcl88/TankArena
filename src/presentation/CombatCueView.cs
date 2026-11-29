using Godot;
using System.Collections.Generic;
using TankArena.Networking;

namespace TankArena.Presentation;

/// <summary>Short, original primitive cues derived from server combat snapshots.</summary>
public partial class CombatCueView : Node3D
{
    private const int MaximumVisibleCues = 40;
    private const float CueSeconds = 0.42f;
    public int CueCount { get; private set; }
    public int RicochetCueCount { get; private set; }
    public NetworkCombat.CombatCueKind LastCueKind { get; private set; }

    private readonly List<(MeshInstance3D Mesh, StandardMaterial3D Material, Color Color, float Time, float Radius)> _active = new();
    public int LocalPeerId { get; set; } = 1;
    private NetworkCombat _combat;
    private ConnectionSession _session;
    private NetworkPlayerRoster _roster;

    public override void _Ready()
    {
        if (GetParent() is not NetworkPlayerRoster roster) return;
        _roster = roster;
        _combat = roster.GetNode<NetworkCombat>("Combat");
        _session = roster.GetNode<ConnectionSession>("../Session");
        _combat.CueObserved += ShowCue;
        _session.SessionReset += Clear;
    }

    public void ShowCue(NetworkCombat.CombatCueKind kind, Vector3 position, int peer)
    {
        if (DisplayServer.GetName() == "headless"
            || (kind == NetworkCombat.CombatCueKind.Fire && peer == (_roster?.LocalPeerId ?? LocalPeerId))) return;
        Color color = kind switch
        {
            NetworkCombat.CombatCueKind.Fire => new Color(1.0f, 0.78f, 0.22f),
            NetworkCombat.CombatCueKind.Ricochet => new Color(0.25f, 0.9f, 1.0f),
            NetworkCombat.CombatCueKind.Destruction => new Color(1.0f, 0.28f, 0.34f),
            NetworkCombat.CombatCueKind.ProtectedHit => new Color(0.75f, 0.45f, 1.0f),
            _ => new Color(0.38f, 1.0f, 0.66f)
        };
        float radius = kind is NetworkCombat.CombatCueKind.Destruction or NetworkCombat.CombatCueKind.Respawn ? 1.1f
            : kind == NetworkCombat.CombatCueKind.ProtectedHit ? 0.65f : 0.28f;
        var material = new StandardMaterial3D
        {
            AlbedoColor = new Color(color.R, color.G, color.B, 0.75f),
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled
        };
        var mesh = new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = 1, Height = 2, RadialSegments = 12, Rings = 6 },
            MaterialOverride = material,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        };
        AddChild(mesh);
        mesh.GlobalPosition = position;
        mesh.Scale = Vector3.One * radius * 0.35f;
        _active.Add((mesh, material, color, 0, radius));
        CueCount++;
        if (kind == NetworkCombat.CombatCueKind.Ricochet) RicochetCueCount++;
        LastCueKind = kind;
        while (_active.Count > MaximumVisibleCues) RemoveOldest();
    }

    public override void _Process(double delta)
    {
        for (int i = _active.Count - 1; i >= 0; i--)
        {
            var cue = _active[i];
            float time = cue.Time + (float)delta;
            if (time >= CueSeconds) { cue.Mesh.QueueFree(); _active.RemoveAt(i); continue; }
            float fraction = time / CueSeconds;
            cue.Mesh.Scale = Vector3.One * cue.Radius * (0.35f + fraction * 0.9f);
            cue.Material.AlbedoColor = new Color(cue.Color.R, cue.Color.G, cue.Color.B, 0.7f * (1 - fraction));
            _active[i] = (cue.Mesh, cue.Material, cue.Color, time, cue.Radius);
        }
    }

    private void RemoveOldest()
    {
        _active[0].Mesh.QueueFree();
        _active.RemoveAt(0);
    }

    private void Clear()
    {
        foreach (var cue in _active) if (GodotObject.IsInstanceValid(cue.Mesh)) cue.Mesh.QueueFree();
        _active.Clear();
        CueCount = 0;
        RicochetCueCount = 0;
    }

    public override void _ExitTree()
    {
        if (_combat != null) _combat.CueObserved -= ShowCue;
        if (_session != null) _session.SessionReset -= Clear;
        Clear();
    }
}
