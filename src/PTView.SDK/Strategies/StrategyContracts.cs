using PTView.SDK.Metadata;
using PTView.SDK.Models;

namespace PTView.SDK.Strategies;

/// <summary>
/// Target chart pane when a strategy plots an internal indicator or custom series onto StrategyLabWindow.
/// </summary>
public enum StrategyPlotPane
{
    /// <summary>Overlay directly on the main candlestick price chart.</summary>
    PriceOverlay = 0,
    /// <summary>Render in a dedicated sub-chart pane below the price chart.</summary>
    SeparatePane = 1
}

/// <summary>
/// Order type supported by <see cref="StrategyOrderRequest"/>.
/// </summary>
public enum StrategyOrderType
{
    /// <summary>Executes immediately at the best available market price.</summary>
    Market = 0,
    /// <summary>Rests on the order book at a specified limit price or better.</summary>
    Limit = 1,
    /// <summary>Triggers a market order once price reaches <see cref="StrategyOrderRequest.StopTriggerPrice"/>.</summary>
    StopMarket = 2,
    /// <summary>Triggers a limit order once price reaches <see cref="StrategyOrderRequest.StopTriggerPrice"/>.</summary>
    StopLimit = 3
}

/// <summary>
/// Time-in-force policy for strategy orders.
/// </summary>
public enum StrategyTimeInForce
{
    /// <summary>Remains active until filled or explicitly cancelled.</summary>
    GoodTilCanceled = 0,
    /// <summary>Fills any immediately available quantity and cancels the remainder.</summary>
    ImmediateOrCancel = 1,
    /// <summary>Must fill completely immediately or be cancelled entirely.</summary>
    FillOrKill = 2,
    /// <summary>Maker-only limit order; cancelled if it would cross the spread and take liquidity.</summary>
    PostOnly = 3
}

/// <summary>
/// Visual marker icon drawn by a strategy plugin on the native candle chart.
/// </summary>
public enum StrategyMarkerKind
{
    /// <summary>Upward arrow marker (commonly used for bullish/long signals).</summary>
    ArrowUp = 0,
    /// <summary>Downward arrow marker (commonly used for bearish/short signals).</summary>
    ArrowDown = 1,
    /// <summary>Circular point marker.</summary>
    Circle = 2,
    /// <summary>Flag annotation marker.</summary>
    Flag = 3,
    /// <summary>Warning triangle marker.</summary>
    Warning = 4
}

/// <summary>
/// Origin of a strategy account, order, position, or trade event.
/// </summary>
public enum StrategyEventSource
{
    /// <summary>Generated locally by the Backtest or Live Paper matching engine.</summary>
    Simulated = 0,

    /// <summary>Delivered in real time over an exchange private WebSocket push stream.</summary>
    ExchangePush = 1,

    /// <summary>Reconciled via periodic exchange REST polling (initial sync or outage fallback).</summary>
    ExchangePoll = 2
}

/// <summary>
/// Multi-step partial take-profit target attached to a strategy order.
/// </summary>
/// <param name="TargetPrice">Price level at which this partial target triggers.</param>
/// <param name="ClosePercent">Percentage of the open position to close when reached (0-100).</param>
/// <param name="MoveStopToBreakeven">When <c>true</c>, moves remaining position's stop-loss to entry price upon fill.</param>
public readonly record struct StrategyTargetStep(
    decimal TargetPrice,
    decimal ClosePercent,
    bool MoveStopToBreakeven = true);

/// <summary>
/// Intrabar or live market tick passed to <see cref="ITradingStrategy.OnTick"/>.
/// </summary>
/// <param name="TimestampMs">Tick timestamp in UTC Unix milliseconds.</param>
/// <param name="Price">Last traded tick price.</param>
/// <param name="Volume">Tick trade volume.</param>
/// <param name="ParentBarIndex">Zero-based index of the enclosing primary bar.</param>
/// <param name="FormingBar">Current forming candlestick snapshot.</param>
/// <param name="IsSyntheticIntrabarTick">Whether this tick was synthesized from OHLC history during backtesting.</param>
public readonly record struct StrategyTickInput(
    long TimestampMs,
    decimal Price,
    decimal Volume,
    int ParentBarIndex,
    Candle FormingBar,
    bool IsSyntheticIntrabarTick);

/// <summary>
/// Order lifecycle notification delivered to <see cref="ITradingStrategy.OnOrderEvent"/>.
/// </summary>
/// <param name="OrderId">Exchange or simulator order identifier.</param>
/// <param name="ClientOrderTag">Optional client tag supplied in <see cref="StrategyOrderRequest.ClientOrderTag"/>.</param>
/// <param name="Side">Order direction.</param>
/// <param name="Type">Order execution type.</param>
/// <param name="Status">Lifecycle status (e.g., New, PartiallyFilled, Filled, Cancelled, Rejected).</param>
/// <param name="RequestedQuantity">Original requested order quantity.</param>
/// <param name="FilledQuantity">Cumulative filled quantity.</param>
/// <param name="FillPrice">Average execution fill price, if any.</param>
/// <param name="FeePaid">Cumulative commission/fee paid.</param>
/// <param name="TimestampMs">Event timestamp in UTC Unix milliseconds.</param>
/// <param name="RejectReason">Optional rejection or cancellation reason.</param>
/// <param name="Exchange">Originating exchange name.</param>
/// <param name="Symbol">Trading pair symbol.</param>
/// <param name="FeeAsset">Asset in which <paramref name="FeePaid"/> was charged.</param>
/// <param name="OrderPrice">Submitted limit or trigger price, if applicable.</param>
/// <param name="Source">Origin of this event (Simulated, ExchangePush, or ExchangePoll).</param>
public readonly record struct StrategyOrderEvent(
    string OrderId,
    string? ClientOrderTag,
    StrategySignalSide Side,
    StrategyOrderType Type,
    string Status,
    decimal RequestedQuantity,
    decimal FilledQuantity,
    decimal? FillPrice,
    decimal FeePaid,
    long TimestampMs,
    string? RejectReason = null,
    string? Exchange = null,
    string? Symbol = null,
    string? FeeAsset = null,
    decimal? OrderPrice = null,
    StrategyEventSource Source = StrategyEventSource.Simulated);

