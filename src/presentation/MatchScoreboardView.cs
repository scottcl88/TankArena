using Godot;
using TankArena.Networking;

namespace TankArena.Presentation;

/// <summary>Renders the scoreboard snapshot owned by the match.</summary>
public partial class MatchScoreboardView : PanelContainer
{
    private VBoxContainer _rows = null!;
    private int _shownRevision = -1;
    private int _shownPeer = -1;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeStyleboxOverride("panel", HudStyle.Card(HudStyle.Edge, 12, 10));
        var content = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        content.AddThemeConstantOverride("separation", 5);
        AddChild(content);
        var header = new Label { Text = "SCOREBOARD" };
        HudStyle.StyleLabel(header, 14, HudStyle.Mint);
        content.AddChild(header);
        AddRow(content, "PLAYER", "KOs", "OUT", HudStyle.Muted, 12);
        _rows = new VBoxContainer { Name = "Rows", MouseFilter = MouseFilterEnum.Ignore };
        _rows.AddThemeConstantOverride("separation", 3);
        content.AddChild(_rows);
    }

    internal void Refresh(NetworkScoreboard scores, int localPeer)
    {
        if (_shownRevision == scores.ScoreRevision && _shownPeer == localPeer) return;
        _shownRevision = scores.ScoreRevision;
        _shownPeer = localPeer;
        foreach (Node child in _rows.GetChildren())
        {
            _rows.RemoveChild(child);
            child.QueueFree();
        }
        foreach (var row in scores.OrderedRows())
        {
            bool local = row.Peer == localPeer;
            AddRow(_rows, local ? row.Name + " (you)" : row.Name, row.Kills.ToString(), row.Deaths.ToString(),
                local ? HudStyle.Mint : Colors.White, 16);
        }
        Visible = _rows.GetChildCount() > 0;
        ResetSize();
    }

    internal void Reset()
    {
        Visible = false;
        _shownRevision = -1;
    }

    private static void AddRow(VBoxContainer parent, string name, string kills, string deaths, Color tint, int fontSize)
    {
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        parent.AddChild(row);
        var player = new Label
        {
            Text = name, SizeFlagsHorizontal = SizeFlags.ExpandFill,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis
        };
        HudStyle.StyleLabel(player, fontSize, tint);
        row.AddChild(player);
        foreach (string value in new[] { kills, deaths })
        {
            var stat = new Label
            {
                Text = value, HorizontalAlignment = HorizontalAlignment.Right, CustomMinimumSize = new Vector2(54, 0)
            };
            HudStyle.StyleLabel(stat, fontSize, tint);
            row.AddChild(stat);
        }
    }
}
