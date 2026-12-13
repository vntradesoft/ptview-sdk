using PTView.SDK.Plugins;

namespace SampleRsiTrendStrategy;

/// <summary>
/// Standalone external PTView plugin entry point registering <see cref="RsiTrendPullbackStrategy"/>.
/// </summary>
public sealed class RsiTrendPullbackPlugin : IPTViewPlugin
{
    public PluginMetadata Metadata { get; } = new(
        Id: "example.quant.rsi_trend_pullback",
        Name: "RSI Trend Pullback (External Sample)",
        Version: new Version(1, 0, 0),
        Description: "External SDK v3 strategy plugin combining Dual EMA trend alignment, RSI pullback entries, optional HTF filter, and ATR dynamic brackets.",
        Author: "PTView SDK Samples",
        IsBuiltIn: false);

    public Task InitializeAsync(IPluginContext context, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.RegisterStrategy<RsiTrendPullbackStrategy>();
        context.LogInfo("SampleRsiTrendStrategy plugin initialized and registered.");
        return Task.CompletedTask;
    }

    public Task StartAsync(CancellationToken ct = default) => Task.CompletedTask;

    public Task StopAsync(CancellationToken ct = default) => Task.CompletedTask;

    public void Dispose()
    {
    }
}