/// <summary>
/// Position lifecycle notification delivered to <see cref="ITradingStrategy.OnPositionEvent"/>.
/// </summary>
/// <param name="PositionId">Unique position identifier.</param>
/// <param name="Side">Position direction (Long or Short).</param>
/// <param name="EventKind">Lifecycle event name (e.g., PositionOpened, PositionUpdated, PartialClose, PositionClosed).</param>
/// <param name="Quantity">Current or closed position quantity.</param>
/// <param name="EntryPrice">Average position entry price.</param>
/// <param name="ExitPrice">Exit execution price when closing.</param>
/// <param name="RealizedPnl">Realized profit or loss in quote currency.</param>
/// <param name="TimestampMs">Event timestamp in UTC Unix milliseconds.</param>
/// <param name="CloseReason">Optional close reason (e.g., StopLoss, TakeProfit, SignalExit).</param>
/// <param name="Exchange">Originating exchange name.</param>
/// <param name="Symbol">Trading pair symbol.</param>
/// <param name="UnrealizedPnl">Current unrealized profit or loss.</param>
/// <param name="LiquidationPrice">Estimated liquidation price for leveraged positions.</param>
/// <param name="Leverage">Effective position leverage.</param>
/// <param name="StopLossPrice">Active stop-loss price, if set.</param>
/// <param name="TakeProfitPrice">Active take-profit price, if set.</param>
/// <param name="Source">Origin of this event.</param>
public readonly record struct StrategyPositionEvent(
    string PositionId,
    StrategySignalSide Side,
    string EventKind,
    decimal Quantity,
    decimal EntryPrice,
    decimal? ExitPrice,
    decimal RealizedPnl,
    long TimestampMs,
    string? CloseReason = null,
    string? Exchange = null,
    string? Symbol = null,
    decimal? UnrealizedPnl = null,
    decimal? LiquidationPrice = null,
    decimal? Leverage = null,
    decimal? StopLossPrice = null,
    decimal? TakeProfitPrice = null,
    StrategyEventSource Source = StrategyEventSource.Simulated);

/// <summary>
/// Account and asset balance update delivered to <see cref="ITradingStrategy.OnAccountEvent"/>.
/// </summary>
/// <param name="Exchange">Originating exchange name.</param>
/// <param name="Asset">Asset ticker (e.g., USDT, BTC).</param>
/// <param name="Available">Available free balance.</param>
/// <param name="Total">Total balance (available plus locked).</param>
/// <param name="Locked">Balance locked in working orders or margin.</param>
/// <param name="Equity">Total account equity including unrealized PnL.</param>
/// <param name="UnrealizedPnl">Aggregate unrealized PnL.</param>
/// <param name="TimestampMs">Event timestamp in UTC Unix milliseconds.</param>
/// <param name="Source">Origin of this event.</param>
/// <param name="IsolatedMarginSymbol">Optional symbol when this balance belongs to an isolated margin wallet.</param>
public readonly record struct StrategyAccountEvent(
    string Exchange,
    string Asset,
    decimal Available,
    decimal Total,
    decimal Locked,
    decimal Equity,
    decimal UnrealizedPnl,
    long TimestampMs,
    StrategyEventSource Source = StrategyEventSource.Simulated,
    string? IsolatedMarginSymbol = null);

/// <summary>
/// Individual execution fill / trade notification delivered to <see cref="ITradingStrategy.OnTradeEvent"/>.
/// </summary>
/// <param name="TradeId">Unique exchange or simulator trade/fill identifier.</param>
/// <param name="OrderId">Parent order identifier.</param>
/// <param name="ClientOrderTag">Optional client order tag.</param>
/// <param name="Symbol">Trading pair symbol.</param>
/// <param name="Side">Execution direction.</param>
/// <param name="Price">Fill execution price.</param>
/// <param name="Quantity">Filled base-asset quantity.</param>
/// <param name="Fee">Commission/fee charged for this fill.</param>
/// <param name="FeeAsset">Asset in which <paramref name="Fee"/> was charged.</param>
/// <param name="IsMaker">Whether this fill added liquidity (maker) or removed liquidity (taker).</param>
/// <param name="TimestampMs">Fill timestamp in UTC Unix milliseconds.</param>
/// <param name="Exchange">Originating exchange name.</param>
/// <param name="Source">Origin of this event.</param>
public readonly record struct StrategyUserTradeEvent(
    string TradeId,
    string OrderId,
    string? ClientOrderTag,
    string Symbol,
    StrategySignalSide Side,
    decimal Price,
    decimal Quantity,
    decimal Fee,
    string? FeeAsset,
    bool IsMaker,
    long TimestampMs,
    string? Exchange = null,
    StrategyEventSource Source = StrategyEventSource.Simulated);

/// <summary>
/// Private user-data stream connectivity change delivered to <see cref="ITradingStrategy.OnUserDataConnectionChanged"/>.
/// </summary>
/// <param name="Exchange">Exchange identifier.</param>
/// <param name="StreamKind">Stream category (e.g., Spot, Futures, Unified).</param>
/// <param name="IsConnected"><c>true</c> when connected; <c>false</c> when disconnected.</param>
/// <param name="TimestampMs">Event timestamp in UTC Unix milliseconds.</param>
public readonly record struct StrategyUserDataConnectionEvent(
    string Exchange,
    string StreamKind,
    bool IsConnected,
    long TimestampMs);

/// <summary>
/// Funding payment event delivered to <see cref="ITradingStrategy.OnFundingEvent"/>.
/// </summary>
/// <param name="Symbol">Perpetual contract symbol.</param>
/// <param name="FundingRate">Applied funding rate for the settlement interval.</param>
/// <param name="PaymentUsd">Net USD payment (positive = received, negative = paid).</param>
/// <param name="TimestampMs">Settlement timestamp in UTC Unix milliseconds.</param>
/// <param name="Exchange">Originating exchange name.</param>
public readonly record struct StrategyFundingEvent(
    string Symbol,
    decimal FundingRate,
    decimal PaymentUsd,
    long TimestampMs,
    string? Exchange = null);

