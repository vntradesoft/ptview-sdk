using PTView.SDK.Models;

namespace PTView.SDK.Indicators;

/// <summary>
/// Defines a filled area between two indicator plots (e.g., Ichimoku Kumo cloud, Bollinger Bands channel).
/// </summary>
public sealed class IndicatorFill
{
    /// <summary>Unique identifier of the fill region within the indicator.</summary>
    public string Id { get; }

    /// <summary>Human-readable display name shown in chart settings.</summary>
    public string DisplayName { get; }

    /// <summary>Identifier of the first bounding plot series.</summary>
    public string PlotId1 { get; }

    /// <summary>Identifier of the second bounding plot series.</summary>
    public string PlotId2 { get; }

    /// <summary>Primary (or bullish) fill color used when <see cref="PlotId1"/> &gt;= <see cref="PlotId2"/>.</summary>
    public ColorRgba Color { get; set; }

    /// <summary>
    /// Optional secondary color used when PlotId1 value is less than PlotId2 value
    /// (e.g. bearish Ichimoku cloud where Span A &lt; Span B).
    /// If null, <see cref="Color"/> is used across the entire fill regardless of relative order.
    /// </summary>
    public ColorRgba? BearishColor { get; set; }

    /// <summary>Whether the shaded fill region is currently visible on the chart.</summary>
    public bool IsVisible { get; set; }

    /// <summary>
    /// Initializes a new <see cref="IndicatorFill"/> between two named plots.
    /// </summary>
    public IndicatorFill(
        string id,
        string displayName,
        string plotId1,
        string plotId2,
        ColorRgba color,
        ColorRgba? bearishColor = null,
        bool isVisible = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);
        ArgumentException.ThrowIfNullOrWhiteSpace(plotId1);
        ArgumentException.ThrowIfNullOrWhiteSpace(plotId2);

        Id = id;
        DisplayName = displayName;
        PlotId1 = plotId1;
        PlotId2 = plotId2;
        Color = color;
        BearishColor = bearishColor;
        IsVisible = isVisible;
    }
}
