namespace PTView.SDK.Plugins;

/// <summary>
/// Represents the current lifecycle state of a PTView plugin.
/// </summary>
public enum PluginLifecycleState
{
    /// <summary>Plugin has not been loaded or has been unloaded from memory.</summary>
    Unloaded = 0,
    /// <summary>Plugin assembly has been loaded into its <see cref="System.Runtime.Loader.AssemblyLoadContext"/>.</summary>
    Loaded = 1,
    /// <summary>Plugin <see cref="IPTViewPlugin.InitializeAsync"/> has completed and components are registered.</summary>
    Initialized = 2,
    /// <summary>Plugin has been started via <see cref="IPTViewPlugin.StartAsync"/> and is actively running.</summary>
    Active = 3,
    /// <summary>Plugin has been stopped via <see cref="IPTViewPlugin.StopAsync"/> and is currently disabled.</summary>
    Disabled = 4,
    /// <summary>Plugin encountered an unhandled error during loading, initialization, or lifecycle transition.</summary>
    Failed = 5,
    /// <summary>Plugin has been disposed and its resources have been released.</summary>
    Disposed = 6
}