/// <summary>
/// Read-only snapshot of an asset balance exposed through <see cref="IStrategyPortfolioView"/>.
/// </summary>
/// <param name="Asset">Asset code (e.g., USDT, BTC).</param>
/// <param name="Available">Available free balance.</param>
/// <param name="Total">Total balance.</param>
/// <param name="Locked">Locked balance in orders or margin.</param>
/// <param name="Exchange">Originating exchange name.</param>
/// <param name="IsolatedMarginSymbol">Optional symbol for isolated margin wallets.</param>
public readonly record struct StrategyBalanceSnapshot(
    string Asset,
    decimal Available,
    decimal Total,
    decimal Locked,
    string? Exchange = null,
    string? IsolatedMarginSymbol = null);

/// <summary>
/// Read-only snapshot of an open position exposed through <see cref="IStrategyPortfolioView"/>.
/// </summary>
/// <param name="PositionId">Unique position identifier.</param>
/// <param name="Symbol">Trading pair symbol.</param>
/// <param name="Side">Position direction.</param>
/// <param name="Quantity">Open base-asset quantity.</param>
/// <param name="EntryPrice">Average entry price.</param>
/// <param name="MarkPrice">Current mark or last price.</param>
/// <param name="UnrealizedPnl">Current unrealized PnL.</param>
/// <param name="RealizedPnl">Cumulative realized PnL for this position.</param>
/// <param name="Leverage">Effective leverage.</param>
/// <param name="MarginUsed">Margin allocated to this position.</param>
/// <param name="LiquidationPrice">Estimated liquidation price, if applicable.</param>
/// <param name="StopLossPrice">Active stop-loss price, if set.</param>
/// <param name="TakeProfitPrice">Active take-profit price, if set.</param>
/// <param name="OpenedAtMs">Position open timestamp in UTC Unix milliseconds.</param>
/// <param name="SetupTag">Optional setup tag assigned at entry.</param>
/// <param name="Exchange">Originating exchange name.</param>
public readonly record struct StrategyPositionSnapshot(
    string PositionId,
    string Symbol,
    StrategySignalSide Side,
    decimal Quantity,
    decimal EntryPrice,
    decimal MarkPrice,
    decimal UnrealizedPnl,
    decimal RealizedPnl,
    decimal Leverage,
    decimal MarginUsed,
    decimal? LiquidationPrice,
    decimal? StopLossPrice,
    decimal? TakeProfitPrice,
    long OpenedAtMs,
    string? SetupTag = null,
    string? Exchange = null);

/// <summary>
/// Read-only snapshot of a working/pending order exposed through <see cref="IStrategyPortfolioView"/>.
/// </summary>
/// <param name="OrderId">Unique order identifier.</param>
/// <param name="ClientOrderTag">Optional client order tag.</param>
/// <param name="Symbol">Trading pair symbol.</param>
/// <param name="Side">Order direction.</param>
/// <param name="Type">Order execution type.</param>
/// <param name="Status">Current order status.</param>
/// <param name="Quantity">Total requested quantity.</param>
/// <param name="FilledQuantity">Quantity filled so far.</param>
/// <param name="LimitPrice">Limit price, if applicable.</param>
/// <param name="StopTriggerPrice">Stop trigger price, if applicable.</param>
/// <param name="ReduceOnly">Whether the order is reduce-only.</param>
/// <param name="CreatedAtMs">Order creation timestamp in UTC Unix milliseconds.</param>
/// <param name="Exchange">Originating exchange name.</param>
public readonly record struct StrategyOrderSnapshot(
    string OrderId,
    string? ClientOrderTag,
    string Symbol,
    StrategySignalSide Side,
    StrategyOrderType Type,
    string Status,
    decimal Quantity,
    decimal FilledQuantity,
    decimal? LimitPrice,
    decimal? StopTriggerPrice,
    bool ReduceOnly,
    long CreatedAtMs,
    string? Exchange = null);

/// <summary>
/// Exchange instrument precision, fee, and contract metadata exposed through <see cref="IStrategyMarketView"/>.
/// </summary>
/// <param name="Exchange">Exchange identifier.</param>
/// <param name="Symbol">Trading pair symbol.</param>
/// <param name="MarketType">Market type (e.g., SPOT, PERP, INVERSE, FUTURES).</param>
/// <param name="TickSize">Minimum price increment.</param>
/// <param name="StepSize">Minimum quantity increment.</param>
/// <param name="MinQuantity">Minimum allowed order quantity.</param>
/// <param name="MinNotionalUsd">Minimum allowed order notional in USD.</param>
/// <param name="MakerFeeRate">Maker fee rate as a decimal fraction (e.g., 0.0002 = 2 bps).</param>
/// <param name="TakerFeeRate">Taker fee rate as a decimal fraction (e.g., 0.0005 = 5 bps).</param>
/// <param name="MaxLeverage">Maximum supported leverage.</param>
/// <param name="ContractSize">Contract multiplier for derivatives (defaults to 1).</param>
/// <param name="CurrentFundingRate">Latest perpetual funding rate.</param>
/// <param name="NextFundingTimeMs">Next funding settlement timestamp in UTC Unix milliseconds, if applicable.</param>
public readonly record struct StrategyInstrumentInfo(
    string Exchange,
    string Symbol,
    string MarketType,
    decimal TickSize,
    decimal StepSize,
    decimal MinQuantity,
    decimal MinNotionalUsd,
    decimal MakerFeeRate,
    decimal TakerFeeRate,
    decimal MaxLeverage,
    decimal ContractSize = 1m,
    decimal CurrentFundingRate = 0m,
    long? NextFundingTimeMs = null);

