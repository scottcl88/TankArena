using Godot;
using System.Net;
using System.Net.Sockets;
using System.Linq;
using TankArena.Networking;
using TankArena.Gameplay.Combat;
using TankArena.Presentation.Radar;
using TankArena.Preferences;

namespace TankArena.Presentation;

public partial class ConnectionScreen : Control
{
    public bool ReadStartupArguments { get; set; } = true;
    public bool BuildInterface { get; set; } = true;
    public string MenuMode { get; set; } = "All";
    public bool IsHosting => _hostedMatch != null;
    private HostedMatch _hostedMatch;
    private string _hostingAddress;
    private ColorRect _connectionBackground;
    public string SavedServersPath { get; set; } = "user://saved_servers.json";
    private ConnectionSession _session = null!;
    private Label _status = null!;
    private Label _hostHelp = null!;
    private Label _joinHelp;
    private Button _joinButton;
    private Button _hostButton;
    private Button _settingsButton;
    private Button _copyAddress;
    private OptionButton _inviteAddress;
    private Label _inviteHelp;
    private string[] _shareAddresses = System.Array.Empty<string>();
    private float _copyFeedbackRemaining;
    private const float CopyFeedbackSeconds = 2;
    private SettingsPanel _settingsPanel;
    private string _shareAddress = "";
    private int _sharePort;
    private bool _hostIsLocalOnly;
    private NetworkPlayerRoster _roster;
    private VBoxContainer _panel;
    private VBoxContainer _arenaPanel;
    private Label _arenaStatus;
    private MatchScoreboardView _scoreboard;
    private Label _matchStatus;
    private Panel _matchBackground;
    private Control _radarHost;
    private ArenaRadar _radar;
    private Label _localCue;
    private float _localCueRemaining;

