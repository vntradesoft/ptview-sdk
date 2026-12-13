using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using PTView.SDK.Indicators;

namespace PTView.SDK.Metadata;

/// <summary>
/// High-level classification of extensible components registered in PTView's unified catalog.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ComponentKind
{
    /// <summary>Technical indicator implementing <see cref="IIndicator"/>.</summary>
    Indicator = 0,
    /// <summary>Trading strategy implementing <c>ITradingStrategy</c>.</summary>
    Strategy = 1,
    /// <summary>Composable entry/exit signal block implementing <c>ISignalSource</c>.</summary>
    SignalBlock = 2,
    /// <summary>Composable position sizing module implementing <c>IPositionSizingModel</c>.</summary>
    PositionSizingModel = 3,
    /// <summary>Composable risk &amp; bracket module implementing <c>IRiskBracketModel</c>.</summary>
    RiskBracketModel = 4,
    /// <summary>Composable market regime or session filter implementing <c>IRegimeFilter</c>.</summary>
    RegimeFilter = 5,
    /// <summary>Signal webhook payload formatter implementing <c>IWebhookPayloadFormatter</c>.</summary>
    WebhookFormatter = 6
}

/// <summary>
/// Semantic role of an indicator output plot for automated Strategy Rule Builder, Screener, Alerts, and AI Copilot reasoning.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum PlotSemanticRole
{
    /// <summary>Primary indicator output line.</summary>
    Primary = 0,
    /// <summary>Signal or trigger line (e.g., MACD Signal, Stochastic %D).</summary>
    Signal = 1,
    /// <summary>Oscillator histogram bars.</summary>
    Histogram = 2,
    /// <summary>Upper envelope or channel band.</summary>
    UpperBand = 3,
    /// <summary>Middle basis or center band.</summary>
    MiddleBand = 4,
    /// <summary>Lower envelope or channel band.</summary>
    LowerBand = 5,
    /// <summary>Trailing or structural stop level (e.g., Parabolic SAR, SuperTrend).</summary>
    StopLevel = 6,
    /// <summary>Discrete directional trend state (e.g., +1 bullish, -1 bearish).</summary>
    DirectionState = 7,
    /// <summary>Volatility measurement (e.g., ATR, Bollinger BandWidth).</summary>
    VolatilityValue = 8,
    /// <summary>Volume or volume-derived flow measurement.</summary>
    VolumeValue = 9,
    /// <summary>Reference baseline value.</summary>
    Baseline = 10,
    /// <summary>Secondary or auxiliary calculation output.</summary>
    Auxiliary = 11
}

/// <summary>
/// Numerical scale domain of an indicator output plot so UI/AI only allows valid cross-comparisons (e.g., PriceOverlay vs. Close, Bounded_0_100 vs. 30/70).
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum PlotValueScale
{
    /// <summary>Values share the instrument's price axis.</summary>
    PriceOverlay = 0,
    /// <summary>Bounded oscillator between 0 and 100 (e.g., RSI, Stochastic).</summary>
    Bounded_0_100 = 1,
    /// <summary>Bounded oscillator between -100 and +100 (e.g., CMO).</summary>
    Bounded_Neg100_100 = 2,
    /// <summary>Bounded oscillator between -100 and 0 (e.g., Williams %R).</summary>
    Bounded_Neg100_0 = 3,
    /// <summary>Unbounded oscillator centered around zero (e.g., MACD, AO).</summary>
    ZeroCenteredOscillator = 4,
    /// <summary>Non-negative volume scale.</summary>
    Volume = 5,
    /// <summary>Positive price-delta or volatility distance (e.g., ATR).</summary>
    PriceDeltaOrAtr = 6,
    /// <summary>Percentage or ratio scale.</summary>
    PercentRatio = 7,
    /// <summary>Discrete enumerated state values (e.g., -1, 0, +1).</summary>
    DiscreteState = 8,
    /// <summary>General unbounded numeric scale.</summary>
    Unbounded = 9
}