/// <summary>
/// Visual chart drawing emitted by a strategy plugin via <see cref="IStrategyChartApi"/>.
/// </summary>
/// <param name="Id">Unique drawing identifier for updates or removal.</param>
/// <param name="Kind">Drawing primitive kind (e.g., Marker, HorizontalLine, Zone).</param>
/// <param name="TimestampMs">Primary timestamp in UTC Unix milliseconds.</param>
/// <param name="EndTimestampMs">Optional end timestamp for range-based drawings such as zones.</param>
/// <param name="Price">Primary price level.</param>
/// <param name="SecondaryPrice">Optional secondary price level (e.g., lower bound of a zone).</param>
/// <param name="Label">Text label displayed on the chart.</param>
/// <param name="MarkerKind">Icon kind for marker drawings.</param>
/// <param name="ColorHex">Optional hexadecimal color override.</param>
/// <param name="IsDashed">Whether line strokes render dashed.</param>
public sealed record StrategyChartDrawing(
    string Id,
    string Kind,
    long TimestampMs,
    long? EndTimestampMs,
    decimal Price,
    decimal? SecondaryPrice,
    string Label,
    StrategyMarkerKind MarkerKind = StrategyMarkerKind.Circle,
    string? ColorHex = null,
    bool IsDashed = false);

/// <summary>
/// Functional category of a structured strategy log entry for high-speed filtering and debugging.
/// </summary>
public enum StrategyLogCategory
{
    /// <summary>General strategy logic logs.</summary>
    Strategy = 0,
    /// <summary>Entry/exit signal evaluations.</summary>
    Signal = 1,
    /// <summary>Order submission, modification, fill, and cancellation logs.</summary>
    Order = 2,
    /// <summary>Position open, scale, bracket, and close logs.</summary>
    Position = 3,
    /// <summary>Account balance and margin update logs.</summary>
    Account = 4,
    /// <summary>Individual trade fill execution logs.</summary>
    Trade = 5,
    /// <summary>Market data or private user-data connection state logs.</summary>
    Connection = 6,
    /// <summary>Perpetual funding settlement logs.</summary>
    Funding = 7,
    /// <summary>Telegram notification dispatch and dry-run preview logs.</summary>
    Telegram = 8,
    /// <summary>Host engine and bot lifecycle system logs.</summary>
    System = 9,
    /// <summary>Unhandled or caught exception diagnostics.</summary>
    Exception = 10
}

/// <summary>
/// Structured log/alert record emitted by a strategy or runtime engine via <see cref="IStrategyNotifyApi"/>.
/// </summary>
/// <param name="TimestampMs">Log entry timestamp in UTC Unix milliseconds.</param>
/// <param name="Level">Severity level.</param>
/// <param name="Category">Functional log category.</param>
/// <param name="Title">Short log or alert title.</param>
/// <param name="Message">Primary log message.</param>
/// <param name="BarIndex">Optional bar index at which the entry was recorded.</param>
/// <param name="IsAlert">Whether this record represents a high-visibility alert.</param>
/// <param name="Details">Optional extended diagnostic details or stack trace.</param>
public sealed record StrategyLogEntry(
    long TimestampMs,
    StrategyLogLevel Level,
    StrategyLogCategory Category,
    string Title,
    string Message,
    int? BarIndex = null,
    bool IsAlert = false,
    string? Details = null);

/// <summary>
/// Targeted external notification payload emitted directly by a strategy plugin via
/// <see cref="IStrategyNotifyApi.SendNotification(in StrategyNotificationMessage)"/> (Telegram Bot or Discord Webhook).
/// </summary>
/// <param name="Title">Notification headline.</param>
/// <param name="Message">Formatted message body.</param>
/// <param name="Level">Severity level badge.</param>
/// <param name="ChannelAlias">Optional configured channel alias (Telegram Bot, Discord Webhook, or <c>*</c> for Broadcast All; strict no-fallback routing when a specific alias is given).</param>
/// <param name="Fields">Optional structured key-value metadata fields appended to the message.</param>
public readonly record struct StrategyNotificationMessage(
    string Title,
    string Message,
    StrategyLogLevel Level = StrategyLogLevel.Info,
    string? ChannelAlias = null,
    IReadOnlyDictionary<string, string>? Fields = null);

/// <summary>
/// Targeted Telegram notification payload emitted directly by a strategy plugin via <see cref="IStrategyNotifyApi.SendTelegram(in StrategyTelegramMessage)"/>.
/// </summary>
/// <param name="Title">Notification headline.</param>
/// <param name="Message">Formatted message body.</param>
/// <param name="Level">Severity level badge.</param>
/// <param name="BotAlias">Optional configured Telegram bot alias (strict no-fallback routing when specified).</param>
/// <param name="Fields">Optional structured key-value metadata fields appended to the message.</param>
public readonly record struct StrategyTelegramMessage(
    string Title,
    string Message,
    StrategyLogLevel Level = StrategyLogLevel.Info,
    string? BotAlias = null,
    IReadOnlyDictionary<string, string>? Fields = null);

/// <summary>
/// Zero-lookahead OHLCV series handle for primary, Multi-TimeFrame (MTF), or Cross-Symbol candle streams.
/// </summary>
public interface IStrategySeriesHandle
{
    /// <summary>Trading pair symbol of this series.</summary>
    string Symbol { get; }
    /// <summary>Timeframe interval of this series.</summary>
    TimeFrame TimeFrame { get; }
    /// <summary>Number of closed non-future candles currently available.</summary>
    int AvailableBars { get; }
    /// <summary>Whether at least one closed bar is available for lookup.</summary>
    bool IsReady { get; }

