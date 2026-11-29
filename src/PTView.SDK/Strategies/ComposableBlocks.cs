using PTView.SDK.Metadata;
using PTView.SDK.Models;

namespace PTView.SDK.Strategies;

/// <summary>
/// Signal verdict emitted by a modular <see cref="ISignalSource"/> block in a Composable Lego Strategy.
/// </summary>
/// <param name="EntrySide">Proposed entry direction, or <c>null</c> when no entry signal is triggered.</param>
/// <param name="ShouldExitLong">Whether an existing Long position should be exited.</param>
/// <param name="ShouldExitShort">Whether an existing Short position should be exited.</param>
/// <param name="Confidence">Optional signal confidence score (typically 0.0 to 1.0).</param>
/// <param name="ReasonTag">Optional short tag describing the setup or trigger reason.</param>
public readonly record struct SignalEvaluationResult(
    StrategySignalSide? EntrySide,
    bool ShouldExitLong = false,
    bool ShouldExitShort = false,
    double Confidence = 1.0,
    string? ReasonTag = null)
{
    /// <summary>Neutral signal result indicating neither entry nor exit action.</summary>
    public static SignalEvaluationResult None => new(null);
}

/// <summary>
/// Pluggable Entry/Exit Signal Block usable inside <c>ComposableStrategy</c> and Visual Rule Builder.
/// </summary>
public interface ISignalSource
{
    /// <summary>Catalog descriptor defining this signal block's identity and parameter schema.</summary>
    ComponentDescriptor Descriptor { get; }

    /// <summary>Initializes the signal block with strategy context and resolved parameters before warmup.</summary>
    void Initialize(IStrategyContext context, ParameterValueBag parameters);

    /// <summary>Evaluates the current finalized bar and emits an entry/exit signal verdict.</summary>
    SignalEvaluationResult Evaluate(in StrategyBarInput input);
}

/// <summary>
/// Input snapshot for computing position size according to risk, Kelly fraction, or volatility targeting.
/// </summary>
/// <param name="AccountEquity">Current total account equity in quote currency.</param>
/// <param name="AvailableCash">Unencumbered cash/margin available for new positions.</param>
/// <param name="EntryPrice">Expected execution entry price.</param>
/// <param name="StopLossPrice">Optional protective stop-loss price used for risk-per-trade sizing.</param>
/// <param name="Leverage">Effective leverage multiplier.</param>
/// <param name="HistoricalWinRate">Optional rolling win rate (0.0 to 1.0) for Kelly-based sizing.</param>
/// <param name="HistoricalPayoffRatio">Optional average win / average loss ratio for Kelly-based sizing.</param>
/// <param name="CurrentAtr">Optional current Average True Range value for volatility targeting.</param>
public readonly record struct PositionSizingInput(
    decimal AccountEquity,
    decimal AvailableCash,
    decimal EntryPrice,
    decimal? StopLossPrice,
    decimal Leverage,
    double? HistoricalWinRate = null,
    double? HistoricalPayoffRatio = null,
    double? CurrentAtr = null);

/// <summary>
/// Pluggable Position Sizing Module (<c>FixedRiskPercent</c>, <c>HalfKelly</c>, <c>AtrVolatilityTarget</c>, or custom <c>.dll</c>).
/// </summary>
public interface IPositionSizingModel
{
    /// <summary>Catalog descriptor defining this sizing model's identity and parameter schema.</summary>
    ComponentDescriptor Descriptor { get; }

    /// <summary>Computes the base-asset order quantity for a proposed trade.</summary>
    decimal ComputeQuantity(in PositionSizingInput input, ParameterValueBag parameters);
}

