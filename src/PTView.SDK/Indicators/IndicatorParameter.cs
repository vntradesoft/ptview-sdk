using System.Globalization;

namespace PTView.SDK.Indicators;

/// <summary>
/// Defines a configurable parameter exposed by an indicator (e.g. Period, Source, Multiplier).
/// Bridges cleanly to <see cref="Metadata.ParameterDescriptor"/> while preserving 100% compatibility with v0.1 indicators.
/// </summary>
public sealed class IndicatorParameter
{
    /// <summary>Canonical parameter key used for programmatic lookup and serialization.</summary>
    public string Name { get; }

    /// <summary>Human-readable label displayed in configuration dialogs.</summary>
    public string DisplayName { get; }

    /// <summary>Tooltip or helper description explaining the parameter's effect.</summary>
    public string Description { get; }

    /// <summary>CLR value type of the parameter (e.g., <c>typeof(int)</c>, <c>typeof(double)</c>).</summary>
    public Type ValueType { get; }

    /// <summary>Default parameter value.</summary>
    public object? DefaultValue { get; }

    /// <summary>Optional minimum allowed value for numeric parameters.</summary>
    public object? MinValue { get; }

    /// <summary>Optional maximum allowed value for numeric parameters.</summary>
    public object? MaxValue { get; }

    /// <summary>Current effective parameter value.</summary>
    public object? CurrentValue { get; set; }

    /// <summary>Optional UI section group name.</summary>
    public string Group { get; init; } = "Parameters";

    /// <summary>Optional display unit suffix (e.g., <c>%</c>, <c>bars</c>).</summary>
    public string? Unit { get; init; }

    /// <summary>Optional UI increment step for numeric sliders.</summary>
    public double? Step { get; init; }

    /// <summary>Optional flag indicating whether this parameter can be swept during optimization.</summary>
    public bool? IsOptimizable { get; init; }

    /// <summary>Whether changing this parameter can be applied live without restarting a running bot.</summary>
    public bool IsHotReloadable { get; init; } = true;

    /// <summary>Optional flag indicating whether this parameter influences indicator warmup bar count.</summary>
    public bool? AffectsWarmup { get; init; }

    /// <summary>
    /// Initializes a new <see cref="IndicatorParameter"/> definition.
    /// </summary>
    public IndicatorParameter(
        string name,
        string displayName,
        Type valueType,
        object? defaultValue,
        string description = "",
        object? minValue = null,
        object? maxValue = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);

        Name = name;
        DisplayName = displayName;
        ValueType = valueType ?? throw new ArgumentNullException(nameof(valueType));
        DefaultValue = defaultValue;
        CurrentValue = defaultValue;
        Description = description;
        MinValue = minValue;
        MaxValue = maxValue;
    }

    /// <summary>
    /// Creates an isolated copy of this parameter so runtime overrides never mutate shared <see cref="IndicatorMetadata"/> singletons.
    /// </summary>
    public IndicatorParameter Clone(object? overrideValue = null, bool useOverride = false) =>
        new(
            Name,
            DisplayName,
            ValueType,
            DefaultValue,
            Description,
            MinValue,
            MaxValue)
        {
            CurrentValue = useOverride ? overrideValue : CurrentValue,
            Group = Group,
            Unit = Unit,
            Step = Step,
            IsOptimizable = IsOptimizable,
            IsHotReloadable = IsHotReloadable,
            AffectsWarmup = AffectsWarmup
        };

    /// <summary>
    /// Returns <see cref="CurrentValue"/> converted to <typeparamref name="T"/> using invariant culture.
    /// </summary>
    public T GetValue<T>()
    {
        if (CurrentValue is T typedVal)
            return typedVal;

        if (CurrentValue == null)
            return default!;

        Type target = Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T);
        if (target.IsEnum && CurrentValue is string enumStr && Enum.TryParse(target, enumStr, ignoreCase: true, out object? parsedEnum))
            return (T)parsedEnum;

        return (T)Convert.ChangeType(CurrentValue, target, CultureInfo.InvariantCulture);
    }
}
