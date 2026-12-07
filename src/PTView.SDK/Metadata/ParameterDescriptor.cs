using System.Globalization;
using System.Text.Json.Serialization;
using PTView.SDK.Indicators;

namespace PTView.SDK.Metadata;

/// <summary>
/// Serializable, platform-independent data kind for component parameters (replacing raw <see cref="Type"/> across IPC, JSON presets, and MCP).
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ParameterValueKind
{
    /// <summary>32-bit signed integer value.</summary>
    Int = 0,
    /// <summary>64-bit IEEE floating-point number.</summary>
    Double = 1,
    /// <summary>High-precision decimal number.</summary>
    Decimal = 2,
    /// <summary>Boolean true/false toggle.</summary>
    Bool = 3,
    /// <summary>Free-form text string.</summary>
    String = 4,
    /// <summary>Discrete selection from predefined <see cref="ParameterOption"/> choices.</summary>
    Enum = 5,
    /// <summary>Chart timeframe code (e.g., <c>15m</c>, <c>4h</c>, <c>1d</c>).</summary>
    TimeFrame = 6,
    /// <summary>Trading pair symbol (e.g., <c>BTCUSDT</c>).</summary>
    Symbol = 7,
    /// <summary>OHLCV price source selector (e.g., Close, HLC3, OHLC4).</summary>
    PriceSource = 8,
    /// <summary>Reference to an indicator output plot identifier.</summary>
    IndicatorPlotRef = 9,
    /// <summary>Hexadecimal color string (e.g., <c>#38BDF8</c>).</summary>
    ColorHex = 10,
    /// <summary>Reference key to an encrypted secret stored in the local vault.</summary>
    SecretRef = 11
}

/// <summary>
/// Selectable choice item for <see cref="ParameterValueKind.Enum"/> or dropdown parameters.
/// </summary>
/// <param name="Value">Serialized canonical value stored in presets and parameter bags.</param>
/// <param name="DisplayName">Human-readable label shown in dropdown menus.</param>
/// <param name="Description">Optional tooltip describing the choice.</param>
/// <param name="LocalizationKey">Optional localization resource key.</param>
public sealed record ParameterOption(
    string Value,
    string DisplayName,
    string? Description = null,
    string? LocalizationKey = null);

/// <summary>
/// Conditional UI visibility predicate evaluated against sibling parameter values in a <see cref="ParameterValueBag"/>.
/// </summary>
/// <param name="DependsOnKey">Key of the sibling parameter that controls visibility.</param>
/// <param name="ExpectedValues">List of values for <paramref name="DependsOnKey"/> that satisfy the rule.</param>
/// <param name="Invert">When <c>true</c>, shows the parameter when the sibling value does NOT match <paramref name="ExpectedValues"/>.</param>
public sealed record ParameterVisibilityRule(
    string DependsOnKey,
    IReadOnlyList<string> ExpectedValues,
    bool Invert = false)
{
    /// <summary>Evaluates whether the dependent parameter should be visible for the supplied runtime values.</summary>
    public bool IsVisible(ParameterValueBag? values)
    {
        if (values is null || string.IsNullOrWhiteSpace(DependsOnKey) || ExpectedValues.Count == 0)
            return true;

        string actual = values.GetString(DependsOnKey, string.Empty);
        bool matched = false;
        for (int i = 0; i < ExpectedValues.Count; i++)
        {
            if (string.Equals(actual, ExpectedValues[i], StringComparison.OrdinalIgnoreCase))
            {
                matched = true;
                break;
            }
        }

        return Invert ? !matched : matched;
    }
}

/// <summary>
/// Recommended search range for automated parameter optimization (Grid Search / Walk-Forward).
/// </summary>
/// <param name="Start">Inclusive lower bound of the optimization sweep.</param>
/// <param name="End">Inclusive upper bound of the optimization sweep.</param>
/// <param name="Step">Increment step between consecutive candidate values.</param>
/// <param name="EnabledByDefault">Whether the optimizer enables this parameter range by default.</param>
public sealed record ParameterOptimizationHint(
    double Start,
    double End,
    double Step,
    bool EnabledByDefault = false);