/// <summary>
/// Declares historical repaint / lookahead characteristics of an indicator or strategy component.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum IndicatorRepaintPolicy
{
    /// <summary>Closed-bar values never change once a candle closes (safe for deterministic backtesting).</summary>
    NonRepaintingClosedBar = 0,

    /// <summary>Updates dynamically intrabar on live ticks, locking permanently on bar close.</summary>
    IntrabarDynamicUntilClose = 1,

    /// <summary>Writes confirmed pivots to <c>CurrentIndex - ConfirmationLagBars</c> (e.g., 5-bar Fractals confirmed 2 bars later).</summary>
    ConfirmedLaggingPivot = 2,

    /// <summary>Recalculates historical bars retroactively (triggers a lookahead bias warning in Strategy Lab).</summary>
    RepaintsHistoryWarning = 3
}

/// <summary>
/// Formula archetype for computing the required warmup bar count before indicator outputs converge.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum IndicatorWarmupKind
{
    /// <summary>Constant fixed number of warmup bars regardless of parameter values.</summary>
    FixedBars = 0,
    /// <summary>Linear warmup equal to maximum lookback period plus <see cref="IndicatorWarmupPolicy.ExtraBars"/>.</summary>
    MaxPeriodLinear = 1,
    /// <summary>Recursive smoothing convergence (typically 3x max period + 50 bars for EMA/RMA).</summary>
    EmaConvergence3xPlus50 = 2,
    /// <summary>Custom linear formula <c>(maxPeriod * Multiplier) + ExtraBars</c>.</summary>
    CustomFactor = 3
}

/// <summary>
/// Deterministic warmup bar calculation policy driven by <see cref="ParameterDescriptor.AffectsWarmup"/> parameters.
/// </summary>
/// <param name="Kind">Warmup calculation archetype.</param>
/// <param name="MinBars">Minimum warmup bar count floor.</param>
/// <param name="Multiplier">Multiplier applied to maximum lookback period when using <see cref="IndicatorWarmupKind.CustomFactor"/>.</param>
/// <param name="ExtraBars">Additional buffer bars added to the computed lookback.</param>
/// <param name="ConfirmationLagBars">Extra bars required for lagging pivot confirmation.</param>
/// <param name="MaxCapBars">Upper bound cap on required warmup bars.</param>
public sealed record IndicatorWarmupPolicy(
    IndicatorWarmupKind Kind = IndicatorWarmupKind.MaxPeriodLinear,
    int MinBars = 20,
    int Multiplier = 1,
    int ExtraBars = 5,
    int ConfirmationLagBars = 0,
    int MaxCapBars = 1_500)
{
    /// <summary>Creates a fixed warmup policy requiring a constant number of bars.</summary>
    public static IndicatorWarmupPolicy Fixed(int bars, int confirmationLagBars = 0) =>
        new(IndicatorWarmupKind.FixedBars, MinBars: Math.Max(1, bars), Multiplier: 1, ExtraBars: 0, ConfirmationLagBars: confirmationLagBars);

    /// <summary>Creates a linear window warmup policy (e.g., SMA, Donchian, Bollinger Bands).</summary>
    public static IndicatorWarmupPolicy LinearWindow(int minBars = 20, int extraBars = 2) =>
        new(IndicatorWarmupKind.MaxPeriodLinear, MinBars: minBars, Multiplier: 1, ExtraBars: extraBars);

    /// <summary>Creates a recursive smoothing convergence warmup policy (e.g., EMA, RSI, ATR, MACD).</summary>
    public static IndicatorWarmupPolicy RecursiveSmoothing(int minBars = 100) =>
        new(IndicatorWarmupKind.EmaConvergence3xPlus50, MinBars: minBars, Multiplier: 3, ExtraBars: 50);

    /// <summary>Computes the required warmup bar count for the given parameter schema and runtime values.</summary>
    public int ComputeRequiredBars(ParameterSchema schema, ParameterValueBag? values = null)
    {
        if (Kind == IndicatorWarmupKind.FixedBars)
            return Math.Clamp(MinBars + ConfirmationLagBars, 1, MaxCapBars);

        var effective = schema.NormalizeAndValidate(values, out _);
        int maxLookback = 14;
        bool foundAny = false;

        for (int i = 0; i < schema.Parameters.Count; i++)
        {
            var desc = schema.Parameters[i];
            if (!desc.AffectsWarmup || desc.Kind != ParameterValueKind.Int)
                continue;

            int val = effective.GetInt(desc.Key, 0);
            if (val > 0)
            {
                if (!foundAny || val > maxLookback)
                {
                    maxLookback = val;
                    foundAny = true;
                }
            }
        }

        if (!foundAny)
            return Math.Clamp(MinBars + ConfirmationLagBars, 1, MaxCapBars);

        int computed = Kind switch
        {
            IndicatorWarmupKind.MaxPeriodLinear => maxLookback + ExtraBars,
            IndicatorWarmupKind.EmaConvergence3xPlus50 => maxLookback <= 26
                ? Math.Max(MinBars, 100)
                : (maxLookback * 3) + 50,
            IndicatorWarmupKind.CustomFactor => (maxLookback * Math.Max(1, Multiplier)) + ExtraBars,
            _ => maxLookback + ExtraBars
        };

        return Math.Clamp(Math.Max(MinBars, computed) + ConfirmationLagBars, 1, MaxCapBars);
    }
}

