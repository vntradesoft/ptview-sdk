namespace PTView.SDK.Indicators;

/// <summary>
/// Encapsulates the output buffers created and updated by an indicator.
/// Supports multiple named plots (e.g., MACD line, Signal line, Histogram) and auxiliary calculation/color buffers.
/// </summary>
public sealed class IndicatorOutput
{
    private readonly Dictionary<string, IIndicatorBuffer> _buffers = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Read-only map of all registered output and auxiliary buffers keyed by plot ID.</summary>
    public IReadOnlyDictionary<string, IIndicatorBuffer> Buffers => _buffers;

    /// <summary>Registers an existing buffer instance under the specified plot identifier.</summary>
    public void RegisterBuffer(string plotId, IIndicatorBuffer buffer)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(plotId);
        _buffers[plotId] = buffer ?? throw new ArgumentNullException(nameof(buffer));
    }

    /// <summary>Creates and registers a new <see cref="IndicatorBuffer"/> with the specified type and initial capacity.</summary>
    public IIndicatorBuffer RegisterBuffer(string plotId, IndicatorBufferType type = IndicatorBufferType.Data, int initialCapacity = 1024)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(plotId);
        var buffer = new IndicatorBuffer(plotId, initialCapacity, type);
        _buffers[plotId] = buffer;
        return buffer;
    }

    /// <summary>Retrieves a registered buffer by its plot identifier, throwing <see cref="KeyNotFoundException"/> if missing.</summary>
    public IIndicatorBuffer GetBuffer(string plotId)
    {
        if (_buffers.TryGetValue(plotId, out var buffer))
            return buffer;
        throw new KeyNotFoundException($"Buffer for plot '{plotId}' not registered.");
    }

    /// <summary>Attempts to retrieve a registered buffer by its plot identifier.</summary>
    public bool TryGetBuffer(string plotId, out IIndicatorBuffer? buffer) =>
        _buffers.TryGetValue(plotId, out buffer);

    /// <summary>Clears all values across every registered buffer.</summary>
    public void ClearAll()
    {
        foreach (var buffer in _buffers.Values)
        {
            buffer.Clear();
        }
    }
}
