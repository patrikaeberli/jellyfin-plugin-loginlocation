using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using MediaBrowser.Controller;
using MediaBrowser.Controller.Plugins;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Jellyfin.Plugin.LoginLocation;

public class PluginServiceRegistrator : IPluginServiceRegistrator
{
    public void RegisterServices(IServiceCollection services, IServerApplicationHost applicationHost)
        => services.AddTransient<IStartupFilter, LoginFilterStartupFilter>();
}

/// <summary>Setzt die Middleware ganz an den Anfang – vor Jellyfins Forwarded-Headers-Auswertung.</summary>
public class LoginFilterStartupFilter : IStartupFilter
{
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        app.UseMiddleware<LoginFilterMiddleware>();
        next(app);
    };
}

/// <summary>
/// Filtert GET /Users/Public (die User-Kacheln der Login-Seite, genutzt von Web und den nativen Apps)
/// nach der Adresse, von der die Verbindung kommt. Massgebend ist die rohe Verbindungs-IP
/// (z.B. der nginx-Proxy des Standorts), nicht X-Forwarded-For.
/// </summary>
public class LoginFilterMiddleware
{
    public const string RawIpKey = "LoginLocation.RawIp";

    private readonly RequestDelegate _next;

    public LoginFilterMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext ctx)
    {
        var raw = SiteMatcher.Normalize(ctx.Connection.RemoteIpAddress);
        ctx.Items[RawIpKey] = raw;

        var cfg = Plugin.Instance?.Configuration;
        var path = ctx.Request.Path.Value ?? string.Empty;
        if (cfg is null
            || cfg.Sites is null
            || cfg.Sites.Count == 0
            || !HttpMethods.IsGet(ctx.Request.Method)
            || !path.EndsWith("/Users/Public", StringComparison.OrdinalIgnoreCase))
        {
            await _next(ctx);
            return;
        }

        var sites = SiteMatcher.Match(cfg, raw);
        if (sites.Count == 0 && cfg.UnknownShowAll)
        {
            await _next(ctx);
            return;
        }

        var allowed = sites
            .SelectMany(s => s.UserIds ?? new List<string>())
            .Select(SiteMatcher.ParseId)
            .Where(g => g.HasValue)
            .Select(g => g!.Value)
            .ToHashSet();

        ctx.Request.Headers.Remove("Accept-Encoding");
        ctx.Request.Headers.Remove("If-None-Match");
        ctx.Request.Headers.Remove("If-Modified-Since");

        var original = ctx.Response.Body;
        using var buffer = new MemoryStream();
        ctx.Response.Body = buffer;
        try
        {
            await _next(ctx);
        }
        finally
        {
            ctx.Response.Body = original;
        }

        buffer.Position = 0;
        if (ctx.Response.StatusCode != 200)
        {
            await buffer.CopyToAsync(original);
            return;
        }

        var text = await new StreamReader(buffer, Encoding.UTF8).ReadToEndAsync();
        var filtered = Filter(text, allowed);
        if (filtered is null)
        {
            buffer.Position = 0;
            await buffer.CopyToAsync(original);
            return;
        }

        var bytes = Encoding.UTF8.GetBytes(filtered);
        ctx.Response.Headers.Remove("ETag");
        ctx.Response.Headers.CacheControl = "no-store";
        ctx.Response.ContentLength = bytes.Length;
        await original.WriteAsync(bytes);
    }

    /// <summary>Behält nur die erlaubten User. null = unbekanntes Format, Antwort unverändert lassen.</summary>
    private static string? Filter(string json, HashSet<Guid> allowed)
    {
        try
        {
            if (JsonNode.Parse(json) is not JsonArray users)
            {
                return null;
            }

            var keep = new JsonArray();
            foreach (var u in users.ToList())
            {
                var idNode = u is JsonObject o ? (o["Id"] ?? o["id"]) : null;
                var id = SiteMatcher.ParseId(idNode?.GetValue<string>());
                if (id.HasValue && allowed.Contains(id.Value))
                {
                    users.Remove(u);
                    keep.Add(u);
                }
            }

            return keep.ToJsonString();
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or FormatException)
        {
            return null;
        }
    }
}
