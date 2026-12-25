using System;
using System.IO;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using MediaBrowser.Controller.Library;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.HomeTweaks;

/// <summary>
/// Lets profiles without a password sign in with one click.
///
/// The login screen skips the password prompt for a profile only when the server
/// says that profile has no password. Jellyfin 12 stopped saying so (it reports
/// "has a password" for everyone), so every profile gets the prompt. This puts
/// the real answer back into the list of profiles the login screen asks for.
///
/// Trade-off: anyone who can open the login screen can tell which profiles have
/// no password. Those profiles could already be entered by leaving the password
/// blank, so this exposes nothing that was protected.
/// </summary>
public sealed class PasswordlessProfilesFilter : IStartupFilter
{
    // Only Jellyfin's own sign-in is checked. A profile that signs in through
    // something else (LDAP, for example) has no password stored here, but is not
    // passwordless.
    private const string BuiltInSignIn = "Jellyfin.Server.Implementations.Users.DefaultAuthenticationProvider";

    private readonly ILogger<PasswordlessProfilesFilter> _logger;

    public PasswordlessProfilesFilter(ILogger<PasswordlessProfilesFilter> logger)
    {
        _logger = logger;
    }

    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
    {
        return app =>
        {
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
        var path = request.Path.Value;
        if (!HttpMethods.IsGet(request.Method)
            || string.IsNullOrEmpty(path)
            || !path.EndsWith("/Users/Public", StringComparison.OrdinalIgnoreCase))
        {
            await next(context).ConfigureAwait(false);
            return;
        }

        // We need the plain, uncompressed list to be able to edit it.
        request.Headers.Remove("Accept-Encoding");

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

        var original = buffer.ToArray();
        var output = original;

        var isJson = response.StatusCode == StatusCodes.Status200OK
            && response.ContentType is not null
            && response.ContentType.Contains("json", StringComparison.OrdinalIgnoreCase);
        if (isJson)
        {
            try
            {
                output = Rewrite(original, context.RequestServices.GetRequiredService<IUserManager>()) ?? original;
            }
            catch (Exception ex)
            {
                // Never break the login screen: fall back to what the server said.
                _logger.LogWarning(ex, "Home Tweaks: could not mark passwordless profiles; leaving the list unchanged");
                output = original;
            }
        }

        if (response.ContentLength is not null || !ReferenceEquals(output, original))
        {
            response.ContentLength = output.Length;
        }

        await realBody.WriteAsync(output).ConfigureAwait(false);
    }

    // Returns the edited list, or null when nothing needed changing.
    private static byte[]? Rewrite(byte[] json, IUserManager userManager)
    {
        if (JsonNode.Parse(json) is not JsonArray profiles)
        {
            return null;
        }

        var changed = false;
        foreach (var node in profiles)
        {
            if (node is not JsonObject profile
                || !Guid.TryParse(profile["Id"]?.GetValue<string>(), out var id))
            {
                continue;
            }

            var user = userManager.GetUserById(id);
            if (user is null
                || !string.Equals(user.AuthenticationProviderId, BuiltInSignIn, StringComparison.Ordinal)
                || !string.IsNullOrEmpty(user.Password))
            {
                continue;
            }

            profile["HasPassword"] = false;
            profile["HasConfiguredPassword"] = false;
            changed = true;
        }

        return changed ? Encoding.UTF8.GetBytes(profiles.ToJsonString()) : null;
    }
}
