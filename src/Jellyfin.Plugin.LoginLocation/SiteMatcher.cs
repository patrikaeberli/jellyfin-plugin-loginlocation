using System.Net;

namespace Jellyfin.Plugin.LoginLocation;

/// <summary>Ordnet eine IP-Adresse den konfigurierten Standorten zu.</summary>
public static class SiteMatcher
{
    private static readonly char[] Separators = { ',', ';', ' ', '\n', '\r', '\t' };

    /// <summary>::ffff:1.2.3.4 → 1.2.3.4, damit IPv4-Einträge auch auf Dual-Stack-Sockets passen.</summary>
    public static IPAddress? Normalize(IPAddress? ip)
        => ip is not null && ip.IsIPv4MappedToIPv6 ? ip.MapToIPv4() : ip;

    public static List<SiteEntry> Match(PluginConfiguration cfg, IPAddress? ip)
    {
        var result = new List<SiteEntry>();
        ip = Normalize(ip);
        if (ip is null)
        {
            return result;
        }

        foreach (var site in cfg.Sites ?? new List<SiteEntry>())
        {
            var parts = (site.Networks ?? string.Empty).Split(Separators, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Any(p => Contains(p, ip)))
            {
                result.Add(site);
            }
        }

        return result;
    }

    /// <summary>"100.64.0.3" oder "192.168.1.0/24" (Host-Bits dürfen gesetzt sein, z.B. 192.168.1.5/24).</summary>
    public static bool Contains(string spec, IPAddress ip)
    {
        spec = spec.Trim();
        var slash = spec.IndexOf('/', StringComparison.Ordinal);
        var addrPart = slash >= 0 ? spec[..slash] : spec;
        if (!IPAddress.TryParse(addrPart, out var net))
        {
            return false;
        }

        net = Normalize(net)!;
        if (net.AddressFamily != ip.AddressFamily)
        {
            return false;
        }

        var a = net.GetAddressBytes();
        var b = ip.GetAddressBytes();
        var prefix = a.Length * 8;
        if (slash >= 0 && (!int.TryParse(spec[(slash + 1)..], out prefix) || prefix < 0 || prefix > a.Length * 8))
        {
            return false;
        }

        for (var i = 0; i < a.Length && prefix > 0; i++, prefix -= 8)
        {
            var bits = Math.Min(8, prefix);
            var mask = (0xFF << (8 - bits)) & 0xFF;
            if ((a[i] & mask) != (b[i] & mask))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Jellyfin liefert IDs ohne Bindestriche; so passen beide Schreibweisen.</summary>
    public static Guid? ParseId(string? id) => Guid.TryParse(id, out var g) ? g : null;
}
