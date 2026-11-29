# PTView.SDK — Indicator, Strategy & Plugin Development Kit

[![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4)](https://dotnet.microsoft.com/)
[![Version: 0.3.0](https://img.shields.io/badge/SDK-0.3.0%20Stable-2962FF)](https://github.com/vntradesoft/ptview-sdk)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](https://opensource.org/licenses/MIT)

`PTView.SDK` (**v0.3.0 Stable**) is the official, **zero-dependency** `.NET 10` contract library for developing high-performance **Technical Indicators**, **Quantitative Trading Strategies (SDK v3)**, **Composable Lego Blocks**, **Webhook Formatters**, and isolated plugins for **PtView Workstation**.

> [!NOTE]
> [Bản dịch Tiếng Việt của tài liệu này có sẵn tại README.vi.md](README.vi.md).

---

## Ecosystem Links
- **Workstation Releases (Setup & Portable)**: [github.com/vntradesoft/ptview-releases](https://github.com/vntradesoft/ptview-releases)
- **Public SDK Repository & Samples**: [github.com/vntradesoft/ptview-sdk](https://github.com/vntradesoft/ptview-sdk)
- **Official Documentation Portal**: [docs.ptview.app](https://docs.ptview.app)

---

## Key Capabilities
- **Zero External Dependencies**: Pure C# contracts targeting `.NET 10` — no dependencies on WPF, WebView2, or exchange SDKs.
- **Technical Indicators (`PTView.SDK.Indicators`)**: Incremental bar-by-bar calculation (`IndicatorBase`, `IIndicator`, `IIndicatorBuffer`), child indicators, dynamic color palettes, and shaded fills.
- **Quantitative Strategies (`PTView.SDK.Strategies`)**: Deterministic zero-lookahead `StrategyBase` & `ITradingStrategy` with **9 modular `IStrategyContext` surfaces** (`Portfolio`, `Orders`, `Market`, `Data` MTF/Cross-Symbol, `Indicators`, `Components` / `IStrategyComponentProvider`, `Chart`, `State`, `Notify` + 24/7 Multi-Bot Telegram) and multi-exchange user-data callbacks (`OnOrderEvent`, `OnPositionEvent`, `OnAccountEvent`, `OnTradeEvent`, `OnUserDataConnectionChanged`, `OnFundingEvent`).
- **Unified Metadata (`PTView.SDK.Metadata`)**: Immutable `ParameterSchema` & `ParameterDescriptor` that auto-generate UI cards, conditional visibility, schema migrations, and Grid/Walk-Forward optimization bounds.
- **Composable Lego Blocks & Webhooks**: Extensible `ISignalSource`, `IPositionSizingModel`, `IRiskBracketModel`, `IRegimeFilter`, and `IWebhookPayloadFormatter` — instantiable per-run via `Context.Components`.
- **Safe Plugin Isolation, ABI Verification & Global Hot-Reload**: Supports `plugin.json` v2 manifests, load-time PE ABI validation (`PluginSdkAbiValidator`), out-of-process sandboxing (`PTView.PluginWorker`), global hot-reload with live chart repaint, and standalone `.dll` auto-discovery.

---

## Quickstart 1: Creating a Custom Indicator

### 1. Create a .NET 10 Class Library
```powershell
dotnet new classlib -n MyCustomPlugins -f net10.0
cd MyCustomPlugins
dotnet add package PTView.SDK
```

### 2. Implement `IndicatorBase`

```csharp
using PTView.SDK.Indicators;
using PTView.SDK.Models;

namespace MyCustomPlugins;

public sealed class CustomSimpleMovingAverage : IndicatorBase
{
    public const string Id = "MyCustom.SMA";
    public const string PlotSma = "sma";
    public const string ParamPeriod = "Period";

    private int _period = 14;
    private IIndicatorBuffer? _smaBuffer;

    public override IndicatorMetadata Metadata { get; } = IndicatorMetadata.Create(
        id: Id,
        name: "Custom Simple Moving Average",
        shortName: "CSMA",
        description: "Calculates the arithmetic moving average of close prices over N periods.",
        type: IndicatorType.Overlay,
        parameters:
        [
            new IndicatorParameter(ParamPeriod, "Period", typeof(int), 14, "Lookback period in bars.", minValue: 1, maxValue: 500)
        ],
        plots:
        [
            new IndicatorPlot(PlotSma, "SMA Line", PlotStyle.Line, ColorRgba.PtBlue, lineWidth: 2)
        ],
        category: "Trend",
        iconKey: "Icon.LineChart");

    protected override void OnInit()
    {
        _period = GetParam(ParamPeriod, 14);
        _smaBuffer = GetPlotBuffer(PlotSma);
    }

    public override void Calculate(IndicatorInput input)
    {
        if (_smaBuffer == null)
            return;

        int index = input.CurrentIndex;
        if (index < _period - 1)
        {
            _smaBuffer.SetValue(index, null);
            return;
        }

        double sum = 0.0;
        for (int i = index - _period + 1; i <= index; i++)
        {
            sum += (double)input.Candles[i].Close;
        }

        _smaBuffer.SetValue(index, sum / _period);
    }
}
```

---

## Quickstart 2: Creating a Trading Strategy (`StrategyBase`)

Write once and run identically across **Strategy Lab** (Backtest, Optimization, Monte Carlo, Portfolio) and **Bot Console** (24/7 Paper, Signal Webhook, Exchange Testnet/Mainnet):

```csharp
using PTView.SDK.Metadata;
using PTView.SDK.Strategies;

namespace MyCustomPlugins;

public sealed class EmaCrossoverStrategy : StrategyBase
{
    private IStrategyIndicatorHandle? _fastEma;
    private IStrategyIndicatorHandle? _slowEma;

    public override StrategyMetadata Metadata { get; } = new(
        id: "mycustom.strategy.ema_cross",
        name: "EMA Crossover Strategy",
        shortName: "EMA Cross",
        description: "Deterministic dual-EMA trend crossover with automatic chart plotting.",
        schema: new ParameterSchema(1,
        [
            ParameterDescriptor.Int("FastEma", "Fast EMA", 20, min: 5, max: 100, group: "Trend", isOptimizable: true),
            ParameterDescriptor.Int("SlowEma", "Slow EMA", 50, min: 20, max: 250, group: "Trend", isOptimizable: true),
            ParameterDescriptor.Double("RiskPercent", "Risk Per Trade", 1.0, min: 0.25, max: 5.0, unit: "%", group: "Risk")
        ]),
        version: "1.0.0",
        author: "Trader Dev");

    protected override void OnInit()
    {
        int fast = Params.GetInt("FastEma", 20);
        int slow = Params.GetInt("SlowEma", 50);

        _fastEma = Indicators.Create("EMA", ParameterValueBag.FromPairs(("Period", fast)))
            .PlotOnChart("#38BDF8", StrategyPlotPane.PriceOverlay, $"EMA({fast})");
        _slowEma = Indicators.Create("EMA", ParameterValueBag.FromPairs(("Period", slow)))
            .PlotOnChart("#F59E0B", StrategyPlotPane.PriceOverlay, $"EMA({slow})");
    }

    public override void OnBar(in StrategyBarInput input)
    {
        if (_fastEma is not { IsReady: true } || _slowEma is not { IsReady: true })
            return;

        if (!Portfolio.HasOpenPosition && _fastEma.CrossesAbove(_slowEma))
        {
            decimal close = input.CurrentBar.Close;
            Orders.PlaceOrder(new StrategyOrderRequest(
                Side: StrategySignalSide.Long,
                Type: StrategyOrderType.Market,
                RiskPercent: Params.GetDouble("RiskPercent", 1.0),
                StopLossPrice: close * 0.98m,
                TakeProfitPrice: close * 1.04m,
                SetupTag: "EmaCross_Long"));
            Notify.Info($"Entered Long @ {close:N2}", title: "Signal");
        }
        else if (Portfolio.HasOpenPosition && _fastEma.CrossesBelow(_slowEma))
        {
            Orders.ClosePosition(100m, reason: "ReverseCross");
        }
    }
}
```

---

## Packaging & Deploying a Plugin

Create a `plugin.json` (schema v2) manifest alongside your compiled `.dll`:

```json
{
  "schemaVersion": 2,
  "id": "com.mycompany.tradingpack",
  "name": "Custom Trading Pack",
  "version": "1.0.0",
  "minSdkVersion": "0.3.0",
  "description": "Custom indicators and strategies for PtView Workstation",
  "author": "Trader Dev",
  "entryPointDll": "MyCustomPlugins.dll"
}
```

Implement `IPTViewPlugin` to register Indicators, Strategies, Composable Blocks, and Webhook Formatters from one assembly:

```csharp
using PTView.SDK.Plugins;

namespace MyCustomPlugins;

public sealed class MyTradingPackPlugin : IPTViewPlugin
{
    public PluginMetadata Metadata { get; } = new(
        Id: "com.mycompany.tradingpack",
        Name: "Custom Trading Pack",
        Version: new Version(1, 0, 0),
        Description: "Custom indicators and strategies",
        Author: "Trader Dev",
        IsBuiltIn: false);

    public Task InitializeAsync(IPluginContext context, CancellationToken ct = default)
    {
        context.RegisterIndicator<CustomSimpleMovingAverage>();
        context.RegisterStrategy<EmaCrossoverStrategy>();
        context.LogInfo("Registered CustomSimpleMovingAverage and EmaCrossoverStrategy.");
        return Task.CompletedTask;
    }

    public Task StartAsync(CancellationToken ct = default) => Task.CompletedTask;
    public Task StopAsync(CancellationToken ct = default) => Task.CompletedTask;
    public void Dispose() { }
}
```

Deploy the folder containing your compiled `.dll` and `plugin.json` to `%LocalAppData%\PTView\Plugins\<PluginId>\`, or install directly via **Strategy Lab → Tab 5 (Plugins) → Install .DLL / Install Folder**.

For complete guides and full API Reference, visit **[docs.ptview.app](https://docs.ptview.app)**.
