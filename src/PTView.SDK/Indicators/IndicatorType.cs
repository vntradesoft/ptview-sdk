namespace PTView.SDK.Indicators;

/// <summary>
/// Specifies whether an indicator renders directly on the main price chart or in a separate pane below.
/// </summary>
public enum IndicatorType
{
    /// <summary>
    /// Renders overlaid directly onto the main price scale (e.g., Moving Averages, Bollinger Bands, Parabolic SAR).
    /// </summary>
    Overlay = 0,

    /// <summary>
    /// Renders in a separate sub-chart pane with its own independent scale (e.g., RSI, MACD, Stochastic).
    /// </summary>
    SeparatePane = 1
}

/// <summary>
/// Specifies the visual rendering style of an indicator plot series.
/// </summary>
public enum PlotStyle
{
    /// <summary>Continuous line connecting sequential bar values.</summary>
    Line = 0,
    /// <summary>Vertical bars extending from a zero baseline.</summary>
    Histogram = 1,
    /// <summary>Discrete dots or markers plotted at each bar value.</summary>
    Points = 2,
    /// <summary>Filled region beneath the plotted line.</summary>
    Area = 3,
    /// <summary>Solid vertical columns rendered per bar.</summary>
    Columns = 4
}

