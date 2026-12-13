using PTView.SDK.Indicators;
using PTView.SDK.Metadata;
using PTView.SDK.Models;

namespace PTView.SDK.Strategies;

/// <summary>
/// Direction of a strategy entry or order signal.
/// </summary>
public enum StrategySignalSide
{
    /// <summary>Long position entry (buy).</summary>
    Long = 0,

    /// <summary>Short position entry (sell).</summary>
    Short = 1
}

/// <summary>
/// Execution environment in which the strategy is currently running.
/// </summary>
public enum StrategyExecutionMode
{
    /// <summary>Historical simulation inside Strategy Lab.</summary>
    Backtest = 0,
    /// <summary>Real-time simulated execution on live market feeds without real capital.</summary>
    LivePaper = 1,
    /// <summary>Live execution connected to an exchange Testnet or Demo environment.</summary>
    ExchangeTestnet = 2,
    /// <summary>Live execution connected to a production exchange Mainnet account.</summary>
    ExchangeMainnet = 3
}

/// <summary>
/// Severity level for strategy log entries and user alerts.
/// </summary>
public enum StrategyLogLevel
{
    /// <summary>Verbose diagnostic log entry (guarded by <see cref="IStrategyNotifyApi.IsDebugEnabled"/>).</summary>
    Debug = 0,
    /// <summary>Standard informational log entry.</summary>
    Info = 1,
    /// <summary>Non-fatal warning or notable risk condition.</summary>
    Warning = 2,
    /// <summary>Error or execution failure requiring attention.</summary>
    Error = 3
}

/// <summary>
/// Immutable metadata describing an <see cref="ITradingStrategy"/> plugin, built-in strategy, or Composable strategy.
/// </summary>
public sealed class StrategyMetadata
{
    /// <summary>Unique strategy identifier.</summary>
    public string Id { get; }
    /// <summary>Human-readable display name.</summary>
    public string Name { get; }
    /// <summary>Compact legend and dropdown abbreviation.</summary>
    public string ShortName { get; }
    /// <summary>Summary describing the strategy's logic and intended market conditions.</summary>
    public string Description { get; }
    /// <summary>Semantic version string of the strategy.</summary>
    public string Version { get; }
    /// <summary>Author or organization name.</summary>
    public string Author { get; }
    /// <summary>Catalog category (e.g., Trend Following, Mean Reversion, Breakout).</summary>
    public string Category { get; init; } = "Trend Following";
    /// <summary>Alternative lookup aliases.</summary>
    public IReadOnlyList<string> Aliases { get; init; } = [];
    /// <summary>Searchable classification tags.</summary>
    public IReadOnlyList<string> Tags { get; init; } = [];
    /// <summary>Legacy indicator parameter projection kept for backward compatibility.</summary>
    public IReadOnlyList<IndicatorParameter> Parameters { get; }
    /// <summary>Versioned immutable parameter schema driving auto-generated UI and optimization bounds.</summary>
    public ParameterSchema Schema { get; }
    /// <summary>Declared market types, directional support, and execution granularities.</summary>
    public StrategyCapabilities Capabilities { get; init; } = StrategyCapabilities.Default;
    /// <summary>Declared indicator or composable block dependencies.</summary>
    public IReadOnlyList<ComponentDependency> Dependencies { get; init; } = [];
    /// <summary>Persistent state schema version for 24/7 bot restarts.</summary>
    public int StateSchemaVersion { get; init; } = 1;
    /// <summary>Declared repaint and lookahead safety policy.</summary>
    public IndicatorRepaintPolicy LookaheadSafety { get; init; } = IndicatorRepaintPolicy.NonRepaintingClosedBar;
    /// <summary>Optional localization resource key.</summary>
    public string? LocalizationKey { get; init; }
    /// <summary>Intended usage tier for UI disclosures and live-execution safety guardrails.</summary>
    public StrategyUsageTier UsageTier { get; init; } = StrategyUsageTier.Custom;
    /// <summary>Optional concise usage notice or study disclaimer shown in Strategy Lab and Bot Console.</summary>
    public string? UsageNotice { get; init; }

