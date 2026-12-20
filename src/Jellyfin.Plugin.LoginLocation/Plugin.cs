using MediaBrowser.Common.Configuration;
using MediaBrowser.Common.Plugins;
using MediaBrowser.Model.Plugins;
using MediaBrowser.Model.Serialization;

namespace Jellyfin.Plugin.LoginLocation;

/// <summary>Einstiegspunkt des Plugins.</summary>
public class Plugin : BasePlugin<PluginConfiguration>, IHasWebPages
{
    public Plugin(IApplicationPaths applicationPaths, IXmlSerializer xmlSerializer)
        : base(applicationPaths, xmlSerializer)
    {
        Instance = this;
    }

    public static Plugin? Instance { get; private set; }

    public override string Name => "Login nach Standort";

    // Nie ändern, sonst sieht Jellyfin es als neues Plugin
    public override Guid Id => Guid.Parse("fa2ef0ba-459d-455c-8abf-32a55e2e06d2");

    public override string Description => "Zeigt auf der Login-Seite nur die User des Standorts, von dem aus zugegriffen wird.";

    public IEnumerable<PluginPageInfo> GetPages()
    {
        yield return new PluginPageInfo
        {
            Name = Name,
            EmbeddedResourcePath = "Jellyfin.Plugin.LoginLocation.Configuration.configPage.html",
        };
    }
}

/// <summary>Einstellungen (Dashboard → Plugins → Login nach Standort).</summary>
public class PluginConfiguration : BasePluginConfiguration
{
    public List<SiteEntry> Sites { get; set; } = new();

    /// <summary>Zugriff von einer Adresse, die zu keinem Standort passt: true = alle User zeigen, false = keine.</summary>
    public bool UnknownShowAll { get; set; } = true;
}

/// <summary>Ein Standort: Name, Adressen (IP oder CIDR, mit Komma getrennt) und die User-IDs für die Login-Seite.</summary>
public class SiteEntry
{
    public string Name { get; set; } = string.Empty;

    public string Networks { get; set; } = string.Empty;

    public List<string> UserIds { get; set; } = new();
}