    /// <summary>Returns the closed candle <paramref name="barsAgo"/> bars before the latest closed bar.</summary>
    Candle GetCandle(int barsAgo = 0);
    /// <summary>Returns the open price <paramref name="barsAgo"/> bars ago.</summary>
    decimal Open(int barsAgo = 0);
    /// <summary>Returns the high price <paramref name="barsAgo"/> bars ago.</summary>
    decimal High(int barsAgo = 0);
    /// <summary>Returns the low price <paramref name="barsAgo"/> bars ago.</summary>
    decimal Low(int barsAgo = 0);
    /// <summary>Returns the close price <paramref name="barsAgo"/> bars ago.</summary>
    decimal Close(int barsAgo = 0);
    /// <summary>Returns the volume <paramref name="barsAgo"/> bars ago.</summary>
    decimal Volume(int barsAgo = 0);
    /// <summary>Returns the UTC open timestamp <paramref name="barsAgo"/> bars ago.</summary>
    DateTimeOffset OpenTime(int barsAgo = 0);
    /// <summary>Computes the highest high across <paramref name="length"/> bars starting at <paramref name="startBarsAgo"/>.</summary>
    decimal HighestHigh(int length, int startBarsAgo = 0);
    /// <summary>Computes the lowest low across <paramref name="length"/> bars starting at <paramref name="startBarsAgo"/>.</summary>
    decimal LowestLow(int length, int startBarsAgo = 0);
}

/// <summary>
/// Strongly-typed handle to a Built-in or Custom Plugin indicator instantiated inside a strategy.
/// </summary>
public interface IStrategyIndicatorHandle
{
    /// <summary>Registered indicator identifier.</summary>
    string IndicatorId { get; }
    /// <summary>Resolved v2 indicator descriptor.</summary>
    IndicatorDescriptor Descriptor { get; }
    /// <summary>Timeframe on which this indicator evaluates.</summary>
    TimeFrame TimeFrame { get; }
    /// <summary>Symbol on which this indicator evaluates.</summary>
    string Symbol { get; }
    /// <summary>Required warmup bar count before values converge.</summary>
    int WarmupBars { get; }
    /// <summary>Whether warmup has completed and values are ready to read.</summary>
    bool IsReady { get; }

    /// <summary>Attempts to read the value of plot <paramref name="plotIndex"/> at <paramref name="barsAgo"/> bars ago.</summary>
    bool TryGetValue(int plotIndex, int barsAgo, out double value);
    /// <summary>Attempts to read the value of plot <paramref name="plotId"/> at <paramref name="barsAgo"/> bars ago.</summary>
    bool TryGetValue(string plotId, int barsAgo, out double value);
    /// <summary>Reads plot <paramref name="plotIndex"/> at <paramref name="barsAgo"/> bars ago, or returns <paramref name="fallback"/> if unavailable.</summary>
    double GetValueOrDefault(int plotIndex = 0, int barsAgo = 0, double fallback = double.NaN);
    /// <summary>Reads plot <paramref name="plotId"/> at <paramref name="barsAgo"/> bars ago, or returns <paramref name="fallback"/> if unavailable.</summary>
    double GetValueOrDefault(string plotId, int barsAgo = 0, double fallback = double.NaN);

    /// <summary>Returns <c>true</c> if this indicator crossed strictly above <paramref name="other"/> on the current bar.</summary>
    bool CrossesAbove(IStrategyIndicatorHandle other, int thisPlotIndex = 0, int otherPlotIndex = 0);
    /// <summary>Returns <c>true</c> if this indicator crossed strictly below <paramref name="other"/> on the current bar.</summary>
    bool CrossesBelow(IStrategyIndicatorHandle other, int thisPlotIndex = 0, int otherPlotIndex = 0);
    /// <summary>Returns <c>true</c> if this indicator crossed strictly above <paramref name="threshold"/> on the current bar.</summary>
    bool CrossesAboveLevel(double threshold, int plotIndex = 0);
    /// <summary>Returns <c>true</c> if this indicator crossed strictly below <paramref name="threshold"/> on the current bar.</summary>
    bool CrossesBelowLevel(double threshold, int plotIndex = 0);

    /// <summary>Plots this indicator directly onto Strategy Lab and Bot Console charts and returns the same handle for fluent chaining.</summary>
    IStrategyIndicatorHandle PlotOnChart(
        string? colorHex = null,
        StrategyPlotPane? pane = null,
        string? customLabel = null);
}

/// <summary>
/// Factory allowing strategies to instantiate both Built-in and Custom <c>.dll</c> indicators.
/// </summary>
public interface IStrategyIndicatorFactory
{
    /// <summary>Creates an indicator handle using a typed <see cref="ParameterValueBag"/>.</summary>
    IStrategyIndicatorHandle Create(
        string indicatorIdOrAlias,
        ParameterValueBag? parameters = null,
        string? timeFrameCode = null,
        string? symbol = null);

    /// <summary>Creates an indicator handle using raw string key-value parameters.</summary>
    IStrategyIndicatorHandle Create(
        string indicatorIdOrAlias,
        IReadOnlyDictionary<string, string>? rawParameters,
        string? timeFrameCode = null,
        string? symbol = null);
}

/// <summary>
/// Data subscription provider for MTF and Cross-Symbol OHLCV series.
/// </summary>
public interface IStrategyDataProvider
{
    /// <summary>Primary OHLCV series driving <see cref="ITradingStrategy.OnBar"/>.</summary>
    IStrategySeriesHandle PrimarySeries { get; }

    /// <summary>Subscribes to a zero-lookahead higher-timeframe or cross-symbol OHLCV series.</summary>
    IStrategySeriesHandle RequestSeries(string timeFrameCode, string? symbol = null);
}

/// <summary>
/// Read-only view of account equity, margin, open positions (multi-position), and pending orders.
/// </summary>
public interface IStrategyPortfolioView
{
    /// <summary>Total account equity (cash plus unrealized PnL).</summary>
    decimal Equity { get; }
    /// <summary>Realized cash balance.</summary>
    decimal CashBalance { get; }
    /// <summary>Free margin available to open new positions.</summary>
    decimal AvailableMargin { get; }
    /// <summary>Margin currently locked in open positions and working orders.</summary>
    decimal UsedMargin { get; }
    /// <summary>Aggregate unrealized profit or loss across all open positions.</summary>
    decimal TotalUnrealizedPnl { get; }
    /// <summary>Realized profit or loss accumulated during the current UTC day.</summary>
    decimal DailyRealizedPnl { get; }
    /// <summary>Current peak-to-trough equity drawdown percentage.</summary>
    decimal CurrentDrawdownPercent { get; }

