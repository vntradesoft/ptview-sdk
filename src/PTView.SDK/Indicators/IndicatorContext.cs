using PTView.SDK.Metadata;
using PTView.SDK.Models;

namespace PTView.SDK.Indicators;

/// <summary>
/// Provides runtime context, parameter access, and state tracking to an indicator instance.
/// </summary>
public sealed class IndicatorContext
{
    private readonly Dictionary<string, IndicatorParameter> _parameters = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Unique runtime instance identifier assigned by the host engine.</summary>
    public string InstanceId { get; }

    /// <summary>Timeframe of the candle series bound to this indicator instance.</summary>
    public TimeFrame TimeFrame { get; }

    /// <summary>Container holding all registered output and auxiliary buffers for this instance.</summary>
    public IndicatorOutput Output { get; }

    /// <summary>Immutable normalized parameter value bag associated with this instance.</summary>
    public ParameterValueBag ParameterBag { get; }

    /// <summary>
    /// Initializes a new <see cref="IndicatorContext"/> with runtime timeframe and parameter values.
    /// </summary>
    public IndicatorContext(
        string instanceId,
        TimeFrame timeFrame,
        IEnumerable<IndicatorParameter>? parameters,
        ParameterValueBag? parameterBag = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(instanceId);

        InstanceId = instanceId;
        TimeFrame = timeFrame;
        Output = new IndicatorOutput();

        var bagValues = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (parameters != null)
        {
            foreach (var p in parameters)
            {
                var cloned = p.Clone();
                _parameters[cloned.Name] = cloned;
                bagValues[cloned.Name] = ParameterDescriptor.FormatInvariant(cloned.CurrentValue, ParameterValueKind.String);
            }
        }

        ParameterBag = parameterBag ?? new ParameterValueBag(1, bagValues);
    }

    /// <summary>Retrieves a required parameter value converted to <typeparamref name="T"/>, throwing <see cref="KeyNotFoundException"/> if missing.</summary>
    public T GetParameter<T>(string name)
    {
        if (_parameters.TryGetValue(name, out var param))
            return param.GetValue<T>();

        if (ParameterBag.TryGetRaw(name, out _))
            return ParameterBag.Get<T>(name);

        throw new KeyNotFoundException($"Parameter '{name}' not found on indicator.");
    }

    /// <summary>Attempts to retrieve a parameter value converted to <typeparamref name="T"/>.</summary>
    public bool TryGetParameter<T>(string name, out T value)
    {
        if (_parameters.TryGetValue(name, out var param))
        {
            value = param.GetValue<T>();
            return true;
        }

        if (ParameterBag.TryGetRaw(name, out _))
        {
            value = ParameterBag.Get<T>(name);
            return true;
        }

        value = default!;
        return false;
    }

    /// <summary>Retrieves a parameter value converted to <typeparamref name="T"/>, or returns <paramref name="defaultValue"/> if not found.</summary>
    public T GetParameterOrDefault<T>(string name, T defaultValue = default!)
    {
        if (TryGetParameter<T>(name, out var value))
            return value;

        return defaultValue;
    }
}
