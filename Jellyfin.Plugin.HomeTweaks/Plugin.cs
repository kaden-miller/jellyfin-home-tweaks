using System;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Common.Plugins;
using MediaBrowser.Model.Plugins;
using MediaBrowser.Model.Serialization;

namespace Jellyfin.Plugin.HomeTweaks;

/// <summary>
/// Home Tweaks: adds the scripts and styles from the repo's /tweaks folder
/// to the Jellyfin web interface.
/// </summary>
public class Plugin : BasePlugin<PluginConfiguration>
{
    public Plugin(IApplicationPaths applicationPaths, IXmlSerializer xmlSerializer)
        : base(applicationPaths, xmlSerializer)
    {
    }

    public override string Name => "Home Tweaks";

    public override string Description => "Our own tweaks to the Jellyfin web interface.";

    // Never change this: it is how the server recognises the plugin across updates.
    public override Guid Id => Guid.Parse("343acffb-60eb-494b-b6ed-ad1a1d7b62d8");
}

/// <summary>
/// The plugin has no settings; Jellyfin just requires this class to exist.
/// </summary>
public class PluginConfiguration : BasePluginConfiguration
{
}