    /// <summary>Initializes a new <see cref="StrategyMetadata"/> instance from legacy <see cref="IndicatorParameter"/> definitions.</summary>
    public StrategyMetadata(
        string id,
        string name,
        string shortName,
        string description,
        IReadOnlyList<IndicatorParameter>? parameters = null,
        string version = "1.0.0",
        string author = "PTView")
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("Strategy ID cannot be empty.", nameof(id));
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Strategy name cannot be empty.", nameof(name));

        Id = id;
        Name = name;
        ShortName = string.IsNullOrWhiteSpace(shortName) ? name : shortName;
        Description = description ?? string.Empty;
        Parameters = parameters?.Select(p => p.Clone()).ToList().AsReadOnly() ?? [];
        Schema = ParameterSchema.FromLegacyParameters(Parameters);
        Version = version;
        Author = author;
    }

    /// <summary>Initializes a new <see cref="StrategyMetadata"/> instance from a versioned <see cref="ParameterSchema"/>.</summary>
    public StrategyMetadata(
        string id,
        string name,
        string shortName,
        string description,
        ParameterSchema schema,
        string version = "1.0.0",
        string author = "PTView")
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("Strategy ID cannot be empty.", nameof(id));
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Strategy name cannot be empty.", nameof(name));

        ArgumentNullException.ThrowIfNull(schema);

        Id = id;
        Name = name;
        ShortName = string.IsNullOrWhiteSpace(shortName) ? name : shortName;
        Description = description ?? string.Empty;
        Schema = schema;
        Parameters = schema.ToLegacyParameters().AsReadOnly();
        Version = version;
        Author = author;
    }

    /// <summary>Projects this metadata into a serializable <see cref="StrategyDescriptor"/> for the platform catalog.</summary>
    public StrategyDescriptor ToDescriptor(string? sourcePluginId = null) =>
        new(
            Id: Id,
            Name: Name,
            ShortName: ShortName,
            Description: Description,
            Version: Version,
            Author: Author,
            Category: Category,
            Aliases: Aliases,
            Tags: Tags,
            Schema: Schema,
            Capabilities: Capabilities,
            Dependencies: Dependencies,
            StateSchemaVersion: StateSchemaVersion,
            LookaheadSafety: LookaheadSafety,
            SourcePluginId: sourcePluginId,
            LocalizationKey: LocalizationKey,
            UsageTier: UsageTier,
            UsageNotice: UsageNotice);
}

/// <summary>
/// Unified order submission request supporting Market, Limit, StopMarket, StopLimit,
/// partial take-profit ladders, auto-breakeven, trailing stops, and client order tags.
/// </summary>
/// <param name="Side">Order direction (Long/Buy or Short/Sell).</param>
/// <param name="Type">Order execution type (Market, Limit, StopMarket, StopLimit).</param>
/// <param name="Quantity">Explicit base-asset quantity; when <c>null</c>, quantity is computed from <paramref name="RiskPercent"/>.</param>
/// <param name="RiskPercent">Percentage of account equity risked to stop-loss (ignored when <paramref name="Quantity"/> is specified).</param>
/// <param name="LimitPrice">Limit price for Limit and StopLimit orders.</param>
/// <param name="StopTriggerPrice">Stop trigger price for StopMarket and StopLimit orders.</param>
/// <param name="StopLossPrice">Optional protective stop-loss price attached to the resulting position.</param>
/// <param name="TakeProfitPrice">Optional final take-profit price attached to the resulting position.</param>
/// <param name="TargetSteps">Optional multi-step partial take-profit ladder.</param>
/// <param name="AutoBreakevenAtR">Optional R-multiple profit threshold at which stop-loss automatically moves to breakeven.</param>
/// <param name="TrailingStopBps">Optional trailing stop distance in basis points.</param>
/// <param name="TimeInForce">Order time-in-force policy (GTC, IOC, FOK, PostOnly).</param>
/// <param name="ReduceOnly">When <c>true</c>, the order can only reduce an existing open position.</param>
/// <param name="ClientOrderTag">Optional custom tag for grouping and cancelling orders via <see cref="IStrategyOrderApi.CancelOrdersByTag"/>.</param>
/// <param name="SetupTag">Optional setup label recorded in trade journal and analytics.</param>
/// <param name="Comment">Optional free-form order comment.</param>
public readonly record struct StrategyOrderRequest(
    StrategySignalSide Side,
    StrategyOrderType Type = StrategyOrderType.Market,
    decimal? Quantity = null,
    double? RiskPercent = 1.0,
    decimal? LimitPrice = null,
    decimal? StopTriggerPrice = null,
    decimal? StopLossPrice = null,
    decimal? TakeProfitPrice = null,
    IReadOnlyList<StrategyTargetStep>? TargetSteps = null,
    decimal? AutoBreakevenAtR = null,
    decimal? TrailingStopBps = null,
    StrategyTimeInForce TimeInForce = StrategyTimeInForce.GoodTilCanceled,
    bool ReduceOnly = false,
    string? ClientOrderTag = null,
    string? SetupTag = null,
    string? Comment = null);

