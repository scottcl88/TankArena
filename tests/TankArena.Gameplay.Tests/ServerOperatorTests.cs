using System;
using System.IO;
using System.Threading;
using TankArena.Networking;

namespace TankArena.Gameplay.Tests;

internal static class ServerOperatorTests
{
    public static void Run()
    {
        Check(ServerOperatorCommand.TryParse(" status\t", out var status) && status.Verb == "status", "Whitespace status rejected.");
        Check(ServerOperatorCommand.TryParse("help", out _), "Help rejected.");
        Check(ServerOperatorCommand.TryParse("kick 2147483647", out var kick) && kick.PeerId == int.MaxValue, "Valid ID rejected.");
        foreach (string bad in new[] { "", "quit", "STATUS", "status extra", "kick", "kick Pilot", "kick 1", "kick 0", "kick -5", "kick +2",
            "kick 2147483648", "kick 2 extra", "kick 2;status", "status\n", "status\0", new string('x', 129) })
            Check(!ServerOperatorCommand.TryParse(bad, out _), "Invalid command accepted: " + bad);
        var inbox = new ServerOperatorInbox();
        inbox.Read(new StringReader(new string('x', 10000) + "\r\nstatus\nhelp"), CancellationToken.None);
        Check(inbox.TryTake(out string longLine) && !ServerOperatorCommand.TryParse(longLine, out _), "Oversized line became a valid prefix.");
        Check(inbox.TryTake(out string next) && next == "status", "Oversized input lost next command.");
        Check(inbox.TryTake(out next) && next == "help", "EOF lost final line.");
        Check(!inbox.TryTake(out _), "EOF created extra command.");
        inbox.Read(new StringReader("\uFEFFstatus\n\uFEFFstatus\n"), CancellationToken.None);
        Check(inbox.TryTake(out next) && next == "status", "Initial UTF-8 BOM corrupted command.");
        Check(inbox.TryTake(out next) && !ServerOperatorCommand.TryParse(next, out _), "Embedded BOM was silently stripped.");
        inbox.Read(new StringReader(string.Concat(System.Linq.Enumerable.Repeat("status\n", 100))), CancellationToken.None);
        int count = 0; while (inbox.TryTake(out _)) count++;
        Check(count == ServerOperatorInbox.MaximumPendingCommands && inbox.TakeDroppedCount() == 84 && inbox.TakeDroppedCount() == 0, "Inbox bound/counter failed.");
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();
        inbox.Read(new StringReader("kick 2\n"), cancelled.Token);
        Check(!inbox.TryTake(out _), "Cancelled reader accepted command.");
    }
    private static void Check(bool ok, string message) { if (!ok) throw new InvalidOperationException(message); }
}
