using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;

namespace TankArena.Networking;

/// <summary>Bounded handoff from blocking terminal input to Godot's main thread.</summary>
public sealed class ServerOperatorInbox
{
    public const int MaximumPendingCommands = 16;
    private readonly Queue<string> _lines = new();
    private readonly object _gate = new();
    private int _dropped;
    public int TakeDroppedCount() { lock (_gate) { int count = _dropped; _dropped = 0; return count; } }
    public bool TryTake(out string line)
    {
        lock (_gate)
        {
            if (_lines.Count == 0) { line = ""; return false; }
            line = _lines.Dequeue(); return true;
        }
    }
    public void Read(TextReader reader, CancellationToken cancellation)
    {
        var line = new StringBuilder();
        bool oversized = false;
        bool firstCharacter = true;
        while (!cancellation.IsCancellationRequested)
        {
            int next = reader.Read();
            if (firstCharacter)
            {
                firstCharacter = false;
                // Windows redirected UTF-8 stdin can prefix the first command with a BOM.
                if (next == 0xfeff) continue;
            }
            if (next == -1)
            {
                if (line.Length > 0 || oversized) Enqueue(oversized ? new string('x', ServerOperatorCommand.MaximumLineCharacters + 1) : line.ToString());
                return;
            }
            if (next == '\n')
            {
                Enqueue(oversized ? new string('x', ServerOperatorCommand.MaximumLineCharacters + 1) : line.ToString());
                line.Clear(); oversized = false;
            }
            else if (next != '\r')
            {
                if (line.Length < ServerOperatorCommand.MaximumLineCharacters) line.Append((char)next);
                else oversized = true;
            }
        }
    }
    private void Enqueue(string line)
    {
        lock (_gate)
        {
            if (_lines.Count == MaximumPendingCommands) { _dropped++; return; }
            _lines.Enqueue(line);
        }
    }
}
