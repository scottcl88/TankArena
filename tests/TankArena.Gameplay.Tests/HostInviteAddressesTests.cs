using System;
using System.Linq;
using TankArena.Networking;

namespace TankArena.Gameplay.Tests;

internal static class HostInviteAddressesTests
{
    public static void Run()
    {
        Check(HostInviteAddresses.Build(Array.Empty<string>()).Length == 0, "No interfaces must yield no invite.");
        string[] rejected = { "", "bad host", "example.com", "192.168.1.2:28740", "::1", "2001:db8::1",
            "::ffff:192.168.1.2", "0.0.0.0", "0.1.2.3", "127.0.0.1", "127.2.3.4", "169.254.1.2",
            "224.0.0.1", "239.1.2.3", "255.255.255.255" };
        Check(HostInviteAddresses.Build(rejected).Length == 0, "Non-invite addresses were offered.");
        var choices = HostInviteAddresses.Build(new[] { "127.0.0.1", "192.168.1.20", "10.8.0.2", "192.168.1.20", "172.16.0.4" });
        Check(choices.SequenceEqual(new[] { "192.168.1.20", "10.8.0.2", "172.16.0.4" }), "Adapter order/unique alternatives were lost.");
        Check(HostInviteAddresses.Build(new[] { "169.1.2.3", "169.254.3.4" }).SequenceEqual(new[] { "169.1.2.3" }),
            "The link-local exclusion must not discard every 169.x address.");
        var many = Enumerable.Range(1, HostInviteAddresses.MaximumChoices + 4).Select(index => $"10.0.0.{index}");
        choices = HostInviteAddresses.Build(many);
        Check(choices.Length == HostInviteAddresses.MaximumChoices && choices[0] == "10.0.0.1"
            && choices[^1] == $"10.0.0.{HostInviteAddresses.MaximumChoices}", "Invite UI choices must stay bounded and ordered.");
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
