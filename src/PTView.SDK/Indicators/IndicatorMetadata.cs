using PTView.SDK.Metadata;

namespace PTView.SDK.Indicators;

/// <summary>
/// Static metadata describing an indicator definition, its visual plots, parameters,
/// chart rendering requirements, and v2 semantic/warmup/repaint capabilities.
/// </summary>
/// <param name="Id">Unique indicator identifier.</param>
/// <param name="Name">Human-readable display name.</param>
/// <param name="ShortName">Compact legend abbreviation.</param>
/// <param name="Description">Summary describing what the indicator measures.</param>
/// <param name="Type">Chart placement (<see cref="IndicatorType.Overlay"/> or <see cref="IndicatorType.SeparatePane"/>).</param>
/// <param name="Parameters">Configurable indicator parameters.</param>
/// <param name="Plots">Output plot series definitions.</param>
/// <param name="Category">Catalog category (e.g., Trend, Momentum, Volatility).</param>
/// <param name="MinValue">Optional fixed lower y-axis bound.</param>
/// <param name="MaxValue">Optional fixed upper y-axis bound.</param>
/// <param name="GuideLevels">Optional horizontal reference levels (e.g., 30 and 70 for RSI).</param>
/// <param name="IconKey">Optional UI icon resource key.</param>
/// <param name="Fills">Optional shaded area fills between plot pairs.</param>
public sealed record IndicatorMetadata(
    string Id,
    string Name,
    string ShortName,
    string Description,
    IndicatorType Type,
    IReadOnlyList<IndicatorParameter> Parameters,
    IReadOnlyList<IndicatorPlot> Plots,
    string Category = "Trend",
    double? MinValue = null,
    double? MaxValue = null,
    IReadOnlyList<double>? GuideLevels = null,
    string IconKey = "Icon.IndicatorChart",
    IReadOnlyList<IndicatorFill>? Fills = null)
{
    /// <summary>Read-only collection of shaded area fills between plot pairs.</summary>
    public IReadOnlyList<IndicatorFill> Fills { get; init; } = Fills ?? Array.Empty<IndicatorFill>();

    /// <summary>Semantic version string of the indicator definition.</summary>
    public string Version { get; init; } = "1.0.0";
    /// <summary>Author or organization name.</summary>
    public string Author { get; init; } = "PTView";
    /// <summary>Alternative short lookup aliases (e.g., <c>MA</c>, <c>BB</c>).</summary>
    public IReadOnlyList<string> Aliases { get; init; } = Array.Empty<string>();
    /// <summary>Searchable classification tags.</summary>
    public IReadOnlyList<string> Tags { get; init; } = Array.Empty<string>();
    /// <summary>Optional explicit v2 immutable parameter schema.</summary>
    public ParameterSchema? Schema { get; init; }
    /// <summary>Optional warmup bar calculation policy.</summary>
    public IndicatorWarmupPolicy? WarmupPolicy { get; init; }
    /// <summary>Declared repaint and lookahead behavior.</summary>
    public IndicatorRepaintPolicy RepaintPolicy { get; init; } = IndicatorRepaintPolicy.NonRepaintingClosedBar;
    /// <summary>Optional localization resource key.</summary>
    public string? LocalizationKey { get; init; }

    /// <summary>
    /// Gets the resolved immutable <see cref="ParameterSchema"/> (either explicitly supplied or projected from <see cref="Parameters"/>).
    /// </summary>
    public ParameterSchema ResolvedSchema => Schema ?? ParameterSchema.FromLegacyParameters(Parameters);

    /// <summary>
    /// Creates an immutable <see cref="IndicatorMetadata"/> instance with cloned parameter definitions.
    /// </summary>
    public static IndicatorMetadata Create(
        string id,
        string name,
        string shortName,
        string description,
        IndicatorType type,
        IEnumerable<IndicatorParameter> parameters,
        IEnumerable<IndicatorPlot> plots,
        string category = "Trend",
        double? minValue = null,
        double? maxValue = null,
        IEnumerable<double>? guideLevels = null,
        string iconKey = "Icon.IndicatorChart",
        IEnumerable<IndicatorFill>? fills = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(shortName);

        var paramList = parameters.Select(p => p.Clone()).ToList().AsReadOnly();
        var plotList = plots.ToList().AsReadOnly();

        return new IndicatorMetadata(
            id,
            name,
            shortName,
            description,
            type,
            paramList,
            plotList,
            category,
            minValue,
            maxValue,
            guideLevels?.ToList().AsReadOnly(),
            iconKey,
            fills?.ToList().AsReadOnly());
    }

    /// <summary>
    /// Projects this metadata into a fully serializable <see cref="IndicatorDescriptor"/> for IPC, Strategy Lab, Screener, and MCP/AI.
    /// </summary>
    public IndicatorDescriptor ToDescriptor(string? sourcePluginId = null)
    {
        var schema = ResolvedSchema;
        var plotDescriptors = new PlotDescriptor[Plots.Count];
        for (int i = 0; i < Plots.Count; i++)
        {
            plotDescriptors[i] = Plots[i].ToDescriptor(Type, MinValue, MaxValue, GuideLevels, i);
        }

        var warmup = WarmupPolicy ?? InferDefaultWarmupPolicy(Id);

        return new IndicatorDescriptor(
            Id: Id,
            Name: Name,
            ShortName: ShortName,
            Description: Description,
            Version: Version,
            Author: Author,
            Category: Category,
            Aliases: Aliases,
            Tags: Tags,
            Type: Type,
            Schema: schema,
            Plots: plotDescriptors,
            WarmupPolicy: warmup,
            RepaintPolicy: RepaintPolicy,
            MinValue: MinValue,
            MaxValue: MaxValue,
            GuideLevels: GuideLevels,
            SourcePluginId: sourcePluginId,
            LocalizationKey: LocalizationKey);
    }

    private static IndicatorWarmupPolicy InferDefaultWarmupPolicy(string id)
    {
        if (id.Contains("Fractals", StringComparison.OrdinalIgnoreCase))
            return IndicatorWarmupPolicy.Fixed(5, confirmationLagBars: 2);

        if (id.Contains("EMA", StringComparison.OrdinalIgnoreCase) ||
            id.Contains("RSI", StringComparison.OrdinalIgnoreCase) ||
            id.Contains("MACD", StringComparison.OrdinalIgnoreCase) ||
            id.Contains("ATR", StringComparison.OrdinalIgnoreCase) ||
            id.Contains("ADX", StringComparison.OrdinalIgnoreCase) ||
            id.Contains("SuperTrend", StringComparison.OrdinalIgnoreCase) ||
            id.Contains("AMA", StringComparison.OrdinalIgnoreCase) ||
            id.Contains("Trix", StringComparison.OrdinalIgnoreCase))
        {
            return IndicatorWarmupPolicy.RecursiveSmoothing();
        }

        return IndicatorWarmupPolicy.LinearWindow();
    }
}