/// <summary>
/// Enriched, serializable plot descriptor carrying visual defaults, semantic role, and value scale.
/// </summary>
/// <param name="Id">Plot identifier matching its output buffer ID.</param>
/// <param name="DisplayName">Human-readable plot label.</param>
/// <param name="Style">Visual plot rendering style.</param>
/// <param name="DefaultColorHex">Default hexadecimal color string.</param>
/// <param name="LineWidth">Stroke thickness in pixels.</param>
/// <param name="Role">Semantic role of the plot.</param>
/// <param name="ValueScale">Numerical value scale domain.</param>
/// <param name="ReferenceLevels">Optional horizontal guide levels.</param>
/// <param name="LocalizationKey">Optional localization resource key.</param>
public sealed record PlotDescriptor(
    string Id,
    string DisplayName,
    PlotStyle Style,
    string DefaultColorHex,
    int LineWidth = 2,
    PlotSemanticRole Role = PlotSemanticRole.Primary,
    PlotValueScale ValueScale = PlotValueScale.Unbounded,
    IReadOnlyList<double>? ReferenceLevels = null,
    string? LocalizationKey = null);

/// <summary>
/// Enriched v2 metadata descriptor for technical indicators across Charting, Screener, Alerts, Strategy Lab, IPC Worker, and MCP/AI.
/// </summary>
/// <param name="Id">Unique indicator identifier.</param>
/// <param name="Name">Human-readable indicator name.</param>
/// <param name="ShortName">Compact legend abbreviation.</param>
/// <param name="Description">Summary of the indicator's calculation and purpose.</param>
/// <param name="Version">Semantic version string.</param>
/// <param name="Author">Author or organization name.</param>
/// <param name="Category">Catalog category.</param>
/// <param name="Aliases">Alternative lookup aliases.</param>
/// <param name="Tags">Searchable tags.</param>
/// <param name="Type">Overlay or SeparatePane placement.</param>
/// <param name="Schema">Immutable parameter schema.</param>
/// <param name="Plots">Serializable plot descriptors.</param>
/// <param name="WarmupPolicy">Deterministic warmup bar policy.</param>
/// <param name="RepaintPolicy">Declared repaint/lookahead policy.</param>
/// <param name="MinValue">Optional fixed y-axis lower bound.</param>
/// <param name="MaxValue">Optional fixed y-axis upper bound.</param>
/// <param name="GuideLevels">Optional horizontal reference levels.</param>
/// <param name="SourcePluginId">Originating plugin ID, or <c>null</c> for built-in indicators.</param>
/// <param name="LocalizationKey">Optional localization resource key.</param>
public sealed record IndicatorDescriptor(
    string Id,
    string Name,
    string ShortName,
    string Description,
    string Version,
    string Author,
    string Category,
    IReadOnlyList<string> Aliases,
    IReadOnlyList<string> Tags,
    IndicatorType Type,
    ParameterSchema Schema,
    IReadOnlyList<PlotDescriptor> Plots,
    IndicatorWarmupPolicy WarmupPolicy,
    IndicatorRepaintPolicy RepaintPolicy = IndicatorRepaintPolicy.NonRepaintingClosedBar,
    double? MinValue = null,
    double? MaxValue = null,
    IReadOnlyList<double>? GuideLevels = null,
    string? SourcePluginId = null,
    string? LocalizationKey = null);

