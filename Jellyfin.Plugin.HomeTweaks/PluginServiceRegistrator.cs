using MediaBrowser.Controller;
using MediaBrowser.Controller.Plugins;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Jellyfin.Plugin.HomeTweaks;

/// <summary>
/// Called by Jellyfin at startup; hooks the page rewriter into the web server.
/// </summary>
public class PluginServiceRegistrator : IPluginServiceRegistrator
{
    public void RegisterServices(IServiceCollection serviceCollection, IServerApplicationHost applicationHost)
    {
        serviceCollection.AddSingleton<TweakBundle>();
        serviceCollection.AddSingleton<IStartupFilter, IndexInjectionFilter>();
        serviceCollection.AddSingleton<IStartupFilter, PasswordlessProfilesFilter>();
    }
}
