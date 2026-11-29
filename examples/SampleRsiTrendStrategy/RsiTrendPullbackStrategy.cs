using PTView.SDK.Metadata;
using PTView.SDK.Models;
using PTView.SDK.Strategies;

namespace SampleRsiTrendStrategy;

/// <summary>
/// External PTView.SDK v3 sample strategy:
/// - Trend filter: Fast EMA > Slow EMA (Long) / Fast EMA &lt; Slow EMA (Short), plus optional zero-lookahead Higher Timeframe filter.
/// - Entry trigger: RSI pullback and rebound across threshold.
/// - Risk management: ATR-based Stop Loss &amp; Take Profit with automatic Breakeven at 1.0R.
/// </summary>
public sealed class RsiTrendPullbackStrategy : StrategyBase
{
    private IStrategyIndicatorHandle? _fastEma;
    private IStrategyIndicatorHandle? _slowEma;
    private IStrategyIndicatorHandle? _rsi;
    private IStrategyIndicatorHandle? _atr;
    private IStrategySeriesHandle? _htfSeries;

    private double _rsiPullbackThreshold = 42.0;
    private decimal _atrStopMult = 1.8m;
    private decimal _rewardRiskRatio = 2.2m;
    private double _riskPercent = 1.0;
    private bool _enableHtfFilter = true;
    private bool _allowShorts = true;

    public override StrategyMetadata Metadata { get; } = new(
        id: "example.strategy.rsi_trend_pullback",
        name: "RSI Trend Pullback (External SDK v3)",
        shortName: "RSI Pullback",
        description: "External sample plugin: Dual EMA trend + RSI pullback rebound + optional zero-lookahead HTF filter + ATR SL/TP with auto-breakeven.",
        schema: new ParameterSchema(
            schemaVersion: 1,
            parameters:
            [
                ParameterDescriptor.Int(
                    key: "FastEma",
                    displayName: "Fast EMA Period",
                    defaultValue: 20,
                    min: 5,
                    max: 100,
                    step: 1,
                    group: "Trend",
                    description: "Fast exponential moving average for short-term trend direction.",
                    isOptimizable: true,
                    optimizationHint: new ParameterOptimizationHint(10, 40, 5)),

                ParameterDescriptor.Int(
                    key: "SlowEma",
                    displayName: "Slow EMA Period",
                    defaultValue: 50,
                    min: 20,
                    max: 250,
                    step: 1,
                    group: "Trend",
                    description: "Slow exponential moving average defining macro trend bias.",
                    isOptimizable: true,
                    optimizationHint: new ParameterOptimizationHint(40, 120, 10)),

                ParameterDescriptor.Int(
                    key: "RsiPeriod",
                    displayName: "RSI Length",
                    defaultValue: 14,
                    min: 5,
                    max: 30,
                    step: 1,
                    group: "Momentum",
                    description: "Lookback length for the Relative Strength Index pullback oscillator."),

                ParameterDescriptor.Double(
                    key: "RsiPullbackThreshold",
                    displayName: "RSI Pullback Level",
                    defaultValue: 45.0,
                    min: 20.0,
                    max: 60.0,
                    step: 1.0,
                    group: "Momentum",
                    description: "Long triggers when RSI dips below this level and rebounds upward (mirrored for Shorts)."),

                ParameterDescriptor.Double(
                    key: "AtrStopMultiplier",
                    displayName: "ATR Stop Multiplier",
                    defaultValue: 1.8,
                    min: 0.5,
                    max: 5.0,
                    step: 0.1,
                    group: "Risk",
                    unit: "x ATR",
                    description: "Stop-loss distance expressed in multiples of ATR(14)."),

                ParameterDescriptor.Double(
                    key: "RewardRiskRatio",
                    displayName: "Reward / Risk Ratio",
                    defaultValue: 2.2,
                    min: 1.0,
                    max: 6.0,
                    step: 0.2,
                    group: "Risk",
                    unit: "R",
                    description: "Take-profit target multiple relative to initial stop-loss risk."),

                ParameterDescriptor.Double(
                    key: "RiskPercent",
                    displayName: "Risk Per Trade",
                    defaultValue: 1.0,
                    min: 0.25,
                    max: 5.0,
                    step: 0.25,
                    group: "Risk",
                    unit: "%",
                    description: "Percentage of account equity risked per position."),

                ParameterDescriptor.Bool(
                    key: "AllowShorts",
                    displayName: "Enable Short Trades",
                    defaultValue: true,
                    group: "Filter",
                    description: "Allow counter-side short entries during confirmed downtrends."),

                ParameterDescriptor.Bool(
                    key: "EnableHtfFilter",
                    displayName: "Higher-TF Trend Filter",
                    defaultValue: true,
                    group: "Filter",
                    description: "Require closed higher-timeframe candles to confirm trend direction."),

                ParameterDescriptor.TimeFrame(
                    "HigherTimeFrame",
                    "Higher Timeframe",
                    "4h",
                    group: "Filter",
                    description: "Zero-lookahead higher timeframe used when Higher-TF Trend Filter is enabled.",
                    visibilityRule: new ParameterVisibilityRule("EnableHtfFilter", ["true"]))
            ]),
        version: "1.0.0",
        author: "PTView SDK Samples");

