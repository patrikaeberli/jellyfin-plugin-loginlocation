using System.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Jellyfin.Plugin.LoginLocation;

[ApiController]
[Authorize]
[Route("LoginLocation")]
public class LoginLocationController : ControllerBase
{
    /// <summary>Adresse dieser Verbindung aus Sicht des Servers + passende Standorte (für die Einstellungsseite).</summary>
    [HttpGet("WhoAmI")]
    public ActionResult WhoAmI()
    {
        var ip = HttpContext.Items[LoginFilterMiddleware.RawIpKey] as IPAddress
                 ?? SiteMatcher.Normalize(HttpContext.Connection.RemoteIpAddress);
        var cfg = Plugin.Instance?.Configuration;
        var sites = cfg is null ? new List<SiteEntry>() : SiteMatcher.Match(cfg, ip);
        return Ok(new
        {
            Ip = ip?.ToString(),
            Sites = sites.Select(s => s.Name).ToArray(),
        });
    }
}
