using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;

namespace TankArena.Networking;

/// <summary>Presentation candidates from local interfaces; never discovers or contacts servers.</summary>
public static class HostInviteAddresses
{
    public const int MaximumChoices = 16;

    public static string[] Build(IEnumerable<string> localAddresses)
    {
        ArgumentNullException.ThrowIfNull(localAddresses);
        var result = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (string address in localAddresses)
        {
            if (!IPAddress.TryParse(address, out var ip) || ip.AddressFamily != AddressFamily.InterNetwork
                || IPAddress.IsLoopback(ip)) continue;
            byte[] bytes = ip.GetAddressBytes();
            if (bytes[0] == 0 || bytes[0] >= 224 || (bytes[0] == 169 && bytes[1] == 254)) continue;
            string normalized = ip.ToString();
            if (!seen.Add(normalized)) continue;
            result.Add(normalized);
            if (result.Count == MaximumChoices) break;
        }
        return result.ToArray();
    }
}