    /// <summary>Whether at least one position is currently open.</summary>
    bool HasOpenPosition { get; }
    /// <summary>Direction of the primary open position, or <c>null</c> when flat.</summary>
    StrategySignalSide? PrimaryPositionSide { get; }
    /// <summary>Quantity of the primary open position (0 when flat).</summary>
    decimal PrimaryPositionQuantity { get; }
    /// <summary>Average entry price of the primary open position (0 when flat).</summary>
    decimal PrimaryPositionEntryPrice { get; }

    /// <summary>Snapshot list of all currently open positions.</summary>
    IReadOnlyList<StrategyPositionSnapshot> OpenPositions { get; }
    /// <summary>Snapshot list of all currently working/pending orders.</summary>
    IReadOnlyList<StrategyOrderSnapshot> OpenOrders { get; }

    /// <summary>Read-only asset balance snapshots across connected exchange account(s) or simulated ledger.</summary>
    IReadOnlyList<StrategyBalanceSnapshot> Balances => [];

    /// <summary>Indicates whether private user-data tracking is connected for the primary exchange.</summary>
    bool IsUserDataConnected => true;

    /// <summary>Looks up an open position by its unique identifier.</summary>
    StrategyPositionSnapshot? GetPositionById(string positionId);

    /// <summary>Looks up a balance snapshot by asset code and optional exchange identifier.</summary>
    StrategyBalanceSnapshot? GetBalance(string asset, string? exchange = null)
    {
        if (string.IsNullOrWhiteSpace(asset))
            return null;

        foreach (var bal in Balances)
        {
            if (!string.Equals(bal.Asset, asset, StringComparison.OrdinalIgnoreCase))
                continue;
            if (!string.IsNullOrWhiteSpace(exchange) &&
                !string.Equals(bal.Exchange, exchange, StringComparison.OrdinalIgnoreCase))
                continue;
            return bal;
        }
        return null;
    }

    /// <summary>Filters open positions by optional exchange and/or symbol.</summary>
    IReadOnlyList<StrategyPositionSnapshot> GetPositions(string? exchange = null, string? symbol = null)
    {
        if (string.IsNullOrWhiteSpace(exchange) && string.IsNullOrWhiteSpace(symbol))
            return OpenPositions;

        var list = new List<StrategyPositionSnapshot>();
        foreach (var pos in OpenPositions)
        {
            if (!string.IsNullOrWhiteSpace(exchange) &&
                !string.Equals(pos.Exchange, exchange, StringComparison.OrdinalIgnoreCase))
                continue;
            if (!string.IsNullOrWhiteSpace(symbol) &&
                !string.Equals(pos.Symbol, symbol, StringComparison.OrdinalIgnoreCase))
                continue;
            list.Add(pos);
        }
        return list;
    }

    /// <summary>Filters working orders by optional exchange and/or symbol.</summary>
    IReadOnlyList<StrategyOrderSnapshot> GetOpenOrders(string? exchange = null, string? symbol = null)
    {
        if (string.IsNullOrWhiteSpace(exchange) && string.IsNullOrWhiteSpace(symbol))
            return OpenOrders;

        var list = new List<StrategyOrderSnapshot>();
        foreach (var ord in OpenOrders)
        {
            if (!string.IsNullOrWhiteSpace(exchange) &&
                !string.Equals(ord.Exchange, exchange, StringComparison.OrdinalIgnoreCase))
                continue;
            if (!string.IsNullOrWhiteSpace(symbol) &&
                !string.Equals(ord.Symbol, symbol, StringComparison.OrdinalIgnoreCase))
                continue;
            list.Add(ord);
        }
        return list;
    }

    /// <summary>Checks whether private user-data tracking is connected for a specific exchange.</summary>
    bool IsExchangeUserDataConnected(string exchange) => IsUserDataConnected;
}

/// <summary>
/// Unified order and position management API for both Backtest and Live execution.
/// </summary>
public interface IStrategyOrderApi
{
    /// <summary>Submits a new order request and returns its assigned order ID, or <c>null</c> if rejected.</summary>
    string? PlaceOrder(in StrategyOrderRequest request);
    /// <summary>Modifies price or quantity of an existing working order.</summary>
    bool ModifyOrder(string orderId, decimal? newLimitPrice = null, decimal? newStopPrice = null, decimal? newQuantity = null);
    /// <summary>Cancels a specific working order by ID.</summary>
    bool CancelOrder(string orderId);
    /// <summary>Cancels all working orders matching <paramref name="clientOrderTag"/> and returns the count cancelled.</summary>
    int CancelOrdersByTag(string clientOrderTag);
    /// <summary>Cancels all working orders for the active strategy and returns the count cancelled.</summary>
    int CancelAllOrders();

    /// <summary>Closes all or a percentage of the specified (or primary) open position.</summary>
    bool ClosePosition(decimal closePercent = 100m, string? reason = null, string? positionId = null);
    /// <summary>Closes all open positions managed by this strategy and returns the count closed.</summary>
    int CloseAllPositions(string? reason = null);
    /// <summary>Updates stop-loss and/or take-profit levels on the specified (or primary) open position.</summary>
    bool ModifyPositionBracket(decimal? stopLossPrice, decimal? takeProfitPrice, string? positionId = null);
    /// <summary>Moves the stop-loss of the specified (or primary) open position to its average entry price.</summary>
    bool MoveStopToBreakeven(string? positionId = null);
}