/// <summary>
/// Computed protective Stop Loss, Take Profit, and multi-step target ladder for a new or active trade.
/// </summary>
/// <param name="StopLossPrice">Protective stop-loss price, or <c>null</c> for none.</param>
/// <param name="TakeProfitPrice">Final take-profit price, or <c>null</c> for none.</param>
/// <param name="TargetSteps">Optional partial take-profit ladder steps.</param>
/// <param name="AutoBreakevenAtR">Optional R-multiple profit threshold at which to move SL to breakeven.</param>
/// <param name="TrailingStopBps">Optional trailing stop distance in basis points.</param>
/// <param name="ForceExitNow">When <c>true</c>, instructs the engine to close the active position immediately (e.g., time stop).</param>
/// <param name="ExitReason">Optional reason label recorded when <paramref name="ForceExitNow"/> is <c>true</c>.</param>
public readonly record struct RiskBracketPlan(
    decimal? StopLossPrice,
    decimal? TakeProfitPrice,
    IReadOnlyList<StrategyTargetStep>? TargetSteps = null,
    decimal? AutoBreakevenAtR = null,
    decimal? TrailingStopBps = null,
    bool ForceExitNow = false,
    string? ExitReason = null);

/// <summary>
/// Pluggable Risk &amp; Bracket Module (<c>AtrStopAndMultiTp</c>, <c>StructureSwingStop</c>, <c>ChandelierTrail</c>, <c>TimeStop</c>, or custom <c>.dll</c>).
/// </summary>
public interface IRiskBracketModel
{
    /// <summary>Catalog descriptor defining this risk bracket model's identity and parameter schema.</summary>
    ComponentDescriptor Descriptor { get; }

    /// <summary>Initializes the bracket model with strategy context and resolved parameters before warmup.</summary>
    void Initialize(IStrategyContext context, ParameterValueBag parameters);

    /// <summary>Computes the initial stop-loss, take-profit, and target ladder when entering a new position.</summary>
    RiskBracketPlan ComputeInitialBracket(StrategySignalSide side, decimal entryPrice, in StrategyBarInput input, ParameterValueBag parameters);

    /// <summary>Evaluates an open position on each subsequent bar and returns an updated bracket plan, or <c>null</c> if unchanged.</summary>
    RiskBracketPlan? UpdateActiveBracket(StrategySignalSide side, decimal entryPrice, decimal? currentStopLoss, decimal? currentTakeProfit, int barsInTrade, in StrategyBarInput input, ParameterValueBag parameters);
}

/// <summary>
/// Pluggable Market Regime / Session Filter (<c>TradingSessionUtc</c>, <c>AdxTrendFilter</c>, <c>VolatilitySqueeze</c>, <c>LossStreakCooldown</c>, or custom <c>.dll</c>).
/// </summary>
public interface IRegimeFilter
{
    /// <summary>Catalog descriptor defining this filter's identity and parameter schema.</summary>
    ComponentDescriptor Descriptor { get; }

    /// <summary>Initializes the regime filter with strategy context and resolved parameters before warmup.</summary>
    void Initialize(IStrategyContext context, ParameterValueBag parameters);

    /// <summary>Returns <c>true</c> if the proposed entry is permitted under current market/session conditions; otherwise sets <paramref name="blockReason"/>.</summary>
    bool AllowEntry(StrategySignalSide proposedSide, in StrategyBarInput input, ParameterValueBag parameters, out string? blockReason);
}