    public override void _Ready()
    {
        _session = GetNode<ConnectionSession>("Session");
        _roster = GetNodeOrNull<NetworkPlayerRoster>("Roster");
        string[] args = ReadStartupArguments ? OS.GetCmdlineUserArgs()
            .Where(arg => arg != "--no-player-settings" && arg != "--safe-window").ToArray() : System.Array.Empty<string>();
        if (args.Length == 2 && (args[0] == "--server-config" || args[0] == "--check-server-config"))
        {
            try
            {
                var settings = ServerSettings.Load(args[1]);
                if (args[0] == "--check-server-config")
                {
                    GD.Print("SERVER_CONFIG_VALID");
                    GetTree().Quit(0);
                    return;
                }
                if (_roster == null) throw new System.IO.InvalidDataException("Server settings require the multiplayer scene.");
                _roster.EnableBots = settings.EnableBots;
                var match = _roster.GetNode<NetworkMatch>("Match");
                match.RoundSeconds = settings.RoundSeconds;
                match.ScoreTarget = settings.ScoreTarget;
                match.IntermissionSeconds = settings.IntermissionSeconds;
                if (!_session.StartMappedServer(settings.Port, settings.BindAddress, ConnectionProtocol.Version, BuiltInMaps.IdFor(settings.Map)))
                    throw new System.IO.InvalidDataException(_session.Status);
                match.MapRotation = System.Array.ConvertAll(settings.MapRotation, BuiltInMaps.IdFor);
                GD.Print($"SERVER_CONFIG_STARTED {settings.BindAddress}:{settings.Port} map={settings.Map} round={settings.RoundSeconds}s target={settings.ScoreTarget} break={settings.IntermissionSeconds}s bots={settings.EnableBots}");
            }
            catch (System.Exception error) when (error is System.IO.IOException || error is System.IO.InvalidDataException || error is System.UnauthorizedAccessException
                || error is System.Text.Json.JsonException || error is System.ArgumentException)
            {
                GD.PrintErr($"SERVER_CONFIG_FAILED: {error.Message}");
                GetTree().Quit(1);
                return;
            }
        }
        else if (args.Length == 3 && args[0] == "--server" && int.TryParse(args[2], out int port))
            _session.StartServer(port, args[1]);
        else if (args.Length == 3 && args[0] == "--join" && int.TryParse(args[2], out port))
            _session.Join(args[1], port);
        else if (args.Length != 0)
        {
            GD.PrintErr("Expected --server <bind-address> <port>, --join <address> <port>, or --server-config/--check-server-config <file>.");
            GetTree().Quit(1);
            return;
        }

        if (!BuildInterface)
        {
            SetProcess(false);
            SetProcessUnhandledInput(false);
            return;
        }
        if (DisplayServer.GetName() == "headless")
        {
            if (_session.IsServer && _session.State == "Listening" && _roster != null)
                AddChild(new ServerOperatorConsole { Name = "OperatorConsole" });
            return;
        }
        Input.MouseMode = Input.MouseModeEnum.Visible;
        if (MenuMode != "All")
        {
            _connectionBackground = new ColorRect { Name = "ConnectionBackground", Color = new Color(0.025f, 0.045f, 0.07f) };
            AddChild(_connectionBackground);
            _connectionBackground.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        }
        var panel = new VBoxContainer { Name = "ConnectionPanel", Position = new Vector2(100, 70), Size = new Vector2(850, 650) };
        if (MenuMode != "All") panel.Position = new Vector2((GetViewportRect().Size.X - 850) * 0.5f, 90);
        _panel = panel;
        panel.AddThemeConstantOverride("separation", 10);
        AddChild(panel);
        panel.AddChild(new Label { Text = _roster == null ? "TankArena — Connection test" : MenuMode == "Host" ? "Host a Match" : "Join a Match", ThemeTypeVariation = "HeaderLarge" });
        panel.AddChild(new Label { Text = _roster == null ? "Connect to a test server and check its status." : "Drive, jump, and ricochet shots together." });
        var nameInput = new LineEdit { Name = "PlayerName", Text = PlayerNameRules.DefaultName, PlaceholderText = "Your name", MaxLength = PlayerNameRules.MaximumLength };
        panel.AddChild(nameInput);
        panel.AddChild(new Label { Text = "Enter the host's address", Visible = MenuMode != "Host" });
        var address = new LineEdit { Name = "JoinAddress", Text = MenuMode == "Join" ? "" : "127.0.0.1",
            PlaceholderText = "Host's address (without the port)", MaxLength = 253 };
        panel.AddChild(address);
        address.Visible = MenuMode != "Host";
        _joinHelp = new Label { Name = "JoinHelp", Text = "Ask your host for their address and port, then enter them separately.\nFor a nearby host, use the same local network and a matching game build.",
            AutowrapMode = TextServer.AutowrapMode.WordSmart, Visible = MenuMode == "Join" };
        panel.AddChild(_joinHelp);
        var portInput = new SpinBox { Name = "ServerPort", MinValue = 1024, MaxValue = 65535, Value = ConnectionProtocol.DefaultPort, Step = 1 };
        panel.AddChild(new Label { Text = "Port", Visible = MenuMode != "All" });
        panel.AddChild(portInput);
        AddSavedServers(panel, address, portInput);
        panel.GetNode<Control>("SavedServersRow").Visible = MenuMode != "Host";
        panel.GetNode<Control>("SavedServerNotice").Visible = MenuMode != "Host";
        var join = new Button { Name = "JoinButton", Text = "Join server" };
        _joinButton = join;
        if (MenuMode == "Join") join.Text = "Join match";
        join.Visible = MenuMode != "Host";
        join.Pressed += () =>
        {
            if (_session.State == "Connecting") return;
            LeaveSession(); _session.RequestedPlayerName = nameInput.Text; _session.Join(address.Text, (int)portInput.Value);
        };
        panel.AddChild(join);
        panel.AddChild(new Label { Text = "Host and play in this window", Visible = MenuMode != "Join" });
        var bindAddress = new LineEdit { Name = "HostBindAddress", Text = "127.0.0.1",
            PlaceholderText = "This computer's IPv4 address", MaxLength = 15 };
        panel.AddChild(bindAddress);
        bindAddress.Visible = MenuMode == "All";
        var lan = new CheckBox { Name = "HostLanAccess", Text = "Allow players on the local network", ButtonPressed = true,
            Visible = MenuMode == "Host" };
        panel.AddChild(lan);
        _hostHelp = new Label { Name = "HostHelp", Text = "127.0.0.1 is this computer only. For LAN, enter this computer's LAN IPv4 address.",
            AutowrapMode = TextServer.AutowrapMode.WordSmart };
        panel.AddChild(_hostHelp);
        _hostHelp.Visible = MenuMode != "Join";
        if (MenuMode == "Host") _hostHelp.Text = "Start the match and play in this window. A bot fills in until a friend joins.\nLocal-network access lets nearby players join using your address and port.\nYou may need to allow TankArena through Windows Firewall; no firewall settings are changed here.";
        var hostMap = new OptionButton { Name = "HostMap", TooltipText = "Map for the hosted match" };
        for (int id = 0; id < BuiltInMaps.Count; id++) hostMap.AddItem($"Map: {BuiltInMaps.NameFor(id)}", id);
        panel.AddChild(hostMap);
        hostMap.Visible = MenuMode != "Join";
        var host = new Button { Name = "HostButton", Text = "Host on selected address" };
        _hostButton = host;
        host.Text = "Start match";
        host.Visible = MenuMode != "Join";
        host.Pressed += () =>
        {
            if (_session.State == "Connecting") return;
            _session.RequestedPlayerName = nameInput.Text;
            StartVisibleHost(MenuMode == "Host" ? (lan.ButtonPressed ? "0.0.0.0" : "127.0.0.1") : bindAddress.Text,
                (int)portInput.Value, hostMap.Selected);
        };
        panel.AddChild(host);
        var disconnect = new Button { Name = "DisconnectButton", Text = "Disconnect / stop server" };
        if (MenuMode != "All") disconnect.Text = "Cancel connection";
        disconnect.Pressed += LeaveSession;
        panel.AddChild(disconnect);
        var practice = new Button { Name = "PracticeButton", Text = "Return to practice arena" };
        practice.Visible = MenuMode == "All";
        practice.Pressed += () => { LeaveSession(); GetTree().ChangeSceneToFile("res://scenes/bootstrap.tscn"); };
        panel.AddChild(practice);
        var menu = new Button { Name = "ReturnMenu", Text = "Return to menu" };
        menu.Pressed += ReturnToMenu;
        panel.AddChild(menu);
        _status = new Label { Name = "SessionStatus", AutowrapMode = TextServer.AutowrapMode.WordSmart };
        panel.AddChild(_status);
        if (_roster != null)
        {
            _radarHost = new Control
            {
                Name = "MultiplayerRadar", AnchorLeft = 1, AnchorRight = 1,
                OffsetLeft = -232, OffsetRight = -12, OffsetTop = 12, OffsetBottom = 232,
                MouseFilter = MouseFilterEnum.Ignore, ClipContents = true, Visible = false
            };
            AddChild(_radarHost);
            var radarBackground = new Panel
            {
                Name = "Background", AnchorRight = 1, AnchorBottom = 1,
                MouseFilter = MouseFilterEnum.Ignore
            };
            var radarStyle = new StyleBoxFlat
            {
                BgColor = new Color(0.02f, 0.035f, 0.055f, 0.9f),
                BorderColor = new Color(0.25f, 0.72f, 0.82f, 0.9f)
            };
            radarStyle.SetBorderWidthAll(3);
            radarBackground.AddThemeStyleboxOverride("panel", radarStyle);
            _radarHost.AddChild(radarBackground);
            _radar = new ArenaRadar
            {
                Name = "ArenaRadar", AnchorRight = 1, AnchorBottom = 1,
                MouseFilter = MouseFilterEnum.Ignore, AllowUnboundPlayer = true,
                Tuning = GD.Load<RadarTuning>("res://config/radar_default.tres")
            };
            _radarHost.AddChild(_radar);
            _radarHost.AddChild(new Label
            {
                Name = "RadarLabel", Text = "RADAR", Position = new Vector2(8, 5),
                MouseFilter = MouseFilterEnum.Ignore
            });
            _session.SessionReset += ClearRadar;
            _localCue = new Label
            {
                Name = "LocalCombatCue", AnchorLeft = 0.5f, AnchorRight = 0.5f,
                AnchorTop = 0.39f, AnchorBottom = 0.39f,
                OffsetLeft = -110, OffsetRight = 110, OffsetTop = 0, OffsetBottom = 34,
                HorizontalAlignment = HorizontalAlignment.Center,
                MouseFilter = MouseFilterEnum.Ignore, Visible = false
            };
            AddChild(_localCue);
            _localCue.AddThemeFontSizeOverride("font_size", 24);
            _localCue.AddThemeColorOverride("font_outline_color", new Color(0.05f, 0.07f, 0.11f));
            _localCue.AddThemeConstantOverride("outline_size", 5);
            _roster.GetNode<NetworkCombat>("Combat").CueObserved += ShowLocalCue;
            _roster.GetNode<NetworkCombat>("Combat").ProtectedHitObserved += ShowShooterBlocked;
            _arenaPanel = new VBoxContainer { Name = "ArenaPanel", Position = new Vector2(20, 20), Size = new Vector2(480, 320), Visible = false };
            _arenaPanel.AddThemeConstantOverride("separation", 8);
            AddChild(_arenaPanel);
            var matchBackground = new Panel
            {
                Name = "MatchBackground", Position = new Vector2(12, 12), Size = new Vector2(520, 370),
                MouseFilter = MouseFilterEnum.Ignore, Visible = false
            };
            var matchStyle = new StyleBoxFlat { BgColor = new Color(0.02f, 0.035f, 0.055f, 0.84f),
                BorderColor = new Color(0.25f, 0.72f, 0.82f, 0.65f) };
            matchStyle.SetBorderWidthAll(2);
            matchBackground.AddThemeStyleboxOverride("panel", matchStyle);
            AddChild(matchBackground);
            MoveChild(matchBackground, _arenaPanel.GetIndex());
            _matchBackground = matchBackground;
            _arenaStatus = new Label { Name = "ArenaStatus", AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(500, 0) };
            _arenaPanel.AddChild(_arenaStatus);
            _matchStatus = new Label { Name = "MatchStatus" };
            _arenaPanel.AddChild(_matchStatus);
            _scoreboard = new MatchScoreboardView
            {
                Name = "MatchScoreboard", AnchorLeft = 1, AnchorRight = 1,
                OffsetLeft = -324, OffsetRight = -12, OffsetTop = 244,
                CustomMinimumSize = new Vector2(312, 0), Visible = false
            };
            AddChild(_scoreboard);
            var leave = new Button { Name = "LeaveSession", Text = "Leave match" };
            leave.Visible = MenuMode == "All";
            leave.Pressed += LeaveSession;
            _arenaPanel.AddChild(leave);
            var practiceButton = new Button { Text = "Play practice arena" };
            practiceButton.Visible = MenuMode == "All";
            practiceButton.Pressed += () => { LeaveSession(); GetTree().ChangeSceneToFile("res://scenes/bootstrap.tscn"); };
            _arenaPanel.AddChild(practiceButton);
            var returnMenu = new Button { Name = "ReturnMenu", Text = "Return to menu" };
            returnMenu.Pressed += ReturnToMenu;
            _arenaPanel.AddChild(returnMenu);
            var settingsLayer = new CanvasLayer { Name = "SettingsOverlay", Layer = 30 };
            AddChild(settingsLayer);
            _settingsPanel = new SettingsPanel { Name = "SettingsPanel", InMatch = true };
            settingsLayer.AddChild(_settingsPanel);
            _settingsButton = new Button { Name = "Settings", Text = "Settings" };
            _settingsButton.Pressed += () => _settingsPanel.Open();
            _settingsPanel.Closed += () =>
            {
                if (_arenaPanel.Visible) _settingsButton.GrabFocus();
                else _panel.GetNode<Button>("ReturnMenu").GrabFocus();
            };
            _arenaPanel.AddChild(_settingsButton);
            _inviteHelp = new Label { Name = "InviteHelp", Visible = false, AutowrapMode = TextServer.AutowrapMode.WordSmart,
                Text = "Address to share\nSeveral network addresses were found. Choose the one on your friend's network. If they cannot join, try another." };
            _arenaPanel.AddChild(_inviteHelp);
            _inviteAddress = new OptionButton { Name = "InviteAddress", Visible = false };
            _inviteAddress.ItemSelected += index =>
            {
                if (!IsHosting || index < 0 || index >= _shareAddresses.Length) return;
                _shareAddress = _shareAddresses[(int)index];
                _hostingAddress = $"{_shareAddress}:{_sharePort}";
                _copyFeedbackRemaining = 0;
            };
            _arenaPanel.AddChild(_inviteAddress);
            _copyAddress = new Button { Name = "CopyAddress", Text = "Copy address for a friend", Visible = false };
            _copyAddress.Pressed += () =>
            {
                if (!IsHosting || _shareAddress.Length == 0) return;
                DisplayServer.ClipboardSet(_shareAddress);
                _copyFeedbackRemaining = CopyFeedbackSeconds;
                _copyAddress.Text = "Address copied";
            };
            _arenaPanel.AddChild(_copyAddress);
        }
    }