/// <summary>
/// Execution bar/tick granularity supported or requested by a trading strategy.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum StrategyExecutionGranularity
{
    /// <summary>Evaluates strictly on finalized bar closes.</summary>
    BarCloseOnly = 0,
    /// <summary>Evaluates synthetic OHLC intrabar ticks during backtesting.</summary>
    SyntheticIntrabarTicks = 1,
    /// <summary>Replays lower-timeframe sub-candles inside each primary bar (Bar Magnifier).</summary>
    SubTimeFrameMagnifier = 2,
    /// <summary>Evaluates live real-time market ticks via <c>OnTick</c>.</summary>
    LiveTickStream = 3
}

/// <summary>
/// Directional capability of a trading strategy.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum StrategyDirectionSupport
{
    /// <summary>Supports both Long and Short positions.</summary>
    Bidirectional = 0,
    /// <summary>Opens Long positions only (spot-compatible).</summary>
    LongOnly = 1,
    /// <summary>Opens Short positions only.</summary>
    ShortOnly = 2
}

/// <summary>
/// Intended usage tier of a trading strategy for UI disclosure and live-execution safety guardrails.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum StrategyUsageTier
{
    /// <summary>User-authored, community, or third-party custom strategy plugin.</summary>
    Custom = 0,
    /// <summary>Built-in educational and SDK reference sample — intended for study, backtesting, and code reference rather than live capital.</summary>
    StudyReference = 1,
    /// <summary>Explicitly audited and production-tagged strategy.</summary>
    Production = 2
}

/// <summary>
/// Declares a dependency from a Strategy or Rule Preset onto an Indicator or Building Block component.
/// </summary>
/// <param name="ComponentId">Required component identifier or alias.</param>
/// <param name="Kind">Kind of the referenced component.</param>
/// <param name="MinVersion">Optional minimum compatible version.</param>
/// <param name="Optional">Whether the strategy can still operate if this component is unavailable.</param>
public sealed record ComponentDependency(
    string ComponentId,
    ComponentKind Kind = ComponentKind.Indicator,
    string? MinVersion = null,
    bool Optional = false);

/// <summary>
/// Operational capabilities declared by a trading strategy.
/// </summary>
/// <param name="SupportedMarketTypes">Supported market types (e.g., <c>SPOT</c>, <c>PERP</c>, <c>INVERSE</c>, <c>FUTURES</c>).</param>
/// <param name="DirectionSupport">Long/Short directional support.</param>
/// <param name="SupportedGranularities">Supported execution granularities.</param>
/// <param name="UsesMultiTimeFrame">Whether the strategy requests additional higher/lower timeframe series.</param>
/// <param name="UsesMultipleSymbols">Whether the strategy reads cross-symbol market data.</param>
/// <param name="SupportsLiveHotReload">Whether parameter updates can be hot-reloaded on a running bot.</param>
/// <param name="OrderTypesUsed">List of order types submitted by the strategy.</param>
public sealed record StrategyCapabilities(
    IReadOnlyList<string> SupportedMarketTypes,
    StrategyDirectionSupport DirectionSupport = StrategyDirectionSupport.Bidirectional,
    IReadOnlyList<StrategyExecutionGranularity>? SupportedGranularities = null,
    bool UsesMultiTimeFrame = false,
    bool UsesMultipleSymbols = false,
    bool SupportsLiveHotReload = true,
    IReadOnlyList<string>? OrderTypesUsed = null)
{
    /// <summary>Default capabilities supporting Spot/Perp/Inverse/Futures, bidirectional trading, and all granularities.</summary>
    public static StrategyCapabilities Default { get; } = new(
        SupportedMarketTypes: ["SPOT", "PERP", "INVERSE", "FUTURES"],
        DirectionSupport: StrategyDirectionSupport.Bidirectional,
        SupportedGranularities:
        [
            StrategyExecutionGranularity.BarCloseOnly,
            StrategyExecutionGranularity.SyntheticIntrabarTicks,
            StrategyExecutionGranularity.SubTimeFrameMagnifier,
            StrategyExecutionGranularity.LiveTickStream
        ],
        UsesMultiTimeFrame: false,
        UsesMultipleSymbols: false,
        SupportsLiveHotReload: true,
        OrderTypesUsed: ["Market", "StopLoss", "TakeProfit"]);
}