/// <summary>
/// Read-only bar and indicator series view passed to <see cref="ITradingStrategy.OnBar"/> without future lookahead.
/// </summary>
public readonly struct StrategyBarInput
{
    private readonly IReadOnlyList<Candle> _candles;
    private readonly Func<string, int, double?>? _indicatorLookup;

    /// <summary>Zero-based index of the current finalized bar.</summary>
    public int CurrentIndex { get; }
    /// <summary>Current finalized candle at <see cref="CurrentIndex"/>.</summary>
    public Candle CurrentBar => _candles[CurrentIndex];
    /// <summary>Total number of non-future bars accessible so far (<c>CurrentIndex + 1</c>).</summary>
    public int AvailableBars => CurrentIndex + 1;

    /// <summary>Initializes a new zero-lookahead <see cref="StrategyBarInput"/> at the specified bar index.</summary>
    public StrategyBarInput(
        IReadOnlyList<Candle> candles,
        int currentIndex,
        Func<string, int, double?>? indicatorLookup = null)
    {
        ArgumentNullException.ThrowIfNull(candles);
        if (currentIndex < 0 || currentIndex >= candles.Count)
            throw new ArgumentOutOfRangeException(nameof(currentIndex));

        _candles = candles;
        CurrentIndex = currentIndex;
        _indicatorLookup = indicatorLookup;
    }

    /// <summary>Returns the historical candle <paramref name="barsAgo"/> bars before <see cref="CurrentIndex"/> (negative values throw).</summary>
    public Candle GetCandle(int barsAgo = 0)
    {
        if (barsAgo < 0)
            throw new ArgumentOutOfRangeException(nameof(barsAgo), "Negative barsAgo (future lookahead) is prohibited.");

        int idx = CurrentIndex - barsAgo;
        if (idx < 0)
            throw new ArgumentOutOfRangeException(nameof(barsAgo), "Requested bar index precedes available history.");

        return _candles[idx];
    }

    /// <summary>Returns the open price <paramref name="barsAgo"/> bars ago.</summary>
    public decimal Open(int barsAgo = 0) => GetCandle(barsAgo).Open;
    /// <summary>Returns the high price <paramref name="barsAgo"/> bars ago.</summary>
    public decimal High(int barsAgo = 0) => GetCandle(barsAgo).High;
    /// <summary>Returns the low price <paramref name="barsAgo"/> bars ago.</summary>
    public decimal Low(int barsAgo = 0) => GetCandle(barsAgo).Low;
    /// <summary>Returns the close price <paramref name="barsAgo"/> bars ago.</summary>
    public decimal Close(int barsAgo = 0) => GetCandle(barsAgo).Close;
    /// <summary>Returns the volume <paramref name="barsAgo"/> bars ago.</summary>
    public decimal Volume(int barsAgo = 0) => GetCandle(barsAgo).Volume;
    /// <summary>Returns the UTC open timestamp <paramref name="barsAgo"/> bars ago.</summary>
    public DateTimeOffset OpenTime(int barsAgo = 0) => DateTimeOffset.FromUnixTimeMilliseconds(GetCandle(barsAgo).OpenTimeMs);

    /// <summary>Computes the highest high across <paramref name="length"/> bars starting at <paramref name="startBarsAgo"/>.</summary>
    public decimal HighestHigh(int length, int startBarsAgo = 0)
    {
        if (length <= 0) throw new ArgumentOutOfRangeException(nameof(length));
        if (startBarsAgo < 0) throw new ArgumentOutOfRangeException(nameof(startBarsAgo));

        decimal max = decimal.MinValue;
        int end = Math.Min(AvailableBars - 1, startBarsAgo + length - 1);
        for (int b = startBarsAgo; b <= end; b++)
        {
            decimal h = GetCandle(b).High;
            if (h > max) max = h;
        }

        return max == decimal.MinValue ? CurrentBar.High : max;
    }

    /// <summary>Computes the lowest low across <paramref name="length"/> bars starting at <paramref name="startBarsAgo"/>.</summary>
    public decimal LowestLow(int length, int startBarsAgo = 0)
    {
        if (length <= 0) throw new ArgumentOutOfRangeException(nameof(length));
        if (startBarsAgo < 0) throw new ArgumentOutOfRangeException(nameof(startBarsAgo));

        decimal min = decimal.MaxValue;
        int end = Math.Min(AvailableBars - 1, startBarsAgo + length - 1);
        for (int b = startBarsAgo; b <= end; b++)
        {
            decimal l = GetCandle(b).Low;
            if (l < min) min = l;
        }

        return min == decimal.MaxValue ? CurrentBar.Low : min;
    }

    /// <summary>Attempts to read a pre-registered indicator plot value <paramref name="barsAgo"/> bars ago.</summary>
    public bool TryGetIndicatorValue(string plotKey, int barsAgo, out double value)
    {
        value = double.NaN;
        if (barsAgo < 0 || string.IsNullOrWhiteSpace(plotKey) || _indicatorLookup is null)
            return false;

        int targetIndex = CurrentIndex - barsAgo;
        if (targetIndex < 0)
            return false;

        if (_indicatorLookup(plotKey, targetIndex) is { } v && double.IsFinite(v))
        {
            value = v;
            return true;
        }

        return false;
    }
}

