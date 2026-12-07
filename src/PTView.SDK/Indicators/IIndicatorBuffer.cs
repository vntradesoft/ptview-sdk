namespace PTView.SDK.Indicators;

/// <summary>
/// Represents a time-series output buffer for indicator values aligned with candle bars.
/// </summary>
public interface IIndicatorBuffer
{
    /// <summary>Identifier of the plot or auxiliary buffer.</summary>
    string PlotId { get; }

    /// <summary>Classification of the buffer (plotted data, color index, or internal calculations).</summary>
    IndicatorBufferType BufferType { get; }

    /// <summary>Number of bar slots currently stored in the buffer.</summary>
    int Count { get; }

    /// <summary>Gets the value at the specified bar index, or <c>null</c> if out of range or unset.</summary>
    double? this[int index] { get; }

    /// <summary>Returns the most recent value stored in the buffer, or <c>null</c> if empty.</summary>
    double? GetLastValue();

    /// <summary>Sets or overwrites the value at the specified bar index, expanding the buffer if needed.</summary>
    void SetValue(int index, double? value);

    /// <summary>Appends a new bar value to the end of the buffer.</summary>
    void AppendValue(double? value);

    /// <summary>Updates the last bar value in place, or appends it if the buffer is empty.</summary>
    void UpdateLastValue(double? value);

    /// <summary>Returns a read-only view of all values in the buffer.</summary>
    IReadOnlyList<double?> AsReadOnly();

    /// <summary>Removes all values from the buffer.</summary>
    void Clear();
}

/// <summary>
/// Efficient list-based indicator output buffer.
/// </summary>
public sealed class IndicatorBuffer : IIndicatorBuffer
{
    private readonly List<double?> _values;

    /// <inheritdoc />
    public string PlotId { get; }

    /// <inheritdoc />
    public IndicatorBufferType BufferType { get; }

    /// <inheritdoc />
    public int Count => _values.Count;

    /// <inheritdoc />
    public double? this[int index]
    {
        get
        {
            if (index < 0 || index >= _values.Count)
                return null;
            return _values[index];
        }
    }

    /// <summary>
    /// Initializes a new <see cref="IndicatorBuffer"/> with the specified plot identifier, initial capacity, and buffer type.
    /// </summary>
    public IndicatorBuffer(string plotId, int capacity = 1024, IndicatorBufferType bufferType = IndicatorBufferType.Data)
    {
        PlotId = plotId ?? throw new ArgumentNullException(nameof(plotId));
        BufferType = bufferType;
        _values = new List<double?>(capacity);
    }

    /// <inheritdoc />
    public double? GetLastValue() => _values.Count > 0 ? _values[^1] : null;

    /// <inheritdoc />
    public void SetValue(int index, double? value)
    {
        if (index < 0)
            throw new ArgumentOutOfRangeException(nameof(index));

        while (_values.Count <= index)
        {
            _values.Add(null);
        }

        _values[index] = value;
    }

    /// <inheritdoc />
    public void AppendValue(double? value)
    {
        _values.Add(value);
    }

    /// <inheritdoc />
    public void UpdateLastValue(double? value)
    {
        if (_values.Count == 0)
        {
            _values.Add(value);
        }
        else
        {
            _values[^1] = value;
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<double?> AsReadOnly() => _values.AsReadOnly();

    /// <inheritdoc />
    public void Clear() => _values.Clear();
}
