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
    internal const int DuelKnockoutsToWin = 3;
    [Signal]
    public delegate void DuelFinishedEventHandler(bool playerWon);

    public int ObservedCueCount { get; private set; }
    public int ProtectedHitCount { get; private set; }
    public int BotKnockouts { get; private set; }
    public int BankShotKnockouts { get; private set; }
    public int OpponentKnockouts { get; private set; }
    public bool IsDuelFinished { get; private set; }
    public NetworkCombat.CombatCueKind LastCueKind { get; private set; }
    public string LastLocalCueText { get; private set; } = "";
    public string PlayerKnockoutText { get; private set; } = "Tank knocked out";

    private CombatCueView _cues = null!;
    private CombatSoundView _sounds = null!;
    private TankDamageReceiver _playerDamage = null!;
    private TankDamageReceiver _botDamage = null!;
    private Label _localCue;
    private Label _playerScore;
    private Label _opponentScore;
    private Panel[] _playerPoints;
    private Panel[] _opponentPoints;
    private Label _botStatus;
    private VBoxContainer _respawnHud;
    private Label _deathReason;
    private Label _respawnStatus;
    private bool _isDuel;
    private float _localCueRemaining;
    private readonly Dictionary<TankDamageReceiver, int> _identities = new();
    private readonly Dictionary<TankDamageReceiver,
        (TankDamageReceiver.DestroyedEventHandler Destroyed, TankDamageReceiver.RespawnedEventHandler Respawned)> _damageHandlers = new();
    private readonly Dictionary<TankWeapon, Action<StandardProjectile>> _weaponHandlers = new();

    public override void _Ready()
    {
        _isDuel = GetParent<PracticeMapSelector>().IsDuel;
        _cues = new CombatCueView { Name = "CombatCues", LocalPeerId = PlayerId };
        AddChild(_cues);
        _sounds = new CombatSoundView { Name = "CombatSounds", LocalPeerId = PlayerId };
        AddChild(_sounds);
        if (DisplayServer.GetName() != "headless") CreateLocalCue();

        var player = GetNode<Node3D>("../PlayerTank");
        var bot = GetNode<Node3D>("../PracticeBot");
        _playerDamage = player.GetNode<TankDamageReceiver>("DamageReceiver");
        _botDamage = bot.GetNode<TankDamageReceiver>("DamageReceiver");
        WatchDamage(_playerDamage, PlayerId);
        WatchDamage(_botDamage, BotId);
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
        {
            if (identity == PlayerId) PlayerKnockoutText = "Tank knocked out";
            Emit(NetworkCombat.CombatCueKind.Destruction, ((Node3D)damage.GetParent()).GlobalPosition + Vector3.Up, identity);
        };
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
            shot.TankDestroyed += receiver => RecordKnockout(owner, receiver, shot.RicochetCount > 0);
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

    private void RecordKnockout(int owner, TankDamageReceiver receiver, bool bankShot)
    {
        if (IsDuelFinished || !_identities.TryGetValue(receiver, out int victim)) return;
        if (victim == PlayerId)
            PlayerKnockoutText = owner switch
            {
                PlayerId => "Hit by your own shot",
                BotId => bankShot ? "Bot landed a bank shot" : "Bot knocked you out",
                _ => "Hit by a fixed target"
            };

        if (owner == PlayerId && victim == BotId)
        {
            BotKnockouts++;
            if (bankShot) BankShotKnockouts++;
            ShowLocal(bankShot ? "BANK SHOT KNOCKOUT" : "BOT KNOCKOUT", new Color(0.5f, 1, 0.7f));
        }
        else if (_isDuel && owner == BotId && victim == PlayerId)
        {
            OpponentKnockouts++;
        }
        else
        {
            return;
        }

        UpdatePracticeScore();
        if (!_isDuel || Mathf.Max(BotKnockouts, OpponentKnockouts) < DuelKnockoutsToWin) return;
        IsDuelFinished = true;
        EmitSignal(SignalName.DuelFinished, BotKnockouts == DuelKnockoutsToWin);
    }

    private void UpdatePracticeScore()
    {
        if (_playerScore == null) return;
        _playerScore.Text = BotKnockouts.ToString();
        _opponentScore.Text = (_isDuel ? OpponentKnockouts : BankShotKnockouts).ToString();
        if (!_isDuel) return;
        for (int point = 0; point < DuelKnockoutsToWin; point++)
        {
            _playerPoints[point].SelfModulate = point < BotKnockouts ? HudStyle.Mint : HudStyle.Edge;
            _opponentPoints[point].SelfModulate = point < OpponentKnockouts ? HudStyle.Coral : HudStyle.Edge;
        }
    }

    private void Emit(NetworkCombat.CombatCueKind kind, Vector3 position, int identity)
    {
        ObservedCueCount++;
        LastCueKind = kind;
        if (identity != PlayerId || kind != NetworkCombat.CombatCueKind.Destruction)
            _cues.ShowCue(kind, position, identity);
        _sounds.PlayCue(kind, position, identity);
        if (identity != PlayerId || kind is NetworkCombat.CombatCueKind.Fire or NetworkCombat.CombatCueKind.Ricochet)
            return;
        string label = kind switch
        {
            NetworkCombat.CombatCueKind.Destruction => "DESTROYED",
            NetworkCombat.CombatCueKind.ProtectedHit => "BLOCKED",
            _ => "BACK IN"
        };
        Color color = kind switch
        {
            NetworkCombat.CombatCueKind.Destruction => new Color(1, 0.4f, 0.45f),
            NetworkCombat.CombatCueKind.ProtectedHit => new Color(0.8f, 0.6f, 1),
            _ => new Color(0.5f, 1, 0.7f)
        };
        ShowLocal(label, color);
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
            OffsetLeft = -180, OffsetRight = 180, OffsetTop = 0, OffsetBottom = 34,
            HorizontalAlignment = HorizontalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false
        };
        host.AddChild(_localCue);
        _localCue.AddThemeFontSizeOverride("font_size", 24);
        Outline(_localCue);
        BuildScoreboard(host);

        if (_isDuel)
        {
            _botStatus = new Label
            {
                Name = "BotRespawn", AnchorLeft = 0.5f, AnchorRight = 0.5f,
                OffsetLeft = -200, OffsetRight = 200, OffsetTop = 146, OffsetBottom = 174,
                HorizontalAlignment = HorizontalAlignment.Center,
                MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false
            };
            host.AddChild(_botStatus);
            Outline(_botStatus);
        }

        _respawnHud = new VBoxContainer
        {
            Name = "RespawnHud", AnchorLeft = 0.5f, AnchorRight = 0.5f,
            AnchorTop = 0.39f, AnchorBottom = 0.39f,
            OffsetLeft = -230, OffsetRight = 230, MouseFilter = Control.MouseFilterEnum.Ignore,
            Visible = false
        };
        host.AddChild(_respawnHud);
        _deathReason = AddRespawnLabel("DeathReason", 30);
        _respawnStatus = AddRespawnLabel("RespawnStatus", 20);
    }

    private void BuildScoreboard(Control host)
    {
        var board = new HBoxContainer
        {
            Name = "PracticeScore", AnchorLeft = 0.5f, AnchorRight = 0.5f,
            OffsetLeft = -176, OffsetRight = 176, OffsetTop = 74, OffsetBottom = 140,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        board.AddThemeConstantOverride("separation", 8);
        host.AddChild(board);
        (_playerScore, _playerPoints) = AddScoreCard(board, "Player", _isDuel ? "YOU" : "KNOCKOUTS", HudStyle.Mint);
        (_opponentScore, _opponentPoints) = AddScoreCard(board, "Opponent", _isDuel ? "BOT" : "BANK KNOCKOUTS",
            _isDuel ? HudStyle.Coral : HudStyle.Violet);
        UpdatePracticeScore();
    }

    private (Label Value, Panel[] Points) AddScoreCard(HBoxContainer board, string name, string title, Color accent)
    {
        var card = new PanelContainer
        {
            Name = name, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore
        };
        card.AddThemeStyleboxOverride("panel", HudStyle.Card(accent));
        board.AddChild(card);
        var row = new HBoxContainer { Name = "Content", MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 10);
        card.AddChild(row);
        var detail = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddChild(detail);
        var label = new Label { Text = title };
        HudStyle.StyleLabel(label, 12, accent);
        detail.AddChild(label);
        var points = new Panel[_isDuel ? DuelKnockoutsToWin : 0];
        if (_isDuel)
        {
            var strip = new HBoxContainer { Name = "Points", MouseFilter = Control.MouseFilterEnum.Ignore };
            detail.AddChild(strip);
            for (int point = 0; point < points.Length; point++)
            {
                var pip = new Panel { CustomMinimumSize = new Vector2(17, 7), MouseFilter = Control.MouseFilterEnum.Ignore };
                pip.AddThemeStyleboxOverride("panel", HudStyle.Box(Colors.White, 3));
                strip.AddChild(pip);
                points[point] = pip;
            }
        }
        var value = new Label { Name = "Value", HorizontalAlignment = HorizontalAlignment.Right };
        HudStyle.StyleLabel(value, 30, Colors.White);
        row.AddChild(value);
        return (value, points);
    }

    private Label AddRespawnLabel(string name, int fontSize)
    {
        var label = new Label { Name = name, HorizontalAlignment = HorizontalAlignment.Center };
        label.AddThemeFontSizeOverride("font_size", fontSize);
        Outline(label);
        _respawnHud.AddChild(label);
        return label;
    }

    private static void Outline(Label label)
    {
        label.AddThemeColorOverride("font_outline_color", new Color(0.05f, 0.07f, 0.11f));
        label.AddThemeConstantOverride("outline_size", 5);
    }

    private void ShowLocal(string text, Color color)
    {
        LastLocalCueText = text;
        if (_localCue == null) return;
        _localCue.Text = text;
        _localCue.AddThemeColorOverride("font_color", color);
        _localCueRemaining = 0.75f;
    }

    public override void _Process(double delta)
    {
        if (_localCue == null) return;
        _localCueRemaining = Mathf.Max(0, _localCueRemaining - (float)delta);
        _localCue.Visible = !_playerDamage.IsDestroyed && _localCueRemaining > 0;
        _respawnHud.Visible = _playerDamage.IsDestroyed && !IsDuelFinished;
        if (_respawnHud.Visible)
        {
            _deathReason.Text = PlayerKnockoutText;
            _respawnStatus.Text = $"{Countdown(_playerDamage.RespawnTimeRemaining)} to respawn";
        }

        if (_botStatus == null) return;
        _botStatus.Visible = _botDamage.IsDestroyed && !IsDuelFinished;
        if (_botStatus.Visible)
            _botStatus.Text = _botDamage.RespawnTimeRemaining > 0
                ? $"Bot respawns in {Countdown(_botDamage.RespawnTimeRemaining)}"
                : "Bot is waiting for a clear spawn";
    }

    private static string Countdown(float seconds) => $"{Mathf.Ceil(seconds * 10f) / 10f:0.0}s";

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