/// <summary>
/// Normalized execution signal payload passed to <see cref="IWebhookPayloadFormatter"/> when dispatching Signal Webhooks.
/// </summary>
/// <param name="SignalId">Unique signal correlation identifier.</param>
/// <param name="TimestampUtcMs">Signal creation timestamp in UTC Unix milliseconds.</param>
/// <param name="BotId">Unique identifier of the running bot instance.</param>
/// <param name="StrategyId">Identifier of the originating strategy.</param>
/// <param name="Exchange">Target exchange name (e.g., Binance, OKX, Bybit).</param>
/// <param name="MarketType">Target market type (e.g., SPOT, PERP).</param>
/// <param name="Symbol">Trading pair symbol.</param>
/// <param name="TimeFrame">Primary strategy timeframe code.</param>
/// <param name="Action">Signal action verb (e.g., <c>ENTER_LONG</c>, <c>EXIT_LONG</c>).</param>
/// <param name="Side">Order direction.</param>
/// <param name="ReferencePrice">Market reference price at signal generation time.</param>
/// <param name="Quantity">Optional computed order quantity.</param>
/// <param name="StopLossPrice">Optional protective stop-loss price.</param>
/// <param name="TakeProfitPrice">Optional take-profit price.</param>
/// <param name="SignalTokenPlaceholder">Placeholder replaced at dispatch time with the vault-stored webhook token.</param>
/// <param name="Comment">Optional free-form strategy comment or setup tag.</param>
public readonly record struct WebhookSignalEnvelope(
    string SignalId,
    long TimestampUtcMs,
    string BotId,
    string StrategyId,
    string Exchange,
    string MarketType,
    string Symbol,
    string TimeFrame,
    string Action,
    StrategySignalSide Side,
    decimal ReferencePrice,
    decimal? Quantity,
    decimal? StopLossPrice,
    decimal? TakeProfitPrice,
    string? SignalTokenPlaceholder,
    string? Comment);

/// <summary>
/// Pluggable Signal Webhook Payload Formatter (OKX Signal Bot, Bybit Webhook, 3Commas, WunderTrading, Custom JSON/HMAC).
/// </summary>
public interface IWebhookPayloadFormatter
{
    /// <summary>Catalog descriptor defining this webhook formatter's identity and parameter schema.</summary>
    ComponentDescriptor Descriptor { get; }

    /// <summary>HTTP <c>Content-Type</c> header sent with the formatted webhook body (defaults to <c>application/json</c>).</summary>
    string ContentType => "application/json";

    /// <summary>Formats a normalized <see cref="WebhookSignalEnvelope"/> into the target platform's HTTP request body.</summary>
    string FormatPayload(in WebhookSignalEnvelope envelope, ParameterValueBag parameters);
}

/// <summary>
/// Strategy-scoped factory for discovering and instantiating modular SDK components
/// (<see cref="IPositionSizingModel"/>, <see cref="IRiskBracketModel"/>, <see cref="IRegimeFilter"/>, and <see cref="ISignalSource"/>)
/// from the unified component catalog with per-strategy instance isolation.
/// </summary>
public interface IStrategyComponentProvider
{
    /// <summary>Lists all active (non-quarantined) registered components, optionally filtered by <see cref="ComponentKind"/>.</summary>
    IReadOnlyList<ComponentDescriptor> ListComponents(ComponentKind? kind = null);

    /// <summary>Creates a fresh <see cref="IPositionSizingModel"/> instance by component ID or alias, or <c>null</c> if not found or quarantined.</summary>
    IPositionSizingModel? CreateSizingModel(string idOrAlias);

    /// <summary>
    /// Creates and initializes a fresh <see cref="IRiskBracketModel"/> instance bound to the current <see cref="IStrategyContext"/>.
    /// When <paramref name="parameters"/> is omitted, the component's schema default values are used.
    /// </summary>
    IRiskBracketModel? CreateBracketModel(string idOrAlias, ParameterValueBag? parameters = null);

    /// <summary>
    /// Creates and initializes a fresh <see cref="IRegimeFilter"/> instance bound to the current <see cref="IStrategyContext"/>.
    /// When <paramref name="parameters"/> is omitted, the component's schema default values are used.
    /// </summary>
    IRegimeFilter? CreateRegimeFilter(string idOrAlias, ParameterValueBag? parameters = null);

    /// <summary>
    /// Creates and initializes a fresh <see cref="ISignalSource"/> instance bound to the current <see cref="IStrategyContext"/>.
    /// When <paramref name="parameters"/> is omitted, the component's schema default values are used.
    /// </summary>
    ISignalSource? CreateSignalSource(string idOrAlias, ParameterValueBag? parameters = null);
}
