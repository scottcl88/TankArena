using Godot;
using System;
using System.Collections.Generic;
using TankArena.Gameplay.Combat;
using TankArena.Gameplay.Weapons;
using TankArena.Networking;

namespace TankArena.Presentation;

/// <summary>Adapts authoritative practice events to the shared combat presentation.</summary>
public partial class PracticeCombatFeedback : Node3D
{
    private const int PlayerId = 1;
    private const int BotId = 2;
    public int ObservedCueCount { get; private set; }
    public int ProtectedHitCount { get; private set; }
    public NetworkCombat.CombatCueKind LastCueKind { get; private set; }
    public string LastLocalCueText { get; private set; } = "";

    private CombatCueView _cues = null!;
    private CombatSoundView _sounds = null!;
    private Label _localCue;
    private float _localCueRemaining;
    private readonly Dictionary<TankDamageReceiver, int> _identities = new();
    private readonly Dictionary<TankDamageReceiver,
        (TankDamageReceiver.DestroyedEventHandler Destroyed, TankDamageReceiver.RespawnedEventHandler Respawned)> _damageHandlers = new();
    private readonly Dictionary<TankWeapon, Action<StandardProjectile>> _weaponHandlers = new();

    public override void _Ready()
    {
        _cues = new CombatCueView { Name = "CombatCues", LocalPeerId = PlayerId };
        AddChild(_cues);
        _sounds = new CombatSoundView { Name = "CombatSounds", LocalPeerId = PlayerId };
        AddChild(_sounds);
        if (DisplayServer.GetName() != "headless") CreateLocalCue();

        var player = GetNode<Node3D>("../PlayerTank");
        var bot = GetNode<Node3D>("../PracticeBot");
        WatchDamage(player.GetNode<TankDamageReceiver>("DamageReceiver"), PlayerId);
        WatchDamage(bot.GetNode<TankDamageReceiver>("DamageReceiver"), BotId);
        int targetId = 3;
        foreach (Node target in GetTree().GetNodesInGroup("radar_targets"))
        {
            if (target == bot) continue;
            if (target.GetNodeOrNull<TankDamageReceiver>("DamageReceiver") is { } damage)
            {
                int identity = targetId++;
                WatchDamage(damage, identity);
                if (target.GetNodeOrNull<TankWeapon>("Weapon") is { } weapon
                    && target.GetNodeOrNull<Node3D>("Muzzle") is { } muzzle)
                    WatchWeapon(weapon, muzzle, identity);
            }
        }
        WatchWeapon(player.GetNode<TankWeapon>("Weapon"), player.GetNode<Node3D>("Muzzle"), PlayerId);
        WatchWeapon(bot.GetNode<TankWeapon>("Weapon"), bot.GetNode<Node3D>("Muzzle"), BotId);
    }

    private void WatchDamage(TankDamageReceiver damage, int identity)
    {
        _identities.Add(damage, identity);
        TankDamageReceiver.DestroyedEventHandler destroyed = () =>
            Emit(NetworkCombat.CombatCueKind.Destruction, ((Node3D)damage.GetParent()).GlobalPosition + Vector3.Up, identity);
        TankDamageReceiver.RespawnedEventHandler respawned = () =>
            Emit(NetworkCombat.CombatCueKind.Respawn, ((Node3D)damage.GetParent()).GlobalPosition + Vector3.Up, identity);
        damage.Destroyed += destroyed;
        damage.Respawned += respawned;
        _damageHandlers.Add(damage, (destroyed, respawned));
    }

    private void WatchWeapon(TankWeapon weapon, Node3D muzzle, int owner)
    {
        Action<StandardProjectile> created = shot =>
        {
            shot.Ricocheted += position => Emit(NetworkCombat.CombatCueKind.Ricochet, position, owner);
            shot.ProtectedTankHit += (receiver, position) =>
            {
                if (!_identities.TryGetValue(receiver, out int victim)) return;
                ProtectedHitCount++;
                Emit(NetworkCombat.CombatCueKind.ProtectedHit, position, victim);
                if (owner == PlayerId && victim != PlayerId) ShowLocal("SHIELDED", new Color(0.8f, 0.6f, 1));
            };
            Emit(NetworkCombat.CombatCueKind.Fire, muzzle.GlobalPosition, owner);
        };
        weapon.ProjectileCreated += created;
        _weaponHandlers.Add(weapon, created);
    }

    private void Emit(NetworkCombat.CombatCueKind kind, Vector3 position, int identity)
    {
        ObservedCueCount++;
        LastCueKind = kind;
        _cues.ShowCue(kind, position, identity);
        _sounds.PlayCue(kind, position, identity);
        if (identity != PlayerId) return;
        string label = kind switch
        {
            NetworkCombat.CombatCueKind.Fire => "SHOT",
            NetworkCombat.CombatCueKind.Ricochet => "BANK",
            NetworkCombat.CombatCueKind.Destruction => "DESTROYED",
            NetworkCombat.CombatCueKind.ProtectedHit => "BLOCKED",
            _ => "BACK IN"
        };
        Color color = kind switch
        {
            NetworkCombat.CombatCueKind.Fire => new Color(1, 0.82f, 0.3f),
            NetworkCombat.CombatCueKind.Ricochet => new Color(0.4f, 0.95f, 1),
            NetworkCombat.CombatCueKind.Destruction => new Color(1, 0.4f, 0.45f),
            NetworkCombat.CombatCueKind.ProtectedHit => new Color(0.8f, 0.6f, 1),
            _ => new Color(0.5f, 1, 0.7f)
        };
        ShowLocal(label, color, kind == NetworkCombat.CombatCueKind.Fire ? 0.18f : 0.75f);
    }

    private void CreateLocalCue()
    {
        var layer = new CanvasLayer { Name = "CueOverlay", Layer = 10 };
        AddChild(layer);
        var host = new Control { Name = "CueHost", MouseFilter = Control.MouseFilterEnum.Ignore };
        layer.AddChild(host);
        host.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _localCue = new Label
        {
            Name = "LocalCombatCue", AnchorLeft = 0.5f, AnchorRight = 0.5f,
            AnchorTop = 0.39f, AnchorBottom = 0.39f,
            OffsetLeft = -110, OffsetRight = 110, OffsetTop = 0, OffsetBottom = 34,
            HorizontalAlignment = HorizontalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false
        };
        host.AddChild(_localCue);
        _localCue.AddThemeFontSizeOverride("font_size", 24);
        _localCue.AddThemeColorOverride("font_outline_color", new Color(0.05f, 0.07f, 0.11f));
        _localCue.AddThemeConstantOverride("outline_size", 5);
    }

    private void ShowLocal(string text, Color color, float seconds = 0.75f)
    {
        LastLocalCueText = text;
        if (_localCue == null) return;
        _localCue.Text = text;
        _localCue.AddThemeColorOverride("font_color", color);
        _localCueRemaining = seconds;
    }

    public override void _Process(double delta)
    {
        if (_localCue == null) return;
        _localCueRemaining = Mathf.Max(0, _localCueRemaining - (float)delta);
        _localCue.Visible = _localCueRemaining > 0;
    }

    public override void _ExitTree()
    {
        foreach (var entry in _weaponHandlers) entry.Key.ProjectileCreated -= entry.Value;
        foreach (var entry in _damageHandlers)
        {
            entry.Key.Destroyed -= entry.Value.Destroyed;
            entry.Key.Respawned -= entry.Value.Respawned;
        }
    }
}