    protected override void OnInit()
    {
        int fast = Context.Parameters.GetInt("FastEma", 20);
        int slow = Context.Parameters.GetInt("SlowEma", 50);
        int rsiPeriod = Context.Parameters.GetInt("RsiPeriod", 14);
        _rsiPullbackThreshold = Context.Parameters.GetDouble("RsiPullbackThreshold", 45.0);
        _atrStopMult = (decimal)Context.Parameters.GetDouble("AtrStopMultiplier", 1.8);
        _rewardRiskRatio = (decimal)Context.Parameters.GetDouble("RewardRiskRatio", 2.2);
        _riskPercent = Context.Parameters.GetDouble("RiskPercent", 1.0);
        _allowShorts = Context.Parameters.GetBool("AllowShorts", true);
        _enableHtfFilter = Context.Parameters.GetBool("EnableHtfFilter", true);
        string htfCode = Context.Parameters.GetString("HigherTimeFrame", "4h");

        _fastEma = Indicators
            .Create("EMA", ParameterValueBag.FromPairs(("Period", fast)))
            .PlotOnChart(colorHex: "#38BDF8", pane: StrategyPlotPane.PriceOverlay, customLabel: $"EMA({fast})");

        _slowEma = Indicators
            .Create("EMA", ParameterValueBag.FromPairs(("Period", slow)))
            .PlotOnChart(colorHex: "#F59E0B", pane: StrategyPlotPane.PriceOverlay, customLabel: $"EMA({slow})");

        _rsi = Indicators
            .Create("RSI", ParameterValueBag.FromPairs(("Period", rsiPeriod)))
            .PlotOnChart(colorHex: "#A855F7", pane: null, customLabel: $"RSI({rsiPeriod})");

        _atr = Indicators
            .Create("ATR", ParameterValueBag.FromPairs(("Period", 14)));

        _htfSeries = _enableHtfFilter
            ? Data.RequestSeries(htfCode)
            : null;
    }

    public override void OnWarmupCompleted()
    {
        State.Set("SignalsCount", 0);
        Notify.Alert("Sample Plugin Ready", $"RSI Trend Pullback initialized on {Market.Exchange}:{Market.Symbol} ({Market.PrimaryTimeFrame.Code}).");
    }

