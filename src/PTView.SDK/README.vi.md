# PTView.SDK — Bộ Công Cụ Phát Triển Chỉ Báo, Chiến Lược & Plugin

[![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4)](https://dotnet.microsoft.com/)
[![Version: 0.4.0](https://img.shields.io/badge/SDK-0.4.0%20Stable-2962FF)](https://github.com/vntradesoft/ptview-sdk)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](https://opensource.org/licenses/MIT)

`PTView.SDK` (**v0.4.0 Stable**) là thư viện hợp đồng (contract library) chính thức, **hoàn toàn không phụ thuộc bên ngoài (zero-dependency)** trên `.NET 10`, dùng để phát triển **Chỉ báo phân tích kỹ thuật (Indicators)**, **Chiến lược giao dịch định lượng (Trading Strategies — SDK v3)**, **Các khối Lego lắp ghép (Composable Blocks)**, **Webhook Formatters** và plugin cô lập cho **PtView Workstation**.

> [!NOTE]
> [English version of this document is available at README.md](README.md).

---

## Liên Kết Hệ Sinh Thái
- **Bản phát hành Workstation (Cài đặt & Portable)**: [github.com/vntradesoft/ptview-releases](https://github.com/vntradesoft/ptview-releases)
- **Repository SDK & Dự án Mẫu**: [github.com/vntradesoft/ptview-sdk](https://github.com/vntradesoft/ptview-sdk)
- **Cổng Tài Liệu Trực Tuyến**: [docs.ptview.app](https://docs.ptview.app)

---

## Tính Năng Cốt Lõi
- **Zero Phụ Thuộc (Zero External Dependencies)**: Hợp đồng C# thuần túy trên `.NET 10`, không phụ thuộc WPF, WebView2 hay thư viện sàn.
- **Chỉ Báo Kỹ Thuật (`PTView.SDK.Indicators`)**: Tính toán từng nến tối ưu (`IndicatorBase`, `IIndicator`, `IIndicatorBuffer`), hỗ trợ chỉ báo con, bảng màu động và tô vùng (Fills).
- **Chiến Lược Định Lượng (`PTView.SDK.Strategies`)**: `StrategyBase` & `ITradingStrategy` chống nhìn trước tương lai tuyệt đối với **9 bề mặt `IStrategyContext`** (`Portfolio`, `Orders`, `Market`, `Data` đa khung/đa mã, `Indicators`, `Components` / `IStrategyComponentProvider`, `Chart`, `State`, `Notify` + Telegram đa bot 24/7) cùng đầy đủ sự kiện tài khoản đa sàn (`OnOrderEvent`, `OnPositionEvent`, `OnAccountEvent`, `OnTradeEvent`, `OnUserDataConnectionChanged`, `OnFundingEvent`).
- **Siêu Dữ Liệu Thống Nhất (`PTView.SDK.Metadata`)**: `ParameterSchema` & `ParameterDescriptor` bất biến tự động sinh giao diện cài đặt, quy tắc ẩn/hiện động, migration schema và miền tối ưu hóa Grid/Walk-Forward.
- **Khối Lắp Ghép & Webhook**: Mở rộng trực tiếp `ISignalSource`, `IPositionSizingModel`, `IRiskBracketModel`, `IRegimeFilter`, và `IWebhookPayloadFormatter` — khởi tạo độc lập theo từng phiên qua `Context.Components`.
- **Cô Lập An Toàn, Kiểm Tra ABI & Hot-Reload Toàn Cục**: Hỗ trợ manifest `plugin.json` v2, kiểm tra ABI nhị phân lúc nạp (`PluginSdkAbiValidator`), chạy sandbox ngoài tiến trình (`PTView.PluginWorker`), tự động nạp lại kèm vẽ lại biểu đồ và tự động nạp thẳng file `.dll`.

---

## Hướng Dẫn Nhanh 1: Tạo Custom Indicator

### 1. Tạo Dự Án Class Library .NET 10
```powershell
dotnet new classlib -n MyCustomPlugins -f net10.0
cd MyCustomPlugins
dotnet add package PTView.SDK
```

### 2. Triển Khai `IndicatorBase`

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
        description: "Tính toán đường trung bình động số học của giá đóng cửa qua N chu kỳ.",
        type: IndicatorType.Overlay,
        parameters:
        [
            new IndicatorParameter(ParamPeriod, "Period", typeof(int), 14, "Số nến chu kỳ tính toán.", minValue: 1, maxValue: 500)
        ],
        plots:
        [
            new IndicatorPlot(PlotSma, "Đường SMA", PlotStyle.Line, ColorRgba.PtBlue, lineWidth: 2)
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

## Hướng Dẫn Nhanh 2: Tạo Chiến Lược Giao Dịch (`StrategyBase`)

Viết một lần và chạy đồng nhất trên cả **Strategy Lab** (Backtest, Tối ưu hóa, Monte Carlo, Danh mục) lẫn **Bot Console** (Paper 24/7, Signal Webhook, Testnet/Mainnet):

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
        description: "Chiến lược giao cắt 2 đường EMA tự động vẽ chỉ báo lên đồ thị.",
        schema: new ParameterSchema(1,
        [
            ParameterDescriptor.Int("FastEma", "EMA Nhanh", 20, min: 5, max: 100, group: "Trend", isOptimizable: true),
            ParameterDescriptor.Int("SlowEma", "EMA Chậm", 50, min: 20, max: 250, group: "Trend", isOptimizable: true),
            ParameterDescriptor.Double("RiskPercent", "Rủi Ro Mỗi Lệnh", 1.0, min: 0.25, max: 5.0, unit: "%", group: "Risk")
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
            Notify.Info($"Mở vị thế Long @ {close:N2}", title: "Signal");
        }
        else if (Portfolio.HasOpenPosition && _fastEma.CrossesBelow(_slowEma))
        {
            Orders.ClosePosition(100m, reason: "ReverseCross");
        }
    }
}
```

---

## Đóng Gói & Triển Khai Plugin

Tạo file manifest `plugin.json` (schema v2) đặt cùng thư mục với file `.dll` sau khi biên dịch:

```json
{
  "schemaVersion": 2,
  "id": "com.mycompany.tradingpack",
  "name": "Custom Trading Pack",
  "version": "1.0.0",
  "minSdkVersion": "0.4.0",
  "description": "Bộ chỉ báo và chiến lược tùy biến cho PtView Workstation",
  "author": "Trader Dev",
  "entryPointDll": "MyCustomPlugins.dll"
}
```

Triển khai `IPTViewPlugin` để đăng ký đồng thời Chỉ báo, Chiến lược, Khối Lego và Webhook Formatter trong cùng một file `.dll`:

```csharp
using PTView.SDK.Plugins;

namespace MyCustomPlugins;

public sealed class MyTradingPackPlugin : IPTViewPlugin
{
    public PluginMetadata Metadata { get; } = new(
        Id: "com.mycompany.tradingpack",
        Name: "Custom Trading Pack",
        Version: new Version(1, 0, 0),
        Description: "Bộ chỉ báo và chiến lược tùy biến",
        Author: "Trader Dev",
        IsBuiltIn: false);

    public Task InitializeAsync(IPluginContext context, CancellationToken ct = default)
    {
        context.RegisterIndicator<CustomSimpleMovingAverage>();
        context.RegisterStrategy<EmaCrossoverStrategy>();
        context.LogInfo("Đã đăng ký CustomSimpleMovingAverage và EmaCrossoverStrategy.");
        return Task.CompletedTask;
    }

    public Task StartAsync(CancellationToken ct = default) => Task.CompletedTask;
    public Task StopAsync(CancellationToken ct = default) => Task.CompletedTask;
    public void Dispose() { }
}
```

Sao chép thư mục chứa file `.dll` và `plugin.json` vào `%LocalAppData%\PTView\Plugins\<PluginId>\`, hoặc cài trực tiếp qua **Strategy Lab → Tab 5 (Plugin) → Cài .DLL / Cài Thư Mục**.

Xem đầy đủ hướng dẫn và bảng tra cứu API tại **[docs.ptview.app](https://docs.ptview.app)**.