/// <summary>
/// Enriched v2 metadata descriptor for built-in, composable Lego, and C# plugin strategies.
/// </summary>
/// <param name="Id">Unique strategy identifier.</param>
/// <param name="Name">Human-readable strategy name.</param>
/// <param name="ShortName">Compact display abbreviation.</param>
/// <param name="Description">Summary describing the strategy's trading logic.</param>
/// <param name="Version">Semantic version string.</param>
/// <param name="Author">Author or organization name.</param>
/// <param name="Category">Catalog category (e.g., Trend Following, Mean Reversion).</param>
/// <param name="Aliases">Alternative lookup aliases.</param>
/// <param name="Tags">Searchable tags.</param>
/// <param name="Schema">Immutable parameter schema.</param>
/// <param name="Capabilities">Declared market, direction, and granularity capabilities.</param>
/// <param name="Dependencies">Declared indicator or composable block dependencies.</param>
/// <param name="StateSchemaVersion">Persistent bot state schema version.</param>
/// <param name="LookaheadSafety">Declared lookahead/repaint safety policy.</param>
/// <param name="SourcePluginId">Originating plugin ID, or <c>null</c> for built-in strategies.</param>
/// <param name="LocalizationKey">Optional localization resource key.</param>
/// <param name="UsageTier">Intended usage tier (<see cref="StrategyUsageTier.StudyReference"/> for built-in educational samples).</param>
/// <param name="UsageNotice">Optional concise disclaimer or usage note displayed in Strategy Lab and Bot Console.</param>
public sealed record StrategyDescriptor(
    string Id,
    string Name,
    string ShortName,
    string Description,
    string Version,
    string Author,
    string Category,
    IReadOnlyList<string> Aliases,
    IReadOnlyList<string> Tags,
    ParameterSchema Schema,
    StrategyCapabilities Capabilities,
    IReadOnlyList<ComponentDependency> Dependencies,
    int StateSchemaVersion = 1,
    IndicatorRepaintPolicy LookaheadSafety = IndicatorRepaintPolicy.NonRepaintingClosedBar,
    string? SourcePluginId = null,
    string? LocalizationKey = null,
    StrategyUsageTier UsageTier = StrategyUsageTier.Custom,
    string? UsageNotice = null);