/// <summary>
/// Live &amp; simulated market microstructure, instrument specification, and execution mode surface.
/// </summary>
public interface IStrategyMarketView
{
    /// <summary>Target exchange name.</summary>
    string Exchange { get; }
    /// <summary>Primary trading pair symbol.</summary>
    string Symbol { get; }
    /// <summary>Market type (e.g., SPOT, PERP, INVERSE, FUTURES).</summary>
    string MarketType { get; }
    /// <summary>Primary timeframe driving bar evaluation.</summary>
    TimeFrame PrimaryTimeFrame { get; }
    /// <summary>Active bar/tick execution granularity.</summary>
    StrategyExecutionGranularity Granularity { get; }
    /// <summary>Current execution environment (Backtest, LivePaper, ExchangeTestnet, or ExchangeMainnet).</summary>
    StrategyExecutionMode ExecutionMode { get; }
    /// <summary>Whether the strategy is currently processing historical warmup bars.</summary>
    bool IsWarmingUp { get; }
    /// <summary>Current simulated or real-time UTC clock timestamp.</summary>
    DateTimeOffset UtcNow { get; }
    /// <summary>Exchange instrument precision, fee, and contract specifications.</summary>
    StrategyInstrumentInfo Instrument { get; }
    /// <summary>Current best bid price.</summary>
    decimal BestBid { get; }
    /// <summary>Current best ask price.</summary>
    decimal BestAsk { get; }
    /// <summary>Current mark or reference price.</summary>
    decimal MarkPrice { get; }
    /// <summary>Current bid-ask spread in basis points.</summary>
    decimal SpreadBps { get; }
}

/// <summary>
/// Visual chart annotation API allowing strategy plugins to draw markers, S/R lines, and zones on the native candle chart.
/// </summary>
public interface IStrategyChartApi
{
    /// <summary>Draws an icon marker at the specified timestamp and price.</summary>
    void DrawMarker(long timestampMs, decimal price, string label, StrategyMarkerKind kind = StrategyMarkerKind.Circle, string? colorHex = null);
    /// <summary>Draws or updates a named horizontal price line across the chart.</summary>
    void DrawHorizontalLine(string id, decimal price, string label, string? colorHex = null, bool dashed = true);
    /// <summary>Draws or updates a named shaded rectangular price/time zone.</summary>
    void DrawZone(string id, long startTimeMs, long endTimeMs, decimal upperPrice, decimal lowerPrice, string label, string? colorHex = null);
    /// <summary>Removes a previously added drawing by its identifier.</summary>
    bool RemoveDrawing(string id);
    /// <summary>Removes all drawings created by this strategy.</summary>
    void ClearDrawings();
}

/// <summary>
/// Persistent key-value state store automatically persisted across restarts for 24/7 Live bots.
/// </summary>
public interface IStrategyStateStore
{
    /// <summary>Stores or updates a serializable value under <paramref name="key"/>.</summary>
    void Set<T>(string key, T value);
    /// <summary>Attempts to retrieve and deserialize the value stored under <paramref name="key"/>.</summary>
    bool TryGet<T>(string key, out T? value);
    /// <summary>Removes the entry stored under <paramref name="key"/>.</summary>
    bool Remove(string key);
    /// <summary>Clears all persisted entries for this strategy instance.</summary>
    void Clear();
}

/// <summary>
/// Structured logging, alerting, and targeted Telegram delivery surface
/// (routed to Strategy Logs, Unified Strategy Workspace files, and 24/7 Multi-Bot Telegram).
/// </summary>
public interface IStrategyNotifyApi
{
    /// <summary>Current minimum severity accepted by the host; lower-severity logs are skipped early.</summary>
    StrategyLogLevel MinLogLevel { get; }

    /// <summary>Indicates whether <see cref="StrategyLogLevel.Debug"/> logging is active (check before expensive string formatting).</summary>
    bool IsDebugEnabled => MinLogLevel <= StrategyLogLevel.Debug;

    /// <summary>Emits a structured log record with explicit level, optional title, category, and diagnostic details.</summary>
    void Log(
        string message,
        StrategyLogLevel level = StrategyLogLevel.Info,
        string? title = null,
        StrategyLogCategory category = StrategyLogCategory.Strategy,
        string? details = null);

    /// <summary>Emits a <see cref="StrategyLogLevel.Debug"/> diagnostic log record.</summary>
    void Debug(string message, string? title = null, string? details = null) =>
        Log(message, StrategyLogLevel.Debug, title, StrategyLogCategory.Strategy, details);

    /// <summary>Emits a <see cref="StrategyLogLevel.Info"/> log record.</summary>
    void Info(string message, string? title = null, string? details = null) =>
        Log(message, StrategyLogLevel.Info, title, StrategyLogCategory.Strategy, details);

    /// <summary>Emits a <see cref="StrategyLogLevel.Warning"/> log record.</summary>
    void Warn(string message, string? title = null, string? details = null) =>
        Log(message, StrategyLogLevel.Warning, title, StrategyLogCategory.Strategy, details);

    /// <summary>Emits a <see cref="StrategyLogLevel.Error"/> log record.</summary>
    void Error(string message, string? title = null, string? details = null) =>
        Log(message, StrategyLogLevel.Error, title, StrategyLogCategory.Strategy, details);

    /// <summary>
    /// Emits a high-visibility strategy alert and optionally forwards it to Telegram
    /// (targeted to <paramref name="telegramBotAlias"/> if specified, or the bot/system default otherwise).
    /// </summary>
    void Alert(
        string title,
        string message,
        StrategyLogLevel severity = StrategyLogLevel.Warning,
        bool sendToTelegram = false,
        string? telegramBotAlias = null,
        string? details = null);

    /// <summary>
    /// Dispatches a formatted notification to any configured external notification channel (Telegram Bot or Discord Webhook)
    /// during live/paper/webhook/testnet runs, or logs a non-HTTP preview entry during backtest runs.
    /// </summary>
    void SendNotification(in StrategyNotificationMessage message)
    {
        var legacy = new StrategyTelegramMessage(
            message.Title,
            message.Message,
            message.Level,
            message.ChannelAlias,
            message.Fields);
        SendTelegram(in legacy);
    }

    /// <summary>Shorthand overload for sending a targeted external notification (Telegram / Discord) directly from strategy code.</summary>
    void SendNotification(
        string title,
        string message,
        StrategyLogLevel level = StrategyLogLevel.Info,
        string? channelAlias = null,
        IReadOnlyDictionary<string, string>? fields = null)
    {
        var payload = new StrategyNotificationMessage(title, message, level, channelAlias, fields);
        SendNotification(in payload);
    }

    /// <summary>
    /// Dispatches a formatted notification to Telegram (during live/paper/webhook/testnet runs)
    /// or logs a non-HTTP preview entry during backtest runs.
    /// </summary>
    void SendTelegram(in StrategyTelegramMessage message);

