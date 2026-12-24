using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.HomeTweaks;

/// <summary>
/// Reads the tweak files baked into the plugin and turns them into one block
/// of HTML, built once at startup.
/// </summary>
public sealed class TweakBundle
{
    /// <summary>Marks our block in the page, so it is never added twice.</summary>
    public const string Marker = "<!-- home-tweaks:start";

    private const string ResourcePrefix = "tweaks/";

    public TweakBundle(ILogger<TweakBundle> logger)
    {
        var assembly = typeof(TweakBundle).Assembly;
        var version = assembly.GetName().Version?.ToString() ?? "0.0.0.0";

        var names = assembly.GetManifestResourceNames()
            .Where(n => n.StartsWith(ResourcePrefix, StringComparison.Ordinal))
            .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var html = new StringBuilder();
        html.Append(Marker).Append(" v").Append(version).Append(" -->\n");

        var loaded = new List<string>();
        foreach (var name in names)
        {
            var file = name.Substring(ResourcePrefix.Length);
            var text = Read(assembly, name);
            if (string.IsNullOrWhiteSpace(text))
            {
                continue;
            }

            var label = WebUtility.HtmlEncode(file);
            if (file.EndsWith(".css", StringComparison.OrdinalIgnoreCase))
            {
                html.Append("<style data-home-tweak=\"").Append(label).Append("\">\n")
                    .Append(EscapeClosingTag(text, "style"))
                    .Append("\n</style>\n");
                loaded.Add(file);
            }
            else if (file.EndsWith(".js", StringComparison.OrdinalIgnoreCase))
            {
                // One <script> per file, so a mistake in one tweak cannot stop the others.
                html.Append("<script data-home-tweak=\"").Append(label).Append("\">\n")
                    .Append(EscapeClosingTag(text, "script"))
                    .Append("\n</script>\n");
                loaded.Add(file);
            }
        }

        html.Append("<!-- home-tweaks:end -->\n");

        Html = loaded.Count > 0 ? html.ToString() : string.Empty;
        logger.LogInformation(
            "Home Tweaks {Version}: loaded {Count} tweak file(s): {Files}",
            version,
            loaded.Count,
            string.Join(", ", loaded));
    }

    /// <summary>Gets the HTML to add to the page; empty when there are no tweaks.</summary>
    public string Html { get; }

    private static string Read(Assembly assembly, string name)
    {
        using var stream = assembly.GetManifestResourceStream(name);
        if (stream is null)
        {
            return string.Empty;
        }

        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }

    // Text like "</script>" inside a tweak would end our tag early; "<\/script>" means
    // the same thing to JavaScript and CSS but not to the HTML parser.
    private static string EscapeClosingTag(string text, string tag)
    {
        return Regex.Replace(text, "</(" + tag + ")", "<\\/$1", RegexOptions.IgnoreCase);
    }
}
