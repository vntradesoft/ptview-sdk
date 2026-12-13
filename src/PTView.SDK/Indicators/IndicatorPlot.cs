using PTView.SDK.Metadata;
using PTView.SDK.Models;

namespace PTView.SDK.Indicators;

/// <summary>
/// Defines a visual plot series produced by an indicator (e.g., 'Signal Line', 'Histogram', 'Upper Band'),
/// enriched with semantic role and value scale metadata for Strategy Lab, Screener, Alerts, and AI Copilot.
/// </summary>
public sealed class IndicatorPlot
{
    /// <summary>Unique identifier of the plot within the indicator (matches its output buffer ID).</summary>
    public string Id { get; }

    /// <summary>Human-readable display name shown in legends and settings dialogs.</summary>
    public string DisplayName { get; }

    /// <summary>Visual rendering style of the plot (line, histogram, points, area, or columns).</summary>
    public PlotStyle Style { get; }

    /// <summary>Default RGBA color used to render the plot.</summary>
    public ColorRgba Color { get; set; }

    /// <summary>Stroke thickness in device-independent pixels.</summary>
    public int LineWidth { get; set; }

    /// <summary>
    /// Optional buffer identifier that supplies per-bar color indices for dynamic segment coloring.
    /// </summary>
    public string? ColorIndexPlotId { get; set; }

    /// <summary>
    /// Optional color palette mapping integer color indices (0, 1, 2...) to colors.
    /// </summary>
    public IReadOnlyDictionary<int, ColorRgba>? ColorPalette { get; set; }

    /// <summary>
    /// Optional semantic role (inferred automatically when left null).
    /// </summary>
    public PlotSemanticRole? SemanticRole { get; init; }

    /// <summary>
    /// Optional numerical scale domain (inferred automatically from parent <see cref="IndicatorMetadata"/> when left null).
    /// </summary>
    public PlotValueScale? ValueScale { get; init; }

    /// <summary>
    /// Initializes a new <see cref="IndicatorPlot"/> definition.
    /// </summary>
    public IndicatorPlot(
        string id,
        string displayName,
        PlotStyle style = PlotStyle.Line,
        ColorRgba? color = null,
        int lineWidth = 2,
        string? colorIndexPlotId = null,
        IReadOnlyDictionary<int, ColorRgba>? colorPalette = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);

        Id = id;
        DisplayName = displayName;
        Style = style;
        Color = color ?? ColorRgba.Blue;
        LineWidth = lineWidth;
        ColorIndexPlotId = colorIndexPlotId;
        ColorPalette = colorPalette;
    }

    /// <summary>
    /// Projects this plot definition into a serializable <see cref="PlotDescriptor"/> with inferred semantic role and scale.
    /// </summary>
    public PlotDescriptor ToDescriptor(
        IndicatorType parentType,
        double? parentMin = null,
        double? parentMax = null,
        IReadOnlyList<double>? guideLevels = null,
        int plotIndex = 0)
    {
        PlotSemanticRole role = SemanticRole ?? InferSemanticRole(Id, DisplayName, Style, plotIndex);
        PlotValueScale scale = ValueScale ?? InferValueScale(parentType, parentMin, parentMax, role);

        return new PlotDescriptor(
            Id: Id,
            DisplayName: DisplayName,
            Style: Style,
            DefaultColorHex: Color.ToHexString(),
            LineWidth: LineWidth,
            Role: role,
            ValueScale: scale,
            ReferenceLevels: guideLevels);
    }

    private static PlotSemanticRole InferSemanticRole(string id, string displayName, PlotStyle style, int plotIndex)
    {
        string key = $"{id} {displayName}";
        if (style == PlotStyle.Histogram || key.Contains("hist", StringComparison.OrdinalIgnoreCase))
            return PlotSemanticRole.Histogram;
        if (key.Contains("upper", StringComparison.OrdinalIgnoreCase))
            return PlotSemanticRole.UpperBand;
        if (key.Contains("lower", StringComparison.OrdinalIgnoreCase))
            return PlotSemanticRole.LowerBand;
        if (key.Contains("middle", StringComparison.OrdinalIgnoreCase) || key.Contains("basis", StringComparison.OrdinalIgnoreCase))
            return PlotSemanticRole.MiddleBand;
        if (key.Contains("signal", StringComparison.OrdinalIgnoreCase) || string.Equals(id, "d", StringComparison.OrdinalIgnoreCase))
            return PlotSemanticRole.Signal;
        if (key.Contains("direction", StringComparison.OrdinalIgnoreCase) || key.Contains("trend_dir", StringComparison.OrdinalIgnoreCase))
            return PlotSemanticRole.DirectionState;

        return plotIndex == 0 ? PlotSemanticRole.Primary : PlotSemanticRole.Auxiliary;
    }

    private static PlotValueScale InferValueScale(
        IndicatorType parentType,
        double? parentMin,
        double? parentMax,
        PlotSemanticRole role)
    {
        if (role == PlotSemanticRole.DirectionState)
            return PlotValueScale.DiscreteState;
        if (parentType == IndicatorType.Overlay)
            return PlotValueScale.PriceOverlay;
        if (parentMin is >= -0.001 and <= 0.001 && parentMax is >= 99.9 and <= 100.1)
            return PlotValueScale.Bounded_0_100;
        if (parentMin is >= -100.1 and <= -99.9 && parentMax is >= -0.001 and <= 0.001)
            return PlotValueScale.Bounded_Neg100_0;
        if (parentMin is >= -100.1 and <= -99.9 && parentMax is >= 99.9 and <= 100.1)
            return PlotValueScale.Bounded_Neg100_100;

        return PlotValueScale.Unbounded;
    }
}