/// <summary>
/// Clean-slate public SDK contract for deterministic bar-by-bar, intrabar tick, and 24/7 live trading strategies.
/// Zero external dependencies; identical code runs seamlessly across Backtest, Live Paper, Signal Webhook, Testnet, and Mainnet.
/// </summary>
public interface ITradingStrategy : IDisposable
{
    /// <summary>Gets the strategy identification, capabilities, and parameter schema.</summary>
    StrategyMetadata Metadata { get; }

    /// <summary>Initializes the strategy with the unified <see cref="IStrategyContext"/> before warmup starts.</summary>
    void Initialize(IStrategyContext context);

    /// <summary>Optional hook invoked once after indicator warmup finishes and live/backtest trading begins.</summary>
    void OnWarmupCompleted() { }

    /// <summary>Resets internal strategy state between backtest or optimization passes.</summary>
    void Reset();

    /// <summary>Evaluates each finalized primary bar.</summary>
    void OnBar(in StrategyBarInput input);

    /// <summary>Optional intrabar or live market tick callback.</summary>
    void OnTick(in StrategyTickInput tick) { }

    /// <summary>Optional callback invoked when an order is created, filled, modified, cancelled, or rejected.</summary>
    void OnOrderEvent(in StrategyOrderEvent orderEvent) { }

    /// <summary>Optional callback invoked when a position opens, scales, hits partial TP/SL, updates, or closes.</summary>
    void OnPositionEvent(in StrategyPositionEvent positionEvent) { }

    /// <summary>Optional callback invoked when an exchange account or asset balance changes (push or reconciled poll).</summary>
    void OnAccountEvent(in StrategyAccountEvent accountEvent) { }

    /// <summary>Optional callback invoked when an individual user trade / fill executes.</summary>
    void OnTradeEvent(in StrategyUserTradeEvent tradeEvent) { }

    /// <summary>Optional callback invoked when private user-data WebSocket connectivity changes for an exchange.</summary>
    void OnUserDataConnectionChanged(in StrategyUserDataConnectionEvent connectionEvent) { }

    /// <summary>Optional callback invoked when a perpetual/inverse funding payment occurs.</summary>
    void OnFundingEvent(in StrategyFundingEvent fundingEvent) { }

    /// <summary>Optional periodic timer callback (e.g., session rebalance or stale-order timeout).</summary>
    void OnTimer(DateTimeOffset utcNow) { }

    /// <summary>Optional hot-reload callback when parameters are updated on a running bot.</summary>
    void OnParametersUpdated(ParameterValueBag updatedParameters) { }

    /// <summary>Optional graceful shutdown hook invoked when a backtest finishes or a live bot stops.</summary>
    void OnStop(string reason) { }
}