/// <summary>
/// Unified, polymorphic catalog entry describing any registered component (Indicator, Strategy, Sizing/Bracket/Regime block, or Webhook Formatter).
/// </summary>
/// <param name="Id">Unique component identifier.</param>
/// <param name="Kind">Component classification.</param>
/// <param name="Name">Human-readable name.</param>
/// <param name="ShortName">Compact abbreviation.</param>
/// <param name="Description">Component description.</param>
/// <param name="Version">Semantic version string.</param>
/// <param name="Author">Author or organization name.</param>
/// <param name="Category">Catalog category.</param>
/// <param name="Aliases">Alternative lookup aliases.</param>
/// <param name="Tags">Searchable tags.</param>
/// <param name="Schema">Immutable parameter schema.</param>
/// <param name="SourcePluginId">Originating plugin ID, or <c>null</c> for built-in components.</param>
/// <param name="IsBuiltIn">Whether this component ships built into PTView.</param>
/// <param name="IsQuarantined">Whether this component's plugin is currently quarantined.</param>
/// <param name="IndicatorDetails">Populated when <paramref name="Kind"/> is <see cref="ComponentKind.Indicator"/>.</param>
/// <param name="StrategyDetails">Populated when <paramref name="Kind"/> is <see cref="ComponentKind.Strategy"/>.</param>
public sealed record ComponentDescriptor(
    string Id,
    ComponentKind Kind,
    string Name,
    string ShortName,
    string Description,
    string Version,
    string Author,
    string Category,
    IReadOnlyList<string> Aliases,
    IReadOnlyList<string> Tags,
    ParameterSchema Schema,
    string? SourcePluginId = null,
    bool IsBuiltIn = true,
    bool IsQuarantined = false,
    IndicatorDescriptor? IndicatorDetails = null,
    StrategyDescriptor? StrategyDetails = null)
{
    /// <summary>Creates a <see cref="ComponentDescriptor"/> wrapping an <see cref="IndicatorDescriptor"/>.</summary>
    public static ComponentDescriptor FromIndicator(IndicatorDescriptor ind, bool isBuiltIn = true, bool isQuarantined = false) =>
        new(
            Id: ind.Id,
            Kind: ComponentKind.Indicator,
            Name: ind.Name,
            ShortName: ind.ShortName,
            Description: ind.Description,
            Version: ind.Version,
            Author: ind.Author,
            Category: ind.Category,
            Aliases: ind.Aliases,
            Tags: ind.Tags,
            Schema: ind.Schema,
            SourcePluginId: ind.SourcePluginId,
            IsBuiltIn: isBuiltIn,
            IsQuarantined: isQuarantined,
            IndicatorDetails: ind);

    /// <summary>Creates a <see cref="ComponentDescriptor"/> wrapping a <see cref="StrategyDescriptor"/>.</summary>
    public static ComponentDescriptor FromStrategy(StrategyDescriptor strat, bool isBuiltIn = true, bool isQuarantined = false) =>
        new(
            Id: strat.Id,
            Kind: ComponentKind.Strategy,
            Name: strat.Name,
            ShortName: strat.ShortName,
            Description: strat.Description,
            Version: strat.Version,
            Author: strat.Author,
            Category: strat.Category,
            Aliases: strat.Aliases,
            Tags: strat.Tags,
            Schema: strat.Schema,
            SourcePluginId: strat.SourcePluginId,
            IsBuiltIn: isBuiltIn,
            IsQuarantined: isQuarantined,
            StrategyDetails: strat);
}

/// <summary>
/// Computes deterministic SHA-256 configuration fingerprints so Backtest, Live Paper, and Live Execution runs
/// can be verified for exact version and parameter equivalence in <c>RealityDriftReport</c>.
/// </summary>
public static class ComponentSnapshotHasher
{
    /// <summary>Computes a compact 16-character hexadecimal SHA-256 fingerprint for a strategy configuration snapshot.</summary>
    public static string ComputeStrategySnapshotHash(
        string strategyId,
        string strategyVersion,
        ParameterValueBag parameters,
        StrategyExecutionGranularity granularity,
        string timeFrameCode,
        string realismProfileKey = "default",
        IReadOnlyDictionary<string, string>? dependencyVersions = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(strategyId);

        var sb = new StringBuilder(256);
        sb.Append("STRAT=").Append(strategyId.Trim().ToUpperInvariant());
        sb.Append("|VER=").Append(string.IsNullOrWhiteSpace(strategyVersion) ? "1.0.0" : strategyVersion.Trim());
        sb.Append("|TF=").Append((timeFrameCode ?? string.Empty).Trim().ToUpperInvariant());
        sb.Append("|GRAN=").Append(granularity);
        sb.Append("|REALISM=").Append((realismProfileKey ?? "default").Trim().ToUpperInvariant());
        sb.Append("|PARAMS=").Append((parameters ?? ParameterValueBag.Empty).ToCanonicalString());

        if (dependencyVersions is { Count: > 0 })
        {
            sb.Append("|DEPS=");
            int idx = 0;
            foreach (var kv in dependencyVersions.OrderBy(k => k.Key, StringComparer.OrdinalIgnoreCase))
            {
                if (idx++ > 0) sb.Append(',');
                sb.Append(kv.Key.Trim().ToUpperInvariant()).Append('@').Append(kv.Value.Trim());
            }
        }

        byte[] bytes = Encoding.UTF8.GetBytes(sb.ToString());
        byte[] digest = SHA256.HashData(bytes);
        return Convert.ToHexString(digest)[..16]; // Compact 64-bit hex prefix (16 hex chars)
    }
}
