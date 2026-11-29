using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;

// Original loopback-only diagnostic relay. One client per relay, never a game/server dependency.
if (args.Length != 8)
{
    Console.Error.WriteLine("Expected: listen-port server-port delay-ms jitter-ms loss-percent seed control-file stats-file");
    return 1;
}
if (!int.TryParse(args[0], out int listenPort) || !int.TryParse(args[1], out int serverPort)
    || listenPort < 1024 || listenPort > 65535 || serverPort < 1024 || serverPort > 65535 || listenPort == serverPort
    || !int.TryParse(args[2], out int delay) || delay < 0 || delay > 1000
    || !int.TryParse(args[3], out int jitter) || jitter < 0 || jitter > 500
    || !double.TryParse(args[4], System.Globalization.CultureInfo.InvariantCulture, out double loss) || !double.IsFinite(loss) || loss < 0 || loss > 100
    || !int.TryParse(args[5], out int seed))
{
    Console.Error.WriteLine("Invalid relay settings.");
    return 1;
}
string controlFile = Path.GetFullPath(args[6]), statsFile = Path.GetFullPath(args[7]);
using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
socket.Bind(new IPEndPoint(IPAddress.Loopback, listenPort));
socket.Blocking = false;
var server = new IPEndPoint(IPAddress.Loopback, serverPort);
IPEndPoint? client = null;
var clock = Stopwatch.StartNew();
var random = new Random(seed);
var pending = new PriorityQueue<Datagram, long>();
const int MaximumQueuedPackets = 2048;
const int MaximumQueuedBytes = 4 * 1024 * 1024;
long queuedBytes = 0, sequence = 0, lastUp = 0, lastDown = 0, nextStats = 0, nextControl = 0;
var stats = new RelayStats();
string mode = "resume";
var buffer = new byte[65535];
Console.WriteLine($"RELAY_READY 127.0.0.1:{listenPort} -> 127.0.0.1:{serverPort}");

void Dropped(bool up) { if (up) stats.DroppedUp++; else stats.DroppedDown++; }
bool WriteStats()
{
    stats.PendingPackets = pending.Count;
    stats.ElapsedMilliseconds = clock.ElapsedMilliseconds;
    stats.Mode = mode;
    string temporary = statsFile + ".tmp";
    try
    {
        File.WriteAllText(temporary, JsonSerializer.Serialize(stats));
        File.Move(temporary, statsFile, true);
        return true;
    }
    catch (IOException) { return false; }
}

// A bounded lifespan also prevents an abandoned test helper from persisting indefinitely.
while (clock.Elapsed.TotalSeconds < 120)
{
    long now = clock.ElapsedMilliseconds;
    if (now >= nextControl)
    {
        nextControl = now + 10;
        try
        {
            string requested = File.Exists(controlFile) ? File.ReadAllText(controlFile).Trim() : "resume";
            if (requested == "stop") { mode = "stop"; break; }
            if (requested is "resume" or "pause" && requested != mode)
            {
                mode = requested;
                if (mode == "pause")
                    while (pending.TryDequeue(out var discarded, out _)) { queuedBytes -= discarded.Bytes.Length; Dropped(discarded.Up); }
            }
        }
        catch (IOException) { /* A control writer can briefly own the file; retain the last mode. */ }
    }
    // Bound receive work so a flood cannot starve forwarding or control-file checks.
    for (int received = 0; received < 256; received++)
    {
        EndPoint source = new IPEndPoint(IPAddress.Any, 0);
        int size;
        try { size = socket.ReceiveFrom(buffer, ref source); }
        catch (SocketException ex) when (ex.SocketErrorCode == SocketError.WouldBlock) { break; }
        catch (SocketException ex) when (ex.SocketErrorCode == SocketError.ConnectionReset) { continue; }
        var sender = (IPEndPoint)source;
        if (!IPAddress.IsLoopback(sender.Address)) continue;
        bool up = !sender.Equals(server);
        if (up)
        {
            if (client is null || !client.Equals(sender))
            {
                // Reconnecting changes the client's UDP endpoint. Old traffic is not replayed into it.
                while (pending.TryDequeue(out var old, out _)) { queuedBytes -= old.Bytes.Length; Dropped(old.Up); }
                client = sender;
            }
            stats.ReceivedUp++;
        }
        else stats.ReceivedDown++;
        if (client is null || mode == "pause" || random.NextDouble() * 100 < loss) { Dropped(up); continue; }
        if (pending.Count >= MaximumQueuedPackets || queuedBytes + size > MaximumQueuedBytes)
        { stats.QueueOverflow++; Dropped(up); continue; }
        var packet = new Datagram(buffer.AsSpan(0, size).ToArray(), up ? server : client, up, ++sequence);
        long due = now + Math.Max(0, delay + random.Next(-jitter, jitter + 1));
        pending.Enqueue(packet, due);
        queuedBytes += size;
        stats.MaximumQueue = Math.Max(stats.MaximumQueue, pending.Count);
    }
    while (pending.TryPeek(out _, out long due) && due <= clock.ElapsedMilliseconds)
    {
        var packet = pending.Dequeue();
        queuedBytes -= packet.Bytes.Length;
        try
        {
            socket.SendTo(packet.Bytes, packet.Destination);
            if (packet.Up)
            {
                stats.SentUp++; stats.BytesUp += packet.Bytes.Length;
                if (packet.Sequence < lastUp) stats.ReorderedUp++;
                lastUp = Math.Max(lastUp, packet.Sequence);
            }
            else
            {
                stats.SentDown++; stats.BytesDown += packet.Bytes.Length;
                if (packet.Sequence < lastDown) stats.ReorderedDown++;
                lastDown = Math.Max(lastDown, packet.Sequence);
            }
        }
        catch (SocketException ex) when (ex.SocketErrorCode is SocketError.WouldBlock or SocketError.ConnectionReset)
        { Dropped(packet.Up); }
    }
    if (now >= nextStats) { nextStats = now + 250; WriteStats(); }
    Thread.Sleep(1);
}
bool saved = false;
for (int attempt = 0; attempt < 10 && !saved; attempt++)
{
    saved = WriteStats();
    if (!saved) Thread.Sleep(10);
}
if (!saved) throw new IOException("Could not save final relay statistics.");
Console.WriteLine("RELAY_STOP " + JsonSerializer.Serialize(stats));
return 0;

internal sealed record Datagram(byte[] Bytes, IPEndPoint Destination, bool Up, long Sequence);
internal sealed class RelayStats
{
    public long ReceivedUp { get; set; }
    public long ReceivedDown { get; set; }
    public long DroppedUp { get; set; }
    public long DroppedDown { get; set; }
    public long SentUp { get; set; }
    public long SentDown { get; set; }
    public long BytesUp { get; set; }
    public long BytesDown { get; set; }
    public long ReorderedUp { get; set; }
    public long ReorderedDown { get; set; }
    public long QueueOverflow { get; set; }
    public long ElapsedMilliseconds { get; set; }
    public int MaximumQueue { get; set; }
    public int PendingPackets { get; set; }
    public string Mode { get; set; } = "resume";
}