    public override void OnBar(in StrategyBarInput input)
    {
        if (_fastEma is not { IsReady: true } ||
            _slowEma is not { IsReady: true } ||
            _rsi is not { IsReady: true } ||
            _atr is not { IsReady: true })
        {
            return;
        }

        if (!_fastEma.TryGetValue(0, 0, out double fastNow) ||
            !_slowEma.TryGetValue(0, 0, out double slowNow) ||
            !_rsi.TryGetValue(0, 0, out double rsiNow) ||
            !_rsi.TryGetValue(0, 1, out double rsiPrev) ||
            !_atr.TryGetValue(0, 0, out double atrVal) ||
            atrVal <= 0.0)
        {
            return;
        }

        if (Context.Portfolio.HasOpenPosition)
            return;

        bool htfLongOk = true;
        bool htfShortOk = true;
        if (_enableHtfFilter && _htfSeries is { AvailableBars: >= 2 })
        {
            var htfLast = _htfSeries.GetCandle(0);
            var htfPrev = _htfSeries.GetCandle(1);
            htfLongOk = htfLast.Close >= htfPrev.Close;
            htfShortOk = htfLast.Close <= htfPrev.Close;
        }

        decimal close = input.CurrentBar.Close;
        decimal atr = (decimal)atrVal;
        decimal slDist = Math.Max(close * 0.003m, atr * _atrStopMult);
        decimal tpDist = slDist * _rewardRiskRatio;

        bool uptrend = fastNow > slowNow && htfLongOk;
        bool downtrend = fastNow < slowNow && htfShortOk;

        // Long pullback rebound
        if (uptrend && rsiPrev <= _rsiPullbackThreshold && rsiNow > _rsiPullbackThreshold)
        {
            decimal sl = Math.Max(0.0001m, close - slDist);
            decimal tp = close + tpDist;

            Context.Orders.PlaceOrder(new StrategyOrderRequest(
                Side: StrategySignalSide.Long,
                Type: StrategyOrderType.Market,
                RiskPercent: _riskPercent,
                StopLossPrice: sl,
                TakeProfitPrice: tp,
                AutoBreakevenAtR: 1.0m,
                SetupTag: "RsiPullback_Long"));

            int count = State.TryGet<int>("SignalsCount", out var prev) ? prev + 1 : 1;
            State.Set("SignalsCount", count);
            Chart.DrawMarker(input.CurrentBar.OpenTimeMs, close, $"L#{count}", StrategyMarkerKind.ArrowUp, "#10B981");
            Notify.Info($"Long signal #{count} @ {close:N2} (RSI {rsiPrev:F1}->{rsiNow:F1}, SL {sl:N2}, TP {tp:N2})", title: "LongSignal");
        }
        // Short pullback rejection
        else if (_allowShorts && downtrend && rsiPrev >= (100.0 - _rsiPullbackThreshold) && rsiNow < (100.0 - _rsiPullbackThreshold))
        {
            decimal sl = close + slDist;
            decimal tp = Math.Max(0.0001m, close - tpDist);

            Orders.PlaceOrder(new StrategyOrderRequest(
                Side: StrategySignalSide.Short,
                Type: StrategyOrderType.Market,
                RiskPercent: _riskPercent,
                StopLossPrice: sl,
                TakeProfitPrice: tp,
                AutoBreakevenAtR: 1.0m,
                SetupTag: "RsiPullback_Short"));

            int count = State.TryGet<int>("SignalsCount", out var prev) ? prev + 1 : 1;
            State.Set("SignalsCount", count);
            Chart.DrawMarker(input.CurrentBar.OpenTimeMs, close, $"S#{count}", StrategyMarkerKind.ArrowDown, "#EF4444");
            Notify.Info($"Short signal #{count} @ {close:N2} (RSI {rsiPrev:F1}->{rsiNow:F1}, SL {sl:N2}, TP {tp:N2})", title: "ShortSignal");
        }
    }

    public override void OnStop(string reason)
    {
        int totalSignals = State.TryGet<int>("SignalsCount", out var c) ? c : 0;
        Notify.Info($"Stopped ({reason}) — total signals emitted: {totalSignals}.", title: "Stopped");
    }
}