    private void AddSavedServers(VBoxContainer panel, LineEdit address, SpinBox port)
    {
        var row = new HBoxContainer { Name = "SavedServersRow" };
        var choices = new OptionButton { Name = "SavedServers", SizeFlagsHorizontal = SizeFlags.ExpandFill,
            FitToLongestItem = false, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis };
        var save = new Button { Name = "SaveServer", Text = "Save address" };
        var remove = new Button { Name = "RemoveServer", Text = "Remove saved", Disabled = true };
        var notice = new Label { Name = "SavedServerNotice", AutowrapMode = TextServer.AutowrapMode.WordSmart };
        row.AddChild(choices); row.AddChild(save); row.AddChild(remove);
        panel.AddChild(row); panel.AddChild(notice);
        string path = ProjectSettings.GlobalizePath(SavedServersPath);
        SavedServerList list = new();
        void Refresh()
        {
            choices.Clear(); choices.AddItem("Saved servers — choose an address");
            foreach (var endpoint in list.Servers) choices.AddItem($"{endpoint.Address}:{endpoint.Port}");
            choices.Select(0); remove.Disabled = true;
        }
        try { list = SavedServerList.Load(path); }
        catch (System.Exception error) when (error is System.IO.IOException || error is System.IO.InvalidDataException || error is System.UnauthorizedAccessException || error is System.Text.Json.JsonException)
        {
            notice.Text = "Saved addresses could not be read. Your file was kept; you can still enter an address.";
            save.Disabled = true;
        }
        Refresh();
        choices.ItemSelected += index =>
        {
            remove.Disabled = index == 0;
            if (index == 0) return;
            var endpoint = list.Servers[(int)index - 1];
            address.Text = endpoint.Address; port.Value = endpoint.Port;
            notice.Text = "Address selected. Press Join when ready.";
        };
        void Commit(SavedServerList updated)
        {
            try { updated.Save(path); list = updated; Refresh(); notice.Text = "Saved addresses updated."; }
            catch (System.Exception error) when (error is System.IO.IOException || error is System.IO.InvalidDataException || error is System.UnauthorizedAccessException)
            { notice.Text = "Could not save addresses. You can still enter an address and join."; }
        }
        save.Pressed += () =>
        {
            try { Commit(list.Add(address.Text, (int)port.Value)); }
            catch (System.IO.InvalidDataException error) { notice.Text = error.Message; }
        };
        remove.Pressed += () => { if (choices.Selected > 0) Commit(list.Remove(choices.Selected - 1)); };
    }

