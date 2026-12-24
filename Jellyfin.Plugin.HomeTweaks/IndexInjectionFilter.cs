using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.HomeTweaks;

/// <summary>
/// Adds the tweak block to the web interface's main page as it is served.
/// Nothing on disk is changed, so server updates and Docker file permissions
/// do not matter, and uninstalling the plugin leaves no trace.
/// </summary>
public sealed class IndexInjectionFilter : IStartupFilter
{
    private readonly TweakBundle _bundle;
    private readonly ILogger<IndexInjectionFilter> _logger;

    public IndexInjectionFilter(TweakBundle bundle, ILogger<IndexInjectionFilter> logger)
    {
        _bundle = bundle;
        _logger = logger;
    }

    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
    {
        return app =>
        {
            // Added first so it wraps everything else, including response compression.
            app.Use(async (HttpContext context, RequestDelegate nextMiddleware) =>
            {
                await InvokeAsync(context, nextMiddleware).ConfigureAwait(false);
            });
            next(app);
        };
    }

    private async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        var request = context.Request;
        if (_bundle.Html.Length == 0
            || !HttpMethods.IsGet(request.Method)
            || !IsIndexRequest(request.Path.Value))
        {
            await next(context).ConfigureAwait(false);
            return;
        }

        // Ask the server for the whole page, uncompressed, every time. Without this
        // we could get a compressed body, a partial one, or a "not modified" reply
        // that makes the TV keep a copy from before the tweaks existed.
        request.Headers.Remove("Accept-Encoding");
        request.Headers.Remove("Range");
        request.Headers.Remove("If-Range");
        request.Headers.Remove("If-None-Match");
        request.Headers.Remove("If-Modified-Since");

        var response = context.Response;
        var realBody = response.Body;
        using var buffer = new MemoryStream();
        response.Body = buffer;
        try
        {
            await next(context).ConfigureAwait(false);
        }
        finally
        {
            response.Body = realBody;
        }

        buffer.Position = 0;

        var isPage = response.StatusCode == StatusCodes.Status200OK
            && response.ContentType is not null
            && response.ContentType.Contains("text/html", StringComparison.OrdinalIgnoreCase);
        if (!isPage)
        {
            await buffer.CopyToAsync(realBody).ConfigureAwait(false);
            return;
        }

        var original = buffer.ToArray();
        byte[] output = original;
        try
        {
            var html = Encoding.UTF8.GetString(original);
            var bodyEnd = html.LastIndexOf("</body>", StringComparison.OrdinalIgnoreCase);
            if (bodyEnd >= 0 && !html.Contains(TweakBundle.Marker, StringComparison.Ordinal))
            {
                html = string.Concat(html.AsSpan(0, bodyEnd), _bundle.Html, html.AsSpan(bodyEnd));
                output = Encoding.UTF8.GetBytes(html);
            }
        }
        catch (Exception ex)
        {
            // A broken tweak block must never take the whole interface down.
            _logger.LogWarning(ex, "Home Tweaks: could not add tweaks; serving the page unchanged");
            output = original;
        }

        if (!ReferenceEquals(output, original))
        {
            // The page changed, so the server's cache markers no longer describe it.
            response.Headers.Remove("ETag");
            response.Headers.Remove("Last-Modified");
            response.Headers.Remove("Accept-Ranges");
            response.Headers["Cache-Control"] = "no-cache";
            response.ContentType = "text/html; charset=utf-8";
        }

        response.ContentLength = output.Length;
        await realBody.WriteAsync(output).ConfigureAwait(false);
    }

    // The page is reached as /web, /web/ or /web/index.html, optionally behind a
    // base URL such as /jellyfin/web/.
    private static bool IsIndexRequest(string? path)
    {
        if (string.IsNullOrEmpty(path))
        {
            return false;
        }

        return path.EndsWith("/web/index.html", StringComparison.OrdinalIgnoreCase)
            || path.EndsWith("/web/", StringComparison.OrdinalIgnoreCase)
            || path.EndsWith("/web", StringComparison.OrdinalIgnoreCase);
    }
}