/// <summary>
/// Immutable, JSON/IPC-serializable definition of a configurable parameter on an Indicator, Strategy, or Execution Module.
/// Strictly decoupled from runtime values (<see cref="ParameterValueBag"/>) to prevent shared-state mutation bugs.
/// </summary>
/// <param name="Key">Unique canonical parameter key.</param>
/// <param name="DisplayName">Human-readable label shown in UI cards.</param>
/// <param name="Kind">Platform-independent parameter value kind.</param>
/// <param name="DefaultRawValue">Default value formatted in invariant string form.</param>
/// <param name="Description">Optional description shown as helper text or tooltip.</param>
/// <param name="LocalizationKey">Optional localization resource key.</param>
/// <param name="Group">Logical UI section group name.</param>
/// <param name="DisplayOrder">Sort order within the group.</param>
/// <param name="Unit">Optional unit suffix (e.g., <c>%</c>, <c>x ATR</c>).</param>
/// <param name="Min">Optional minimum allowed numeric value.</param>
/// <param name="Max">Optional maximum allowed numeric value.</param>
/// <param name="Step">Optional numeric increment step.</param>
/// <param name="Precision">Optional decimal precision for display formatting.</param>
/// <param name="Options">Optional discrete choices for <see cref="ParameterValueKind.Enum"/> parameters.</param>
/// <param name="IsOptimizable">Whether this parameter can be swept during automated optimization.</param>
/// <param name="OptimizationHint">Optional recommended Grid Search / Walk-Forward bounds.</param>
/// <param name="IsHotReloadable">Whether updates can be applied live to a running bot without restart.</param>
/// <param name="AffectsWarmup">Whether this parameter affects required indicator warmup bars.</param>
/// <param name="VisibilityRule">Optional conditional UI visibility predicate.</param>
public sealed record ParameterDescriptor(
    string Key,
    string DisplayName,
    ParameterValueKind Kind,
    string DefaultRawValue,
    string Description = "",
    string? LocalizationKey = null,
    string Group = "General",
    int DisplayOrder = 0,
    string? Unit = null,
    double? Min = null,
    double? Max = null,
    double? Step = null,
    int? Precision = null,
    IReadOnlyList<ParameterOption>? Options = null,
    bool IsOptimizable = false,
    ParameterOptimizationHint? OptimizationHint = null,
    bool IsHotReloadable = true,
    bool AffectsWarmup = false,
    ParameterVisibilityRule? VisibilityRule = null)
{
    /// <summary>Creates an integer <see cref="ParameterDescriptor"/>.</summary>
    public static ParameterDescriptor Int(
        string key,
        string displayName,
        int defaultValue,
        int? min = null,
        int? max = null,
        int step = 1,
        string description = "",
        string group = "Parameters",
        int order = 0,
        string? unit = null,
        bool isOptimizable = true,
        ParameterOptimizationHint? optimizationHint = null,
        bool isHotReloadable = true,
        bool affectsWarmup = true,
        ParameterVisibilityRule? visibilityRule = null,
        string? localizationKey = null) =>
        new(
            Key: key,
            DisplayName: displayName,
            Kind: ParameterValueKind.Int,
            DefaultRawValue: defaultValue.ToString(CultureInfo.InvariantCulture),
            Description: description,
            LocalizationKey: localizationKey,
            Group: group,
            DisplayOrder: order,
            Unit: unit,
            Min: min,
            Max: max,
            Step: step,
            Precision: 0,
            IsOptimizable: isOptimizable,
            OptimizationHint: optimizationHint,
            IsHotReloadable: isHotReloadable,
            AffectsWarmup: affectsWarmup,
            VisibilityRule: visibilityRule);

    /// <summary>Creates a double-precision floating-point <see cref="ParameterDescriptor"/>.</summary>
    public static ParameterDescriptor Double(
        string key,
        string displayName,
        double defaultValue,
        double? min = null,
        double? max = null,
        double step = 0.1,
        int precision = 2,
        string description = "",
        string group = "Parameters",
        int order = 0,
        string? unit = null,
        bool isOptimizable = true,
        ParameterOptimizationHint? optimizationHint = null,
        bool isHotReloadable = true,
        bool affectsWarmup = false,
        ParameterVisibilityRule? visibilityRule = null,
        string? localizationKey = null) =>
        new(
            Key: key,
            DisplayName: displayName,
            Kind: ParameterValueKind.Double,
            DefaultRawValue: defaultValue.ToString(CultureInfo.InvariantCulture),
            Description: description,
            LocalizationKey: localizationKey,
            Group: group,
            DisplayOrder: order,
            Unit: unit,
            Min: min,
            Max: max,
            Step: step,
            Precision: precision,
            IsOptimizable: isOptimizable,
            OptimizationHint: optimizationHint,
            IsHotReloadable: isHotReloadable,
            AffectsWarmup: affectsWarmup,
            VisibilityRule: visibilityRule);

    /// <summary>Creates a high-precision decimal <see cref="ParameterDescriptor"/>.</summary>
    public static ParameterDescriptor Decimal(
        string key,
        string displayName,
        decimal defaultValue,
        decimal? min = null,
        decimal? max = null,
        decimal step = 0.1m,
        int precision = 2,
        string description = "",
        string group = "Parameters",
        int order = 0,
        string? unit = null,
        bool isOptimizable = true,
        ParameterOptimizationHint? optimizationHint = null,
        bool isHotReloadable = true,
        ParameterVisibilityRule? visibilityRule = null,
        string? localizationKey = null) =>
        new(
            Key: key,
            DisplayName: displayName,
            Kind: ParameterValueKind.Decimal,
            DefaultRawValue: defaultValue.ToString(CultureInfo.InvariantCulture),
            Description: description,
            LocalizationKey: localizationKey,
            Group: group,
            DisplayOrder: order,
            Unit: unit,
            Min: min.HasValue ? (double)min.Value : null,
            Max: max.HasValue ? (double)max.Value : null,
            Step: (double)step,
            Precision: precision,
            IsOptimizable: isOptimizable,
            OptimizationHint: optimizationHint,
            IsHotReloadable: isHotReloadable,
            AffectsWarmup: false,
            VisibilityRule: visibilityRule);

    /// <summary>Creates a boolean toggle <see cref="ParameterDescriptor"/>.</summary>
    public static ParameterDescriptor Bool(
        string key,
        string displayName,
        bool defaultValue,
        string description = "",
        string group = "Parameters",
        int order = 0,
        bool isHotReloadable = true,
        ParameterVisibilityRule? visibilityRule = null,
        string? localizationKey = null) =>
        new(
            Key: key,
            DisplayName: displayName,
            Kind: ParameterValueKind.Bool,
            DefaultRawValue: defaultValue ? "true" : "false",
            Description: description,
            LocalizationKey: localizationKey,
            Group: group,
            DisplayOrder: order,
            IsOptimizable: false,
            IsHotReloadable: isHotReloadable,
            AffectsWarmup: false,
            VisibilityRule: visibilityRule);

    /// <summary>Creates an enum dropdown <see cref="ParameterDescriptor"/> populated from <typeparamref name="TEnum"/> names.</summary>
    public static ParameterDescriptor EnumChoice<TEnum>(
        string key,
        string displayName,
        TEnum defaultValue,
        string description = "",
        string group = "Parameters",
        int order = 0,
        bool isHotReloadable = true,
        ParameterVisibilityRule? visibilityRule = null,
        string? localizationKey = null)
        where TEnum : struct, Enum
    {
        var names = Enum.GetNames<TEnum>();
        var opts = new ParameterOption[names.Length];
        for (int i = 0; i < names.Length; i++)
        {
            opts[i] = new ParameterOption(names[i], names[i]);
        }

        return new ParameterDescriptor(
            Key: key,
            DisplayName: displayName,
            Kind: ParameterValueKind.Enum,
            DefaultRawValue: defaultValue.ToString(),
            Description: description,
            LocalizationKey: localizationKey,
            Group: group,
            DisplayOrder: order,
            Options: opts,
            IsOptimizable: false,
            IsHotReloadable: isHotReloadable,
            AffectsWarmup: false,
            VisibilityRule: visibilityRule);
    }

    /// <summary>Creates a string choice dropdown <see cref="ParameterDescriptor"/> from explicit <see cref="ParameterOption"/> items.</summary>
    public static ParameterDescriptor Choice(
        string key,
        string displayName,
        string defaultValue,
        IReadOnlyList<ParameterOption> options,
        string description = "",
        string group = "Parameters",
        int order = 0,
        bool isHotReloadable = true,
        ParameterVisibilityRule? visibilityRule = null,
        string? localizationKey = null) =>
        new(
            Key: key,
            DisplayName: displayName,
            Kind: ParameterValueKind.Enum,
            DefaultRawValue: defaultValue,
            Description: description,
            LocalizationKey: localizationKey,
            Group: group,
            DisplayOrder: order,
            Options: options,
            IsOptimizable: false,
            IsHotReloadable: isHotReloadable,
            AffectsWarmup: false,
            VisibilityRule: visibilityRule);

    /// <summary>Creates a timeframe selector <see cref="ParameterDescriptor"/> (e.g., <c>15m</c>, <c>4h</c>).</summary>
    public static ParameterDescriptor TimeFrame(
        string key,
        string displayName,
        string defaultTimeFrameCode = "1h",
        string description = "",
        string group = "Data",
        int order = 0,
        ParameterVisibilityRule? visibilityRule = null) =>
        new(
            Key: key,
            DisplayName: displayName,
            Kind: ParameterValueKind.TimeFrame,
            DefaultRawValue: defaultTimeFrameCode,
            Description: description,
            Group: group,
            DisplayOrder: order,
            IsOptimizable: false,
            IsHotReloadable: false,
            AffectsWarmup: true,
            VisibilityRule: visibilityRule);

    /// <summary>Creates a vault secret reference <see cref="ParameterDescriptor"/> storing only a key alias, never raw credentials.</summary>
    public static ParameterDescriptor SecretRef(
        string key,
        string displayName,
        string defaultVaultKey = "",
        string description = "",
        string group = "Credentials",
        int order = 0) =>
        new(
            Key: key,
            DisplayName: displayName,
            Kind: ParameterValueKind.SecretRef,
            DefaultRawValue: defaultVaultKey,
            Description: description,
            Group: group,
            DisplayOrder: order,
            IsOptimizable: false,
            IsHotReloadable: false,
            AffectsWarmup: false);

    /// <summary>
    /// Converts a legacy <see cref="IndicatorParameter"/> into an immutable <see cref="ParameterDescriptor"/>.
    /// </summary>
    public static ParameterDescriptor FromLegacy(IndicatorParameter legacy, int displayOrder = 0)
    {
        ArgumentNullException.ThrowIfNull(legacy);

        Type underlying = Nullable.GetUnderlyingType(legacy.ValueType) ?? legacy.ValueType;
        ParameterValueKind kind;
        IReadOnlyList<ParameterOption>? options = null;

        if (underlying == typeof(int) || underlying == typeof(long) || underlying == typeof(short))
        {
            kind = ParameterValueKind.Int;
        }
        else if (underlying == typeof(double) || underlying == typeof(float))
        {
            kind = ParameterValueKind.Double;
        }
        else if (underlying == typeof(decimal))
        {
            kind = ParameterValueKind.Decimal;
        }
        else if (underlying == typeof(bool))
        {
            kind = ParameterValueKind.Bool;
        }
        else if (underlying.IsEnum)
        {
            kind = ParameterValueKind.Enum;
            string[] names = Enum.GetNames(underlying);
            var enumOptions = new ParameterOption[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                enumOptions[i] = new ParameterOption(names[i], names[i]);
            }
            options = enumOptions;
        }
        else
        {
            kind = ParameterValueKind.String;
        }

        string defaultRaw = FormatInvariant(legacy.DefaultValue, kind);
        double? min = TryToDouble(legacy.MinValue);
        double? max = TryToDouble(legacy.MaxValue);
        bool isPeriodLike = kind == ParameterValueKind.Int &&
                            (legacy.Name.Contains("Period", StringComparison.OrdinalIgnoreCase) ||
                             legacy.Name.Contains("Length", StringComparison.OrdinalIgnoreCase) ||
                             legacy.Name.Contains("Fast", StringComparison.OrdinalIgnoreCase) ||
                             legacy.Name.Contains("Slow", StringComparison.OrdinalIgnoreCase) ||
                             legacy.Name.Contains("Signal", StringComparison.OrdinalIgnoreCase) ||
                             legacy.Name.Contains("Lookback", StringComparison.OrdinalIgnoreCase));

        double defaultStep = kind switch
        {
            ParameterValueKind.Int => 1.0,
            ParameterValueKind.Double or ParameterValueKind.Decimal => 0.1,
            _ => 1.0
        };

        return new ParameterDescriptor(
            Key: legacy.Name,
            DisplayName: legacy.DisplayName,
            Kind: kind,
            DefaultRawValue: defaultRaw,
            Description: legacy.Description,
            Group: string.IsNullOrWhiteSpace(legacy.Group) ? "Parameters" : legacy.Group,
            DisplayOrder: displayOrder,
            Unit: legacy.Unit,
            Min: min,
            Max: max,
            Step: legacy.Step ?? (kind is ParameterValueKind.Int or ParameterValueKind.Double or ParameterValueKind.Decimal ? defaultStep : null),
            Precision: kind == ParameterValueKind.Int ? 0 : (kind is ParameterValueKind.Double or ParameterValueKind.Decimal ? 2 : null),
            Options: options,
            IsOptimizable: legacy.IsOptimizable ?? (kind is ParameterValueKind.Int or ParameterValueKind.Double or ParameterValueKind.Decimal),
            IsHotReloadable: legacy.IsHotReloadable,
            AffectsWarmup: legacy.AffectsWarmup ?? isPeriodLike);
    }

    /// <summary>
    /// Creates an isolated, fresh <see cref="IndicatorParameter"/> instance for legacy runtime consumers.
    /// </summary>
    public IndicatorParameter ToLegacyParameter(string? rawOverride = null)
    {
        Type clrType = Kind switch
        {
            ParameterValueKind.Int => typeof(int),
            ParameterValueKind.Double => typeof(double),
            ParameterValueKind.Decimal => typeof(decimal),
            ParameterValueKind.Bool => typeof(bool),
            _ => typeof(string)
        };

        object? defaultObj = ParseToBoxedClrValue(DefaultRawValue, Kind, Min, Max);
        object? currentObj = string.IsNullOrWhiteSpace(rawOverride)
            ? defaultObj
            : ParseToBoxedClrValue(rawOverride, Kind, Min, Max) ?? defaultObj;

        object? minObj = Min.HasValue ? ConvertBound(Min.Value, Kind) : null;
        object? maxObj = Max.HasValue ? ConvertBound(Max.Value, Kind) : null;

        return new IndicatorParameter(
            name: Key,
            displayName: DisplayName,
            valueType: clrType,
            defaultValue: defaultObj,
            description: Description,
            minValue: minObj,
            maxValue: maxObj)
        {
            CurrentValue = currentObj,
            Group = Group,
            Unit = Unit,
            Step = Step,
            IsOptimizable = IsOptimizable,
            IsHotReloadable = IsHotReloadable,
            AffectsWarmup = AffectsWarmup
        };
    }

    internal static object? ParseToBoxedClrValue(string? raw, ParameterValueKind kind, double? min = null, double? max = null)
    {
        if (raw is null)
            return null;

        string trimmed = raw.Trim();
        switch (kind)
        {
            case ParameterValueKind.Int:
            {
                int val;
                if (int.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedInt))
                {
                    val = parsedInt;
                }
                else if (double.TryParse(trimmed, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsedDouble) && double.IsFinite(parsedDouble))
                {
                    val = (int)Math.Round(parsedDouble);
                }
                else
                {
                    return null;
                }

                if (min.HasValue) val = Math.Max(val, (int)Math.Round(min.Value));
                if (max.HasValue) val = Math.Min(val, (int)Math.Round(max.Value));
                return val;
            }

            case ParameterValueKind.Double:
            {
                if (!double.TryParse(trimmed, NumberStyles.Float, CultureInfo.InvariantCulture, out double val) || !double.IsFinite(val))
                    return null;

                if (min.HasValue) val = Math.Max(val, min.Value);
                if (max.HasValue) val = Math.Min(val, max.Value);
                return val;
            }

            case ParameterValueKind.Decimal:
            {
                if (!decimal.TryParse(trimmed, NumberStyles.Float, CultureInfo.InvariantCulture, out decimal val))
                    return null;

                if (min.HasValue) val = Math.Max(val, (decimal)min.Value);
                if (max.HasValue) val = Math.Min(val, (decimal)max.Value);
                return val;
            }

            case ParameterValueKind.Bool:
            {
                if (bool.TryParse(trimmed, out bool b))
                    return b;
                if (trimmed == "1")
                    return true;
                if (trimmed == "0")
                    return false;
                return null;
            }

            default:
                return trimmed;
        }
    }

    internal static string FormatInvariant(object? value, ParameterValueKind kind)
    {
        if (value is null)
        {
            return kind switch
            {
                ParameterValueKind.Int => "0",
                ParameterValueKind.Double or ParameterValueKind.Decimal => "0",
                ParameterValueKind.Bool => "false",
                _ => string.Empty
            };
        }

        if (value is bool b)
            return b ? "true" : "false";

        if (value is IFormattable fmt)
            return fmt.ToString(null, CultureInfo.InvariantCulture);

        return value.ToString() ?? string.Empty;
    }

    private static double? TryToDouble(object? val)
    {
        if (val is null)
            return null;
        if (val is IConvertible conv)
        {
            try
            {
                double d = conv.ToDouble(CultureInfo.InvariantCulture);
                return double.IsFinite(d) ? d : null;
            }
            catch
            {
                return null;
            }
        }

        return null;
    }

    private static object ConvertBound(double bound, ParameterValueKind kind) =>
        kind switch
        {
            ParameterValueKind.Int => (int)Math.Round(bound),
            ParameterValueKind.Decimal => (decimal)bound,
            _ => bound
        };
}
