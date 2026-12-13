using PTView.SDK.Indicators;
using PTView.SDK.Strategies;

namespace PTView.SDK.Plugins;

/// <summary>
/// Host context provided to a plugin during initialization.
/// Allows registration of Indicators, Trading Strategies, Composable Lego Strategy Blocks, and Webhook Formatters
/// without leaking internal platform runtime types.
/// </summary>
public interface IPluginContext
{
    /// <summary>
    /// Current SDK version of the hosting platform.
    /// </summary>
    Version SdkVersion { get; }

    /// <summary>
    /// Registers a technical indicator factory into the host runtime.
    /// </summary>
    void RegisterIndicator<TIndicator>() where TIndicator : class, IIndicator, new();

    /// <summary>
    /// Registers an indicator with an explicit factory delegate.
    /// </summary>
    void RegisterIndicator(IndicatorMetadata metadata, Func<IIndicator> factory);

    /// <summary>
    /// Registers a trading strategy factory into the host runtime.
    /// </summary>
    void RegisterStrategy<TStrategy>() where TStrategy : class, ITradingStrategy, new()
    {
        using var sample = new TStrategy();
        RegisterStrategy(sample.Metadata, static () => new TStrategy());
    }

    /// <summary>
    /// Registers a trading strategy with an explicit factory delegate.
    /// </summary>
    void RegisterStrategy(StrategyMetadata metadata, Func<ITradingStrategy> factory) { }

    /// <summary>
    /// Registers a pluggable entry/exit signal block for Composable Strategies.
    /// </summary>
    void RegisterSignalSource(ISignalSource signalSource) { }

    /// <summary>
    /// Registers a pluggable position sizing module for Composable Strategies.
    /// </summary>
    void RegisterSizingModel(IPositionSizingModel model) { }

    /// <summary>
    /// Registers a pluggable risk &amp; bracket module for Composable Strategies.
    /// </summary>
    void RegisterBracketModel(IRiskBracketModel model) { }

    /// <summary>
    /// Registers a pluggable market regime / session filter module for Composable Strategies.
    /// </summary>
    void RegisterRegimeFilter(IRegimeFilter filter) { }

    /// <summary>
    /// Registers a pluggable Signal Webhook payload formatter.
    /// </summary>
    void RegisterWebhookFormatter(IWebhookPayloadFormatter formatter) { }

    /// <summary>
    /// Logs an informational message from the plugin.
    /// </summary>
    void LogInfo(string message);

    /// <summary>
    /// Logs an error message from the plugin.
    /// </summary>
    void LogError(string message, Exception? exception = null);
}

/// <summary>
/// Root entry-point interface that every PTView plugin DLL must implement.
/// </summary>
public interface IPTViewPlugin : IDisposable
{
    /// <summary>
    /// Plugin manifest loaded from plugin metadata.
    /// </summary>
    PluginMetadata Metadata { get; }

    /// <summary>
    /// Invoked once when the plugin is loaded into the host environment.
    /// </summary>
    Task InitializeAsync(IPluginContext context, CancellationToken ct = default);

    /// <summary>
    /// Invoked when the plugin is enabled by the user or workspace.
    /// </summary>
    Task StartAsync(CancellationToken ct = default);

    /// <summary>
    /// Invoked when the plugin is disabled or prior to unloading.
    /// </summary>
    Task StopAsync(CancellationToken ct = default);
}