    /// <summary>Shorthand overload for sending a targeted Telegram message directly from strategy code.</summary>
    void SendTelegram(
        string title,
        string message,
        StrategyLogLevel level = StrategyLogLevel.Info,
        string? telegramBotAlias = null,
        IReadOnlyDictionary<string, string>? fields = null)
    {
        var payload = new StrategyTelegramMessage(title, message, level, telegramBotAlias, fields);
        SendTelegram(in payload);
    }
}

/// <summary>
/// Unified strategy execution context combining Portfolio, Orders, Market, Data, Indicators, Chart, State, and Notify.
/// </summary>
public interface IStrategyContext
{
    /// <summary>Immutable runtime parameter values for this strategy run.</summary>
    ParameterValueBag Parameters { get; }
    /// <summary>Read-only view of balances, equity, open positions, and working orders.</summary>
    IStrategyPortfolioView Portfolio { get; }
    /// <summary>Unified order submission and position management API.</summary>
    IStrategyOrderApi Orders { get; }
    /// <summary>Market microstructure, instrument specifications, and execution mode metadata.</summary>
    IStrategyMarketView Market { get; }
    /// <summary>Multi-timeframe and cross-symbol OHLCV data subscription provider.</summary>
    IStrategyDataProvider Data { get; }
    /// <summary>Factory for instantiating built-in and custom plugin indicators.</summary>
    IStrategyIndicatorFactory Indicators { get; }
    /// <summary>Factory for instantiating built-in and plugin sizing, risk bracket, regime filter, and signal SDK modules.</summary>
    IStrategyComponentProvider Components { get; }
    /// <summary>Native chart drawing and annotation API.</summary>
    IStrategyChartApi Chart { get; }
    /// <summary>Persistent key-value state store across 24/7 bot restarts.</summary>
    IStrategyStateStore State { get; }
    /// <summary>Structured logging, alerting, and 24/7 multi-bot Telegram API.</summary>
    IStrategyNotifyApi Notify { get; }
}

/// <summary>
/// Clean, ergonomic base class for C# strategy authors (analogous to <c>IndicatorBase</c>).
/// </summary>
public abstract class StrategyBase : ITradingStrategy
{
    private bool _disposed;

    /// <summary>Gets the active unified <see cref="IStrategyContext"/> bound during <see cref="Initialize"/>.</summary>
    protected IStrategyContext Context { get; private set; } = null!;
    /// <summary>Shortcut to <see cref="IStrategyContext.Parameters"/>.</summary>
    protected ParameterValueBag Params => Context.Parameters;
    /// <summary>Shortcut to <see cref="IStrategyContext.Portfolio"/>.</summary>
    protected IStrategyPortfolioView Portfolio => Context.Portfolio;
    /// <summary>Shortcut to <see cref="IStrategyContext.Orders"/>.</summary>
    protected IStrategyOrderApi Orders => Context.Orders;
    /// <summary>Shortcut to <see cref="IStrategyContext.Market"/>.</summary>
    protected IStrategyMarketView Market => Context.Market;
    /// <summary>Shortcut to <see cref="IStrategyContext.Data"/>.</summary>
    protected IStrategyDataProvider Data => Context.Data;
    /// <summary>Shortcut to <see cref="IStrategyContext.Indicators"/>.</summary>
    protected IStrategyIndicatorFactory Indicators => Context.Indicators;
    /// <summary>Shortcut to <see cref="IStrategyContext.Components"/>.</summary>
    protected IStrategyComponentProvider Components => Context.Components;
    /// <summary>Shortcut to <see cref="IStrategyContext.Chart"/>.</summary>
    protected IStrategyChartApi Chart => Context.Chart;
    /// <summary>Shortcut to <see cref="IStrategyContext.State"/>.</summary>
    protected IStrategyStateStore State => Context.State;
    /// <summary>Shortcut to <see cref="IStrategyContext.Notify"/>.</summary>
    protected IStrategyNotifyApi Notify => Context.Notify;

    /// <inheritdoc />
    public abstract StrategyMetadata Metadata { get; }

    /// <inheritdoc />
    public void Initialize(IStrategyContext context)
    {
        Context = context ?? throw new ArgumentNullException(nameof(context));
        OnInit();
    }

    /// <summary>Optional initialization hook invoked right after <see cref="Context"/> is bound.</summary>
    protected virtual void OnInit() { }

    /// <inheritdoc />
    public virtual void OnWarmupCompleted() { }

    /// <inheritdoc />
    public virtual void Reset() => OnReset();

    /// <summary>Optional hook invoked during <see cref="Reset"/> between backtest or optimization passes.</summary>
    protected virtual void OnReset() { }

    /// <inheritdoc />
    public abstract void OnBar(in StrategyBarInput input);

    /// <inheritdoc />
    public virtual void OnTick(in StrategyTickInput tick) { }

    /// <inheritdoc />
    public virtual void OnOrderEvent(in StrategyOrderEvent orderEvent) { }

    /// <inheritdoc />
    public virtual void OnPositionEvent(in StrategyPositionEvent positionEvent) { }

    /// <inheritdoc />
    public virtual void OnAccountEvent(in StrategyAccountEvent accountEvent) { }

    /// <inheritdoc />
    public virtual void OnTradeEvent(in StrategyUserTradeEvent tradeEvent) { }

    /// <inheritdoc />
    public virtual void OnUserDataConnectionChanged(in StrategyUserDataConnectionEvent connectionEvent) { }

    /// <inheritdoc />
    public virtual void OnFundingEvent(in StrategyFundingEvent fundingEvent) { }

    /// <inheritdoc />
    public virtual void OnTimer(DateTimeOffset utcNow) { }

    /// <inheritdoc />
    public virtual void OnParametersUpdated(ParameterValueBag updatedParameters) { }

    /// <inheritdoc />
    public virtual void OnStop(string reason) { }

    /// <summary>Releases managed and unmanaged resources owned by this strategy.</summary>
    protected virtual void Dispose(bool disposing) { }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }
}
