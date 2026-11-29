using Godot;
using System.Collections.Generic;
using TankArena.Networking;

namespace TankArena.Presentation;

/// <summary>Plays a small procedural palette for confirmed combat presentation cues.</summary>
public partial class CombatSoundView : Node
{
    public bool Enabled { get; set; } = true;
    public int PlayedCount { get; private set; }
    private const int MaximumVoices = 12;
    private readonly List<Node> _voices = new();
    private readonly Dictionary<CombatToneKind, AudioStreamWav> _streams = new();
    public int LocalPeerId { get; set; } = 1;
    private NetworkCombat _combat;
    private ConnectionSession _session;
    private NetworkPlayerRoster _roster;

    public override void _Ready()
    {
        if (GetParent() is NetworkPlayerRoster roster)
        {
            _roster = roster;
            _combat = roster.GetNode<NetworkCombat>("Combat");
            _session = roster.GetNode<ConnectionSession>("../Session");
            _combat.CueObserved += PlayCue;
            _session.SessionReset += Clear;
        }
        if (DisplayServer.GetName() != "headless")
            foreach (CombatToneKind kind in System.Enum.GetValues<CombatToneKind>())
                _streams[kind] = new AudioStreamWav
                {
                    Format = AudioStreamWav.FormatEnum.Format16Bits,
                    MixRate = CombatToneSynthesis.SampleRate,
                    Stereo = false,
                    Data = CombatToneSynthesis.Build(kind)
                };
    }

    public void PlayCue(NetworkCombat.CombatCueKind cue, Vector3 position, int peer)
    {
        if (!Enabled || DisplayServer.GetName() == "headless") return;
        CombatToneKind kind = cue switch
        {
            NetworkCombat.CombatCueKind.Fire => CombatToneKind.Fire,
            NetworkCombat.CombatCueKind.Ricochet => CombatToneKind.Ricochet,
            NetworkCombat.CombatCueKind.ProtectedHit => CombatToneKind.ProtectedHit,
            NetworkCombat.CombatCueKind.Destruction => CombatToneKind.Destruction,
            _ => CombatToneKind.Respawn
        };
        if (_voices.Count >= MaximumVoices) return;
        bool local = peer == (_roster?.LocalPeerId ?? LocalPeerId) && cue != NetworkCombat.CombatCueKind.Ricochet;
        if (local)
        {
            var voice = new AudioStreamPlayer { Stream = _streams[kind], VolumeDb = kind == CombatToneKind.Fire ? -19 : -14 };
            AddChild(voice);
            _voices.Add(voice);
            voice.Finished += () => Release(voice);
            voice.Play();
        }
        else
        {
            var voice = new AudioStreamPlayer3D
            {
                Stream = _streams[kind], VolumeDb = -10,
                UnitSize = 5, MaxDistance = 32
            };
            AddChild(voice);
            voice.GlobalPosition = position;
            _voices.Add(voice);
            voice.Finished += () => Release(voice);
            voice.Play();
        }
        PlayedCount++;
    }

    private void Release(Node voice)
    {
        _voices.Remove(voice);
        voice.QueueFree();
    }

    private void Clear()
    {
        foreach (Node voice in _voices)
            if (GodotObject.IsInstanceValid(voice)) voice.QueueFree();
        _voices.Clear();
        PlayedCount = 0;
    }

    public override void _ExitTree()
    {
        if (_combat != null) _combat.CueObserved -= PlayCue;
        if (_session != null) _session.SessionReset -= Clear;
        Clear();
    }
}