    public override void _Process(double delta)
    {
        if (_hostedMatch != null && (_session.State == "Failed" || _session.State == "Idle")) StopHostedMatch();
        _localCueRemaining = Mathf.Max(0, _localCueRemaining - (float)delta);
        _copyFeedbackRemaining = Mathf.Max(0, _copyFeedbackRemaining - (float)delta);
        if (_copyAddress != null) _copyAddress.Text = _copyFeedbackRemaining > 0 ? "Address copied" : "Copy address for a friend";
        if (_localCue != null) _localCue.Visible = _localCueRemaining > 0 && _session.State == "Connected";
        if (_status != null)
            _status.Text = _session.Status + (_session.IsServer ? $"\nConnected clients: {_session.ConnectedClientCount}" : "");
        if (_joinButton != null)
        {
            bool connecting = _session.State == "Connecting";
            _joinButton.Disabled = connecting;
            _hostButton.Disabled = connecting;
            if (MenuMode == "Join")
            {
                _joinButton.Text = connecting ? "Joining…" : _session.State == "Failed" ? "Try again" : "Join match";
                _joinHelp.Text = _session.State == "Failed"
                    ? "Check that the host is running, the address and port are correct, and your builds match.\nFor a local-network match, both computers must be on the same network; the host may need firewall access.\nYou can edit the details and try again, or return to the menu."
                    : "Ask your host for their address and port, then enter them separately.\nFor a nearby host, use the same local network and a matching game build.";
            }
        }
        if (_roster != null && _arenaPanel != null)
        {
            bool joined = _session.State == "Connected" || _session.State == "Listening";
            _panel.Visible = !joined;
            if (_connectionBackground != null) _connectionBackground.Visible = !joined;
            _arenaPanel.Visible = joined;
            _matchBackground.Visible = joined;
            if (!joined && _settingsPanel.Visible) _settingsPanel.Close();
            CharacterBody3D radarTank = null;
            bool hasLocalTank = !_session.IsServer && _session.State == "Connected"
                && _roster.Players.TryGetValue(_roster.LocalPeerId, out radarTank);
            _radarHost.Visible = hasLocalTank;
            _radar.BindPlayerTank(hasLocalTank ? radarTank : null);
            int humans = _roster.PlayerCount - _roster.BotCount;
            _arenaStatus.Text = $"Match • {_roster.MapName} • {humans} {(humans == 1 ? "player" : "players")} • {_roster.BotCount} {(_roster.BotCount == 1 ? "bot" : "bots")}\n" +
                (_session.IsServer ? (_session.ListeningAddress == "0.0.0.0"
                    ? $"Hosting on all interfaces • UDP {_session.ListeningPort} • {_session.ConnectedClientCount} connected\nJoin with this computer's LAN IPv4 address"
                    : $"Hosting {_session.ListeningAddress}:{_session.ListeningPort} • {_session.ConnectedClientCount} connected\nOpen another game window to join this address")
                    : _roster.PlayerCount == 0 ? "Waiting for a clear spawn..." : "W/S drive • A/D or mouse steer • Space jump\nEscape releases mouse • click arena to resume\nClick left mouse to fire");
            bool showDetails = MenuMode == "All" || Input.MouseMode != Input.MouseModeEnum.Captured;
            if (!showDetails)
                _arenaStatus.Text = _roster.MapName;
            if (IsHosting && showDetails)
                _arenaStatus.Text += _shareAddress.Length != 0
                    ? $"\nHosting • {_hostingAddress}\nFriends on this local network can join:\nAddress: {_shareAddress} • Port: {_sharePort}"
                    : _hostIsLocalOnly ? $"\nHosting • {_hostingAddress}\nLocal-only match; other computers cannot join."
                    : $"\nLocal-network hosting on port {_sharePort}\nNo LAN address was found. Check your network connection to invite a friend.";
            if (!_session.IsServer && _roster.Players.TryGetValue(_roster.LocalPeerId, out var localTank))
            {
                var damage = localTank.GetNode<TankDamageReceiver>("DamageReceiver");
                _arenaStatus.Text += damage.IsDestroyed
                    ? $"\nDestroyed • respawning in {damage.RespawnTimeRemaining:0.0}s"
                    : $"\nShots ready: {_roster.GetNode<NetworkCombat>("Combat").AvailableShots(_roster.LocalPeerId)}/4" +
                        (damage.IsSpawnProtected ? " • protected until you fire" : "");
            }
            _matchStatus.Text = _roster.GetNode<NetworkMatch>("Match").MatchText;
            if (joined) _scoreboard.Refresh(_roster.GetNode<NetworkScoreboard>("Scoreboard"), _roster.LocalPeerId);
            else _scoreboard.Reset();
            _arenaPanel.GetNode<Button>("ReturnMenu").Visible = MenuMode == "All" || Input.MouseMode != Input.MouseModeEnum.Captured;
            _settingsButton.Visible = MenuMode == "All" || Input.MouseMode != Input.MouseModeEnum.Captured;
            _copyAddress.Visible = IsHosting && _shareAddress.Length != 0 && Input.MouseMode != Input.MouseModeEnum.Captured;
            bool chooseAddress = IsHosting && _shareAddresses.Length > 1 && Input.MouseMode != Input.MouseModeEnum.Captured;
            _inviteHelp.Visible = chooseAddress;
            _inviteAddress.Visible = chooseAddress;
            _matchBackground.Size = new Vector2(520, _arenaPanel.Size.Y + 16);
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (PlayerSettings.GameplayInputBlocked) return;
        if (@event is InputEventKey key && key.Pressed && key.Keycode == Key.Escape)
            Input.MouseMode = Input.MouseModeEnum.Visible;
        else if (@event is InputEventMouseButton button && button.Pressed && button.ButtonIndex == MouseButton.Left
            && _roster != null && _roster.LocalPeerId != 0 && _roster.PlayerCount != 0)
            Input.MouseMode = Input.MouseModeEnum.Captured;
    }

    public override void _Notification(int what)
    {
        if (what == NotificationApplicationFocusOut) Input.MouseMode = Input.MouseModeEnum.Visible;
    }

    private void StartVisibleHost(string bindAddress, int port, int mapId)
    {
        bindAddress = bindAddress.Trim();
        if (!IPAddress.TryParse(bindAddress, out var ip)
            || ip.AddressFamily != AddressFamily.InterNetwork
            || ip.GetAddressBytes()[0] >= 224)
        {
            _hostHelp.Text = "Enter this computer's IPv4 address or use 0.0.0.0 for local network access.";
            return;
        }
        _hostHelp.Text = "127.0.0.1 is this computer only. For LAN, enter this computer's LAN IPv4 address.";
        if (_roster == null) { _session.StartMappedServer(port, ip.ToString(), ConnectionProtocol.Version, mapId); return; }
        LeaveSession();
        _hostedMatch = new HostedMatch { Name = "HostedMatch" };
        AddChild(_hostedMatch);
        if (!_hostedMatch.Start(port, ip.ToString(), mapId))
        {
            _hostHelp.Text = _hostedMatch.ServerSession.Status;
            StopHostedMatch();
            return;
        }
        _hostingAddress = $"{ip}:{port}";
        _shareAddresses = HostInviteAddresses.Build(ip.Equals(IPAddress.Any) ? IP.GetLocalAddresses() : new[] { ip.ToString() });
        _shareAddress = _shareAddresses.Length == 0 ? "" : _shareAddresses[0];
        _sharePort = port;
        _hostIsLocalOnly = IPAddress.IsLoopback(ip);
        if (_shareAddress.Length != 0) _hostingAddress = $"{_shareAddress}:{port}";
        _inviteAddress.Clear();
        foreach (string local in _shareAddresses) _inviteAddress.AddItem(local);
        if (_shareAddresses.Length != 0) _inviteAddress.Select(0);
        if (_session.Join(ip.Equals(IPAddress.Any) ? "127.0.0.1" : ip.ToString(), port))
            _roster.GetNode<NetworkMovement>("Movement").BindLocalAuthority(
                _hostedMatch.ServerRoster.GetNode<NetworkMovement>("Movement"));
    }

    private void StopHostedMatch()
    {
        if (_hostedMatch == null) return;
        _hostedMatch.Stop();
        _hostedMatch.QueueFree();
        _hostedMatch = null;
        _shareAddress = "";
        _shareAddresses = System.Array.Empty<string>();
        _inviteAddress?.Clear();
        _copyFeedbackRemaining = 0;
        _sharePort = 0;
        _hostIsLocalOnly = false;
    }

    private void LeaveSession() { _session.Disconnect(); StopHostedMatch(); }

    private void ReturnToMenu()
    {
        LeaveSession();
        GetTree().ChangeSceneToFile("res://scenes/main_menu.tscn");
    }

    private void ClearRadar()
    {
        _radarHost.Visible = false;
        _radar.BindPlayerTank(null);
        _localCueRemaining = 0;
    }

    private void ShowLocalCue(NetworkCombat.CombatCueKind kind, Vector3 position, int peer)
    {
        if (peer != _roster.LocalPeerId || _localCue == null
            || kind is NetworkCombat.CombatCueKind.Fire or NetworkCombat.CombatCueKind.Ricochet)
            return;
        _localCue.Text = kind switch
        {
            NetworkCombat.CombatCueKind.Destruction => "DESTROYED",
            NetworkCombat.CombatCueKind.ProtectedHit => "BLOCKED",
            _ => "BACK IN"
        };
        _localCue.AddThemeColorOverride("font_color", kind switch
        {
            NetworkCombat.CombatCueKind.Destruction => new Color(1, 0.4f, 0.45f),
            NetworkCombat.CombatCueKind.ProtectedHit => new Color(0.8f, 0.6f, 1),
            _ => new Color(0.5f, 1, 0.7f)
        });
        _localCueRemaining = 0.75f;
    }

    private void ShowShooterBlocked(int shooter, int victim, Vector3 position)
    {
        if (_localCue == null || shooter != _roster.LocalPeerId || shooter == victim) return;
        _localCue.Text = "SHIELDED";
        _localCue.AddThemeColorOverride("font_color", new Color(0.8f, 0.6f, 1));
        _localCueRemaining = 0.75f;
    }

    public override void _ExitTree()
    {
        if (_radarHost != null)
        {
            _session.SessionReset -= ClearRadar;
            _roster.GetNode<NetworkCombat>("Combat").CueObserved -= ShowLocalCue;
            _roster.GetNode<NetworkCombat>("Combat").ProtectedHitObserved -= ShowShooterBlocked;
        }
    }
}
