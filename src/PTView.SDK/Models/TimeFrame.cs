namespace PTView.SDK.Models;

/// <summary>
/// Represents a normalized chart timeframe interval.
/// </summary>
public readonly record struct TimeFrame : IEquatable<TimeFrame>, IComparable<TimeFrame>
{
    /// <summary>1-minute timeframe (<c>1m</c>).</summary>
    public static readonly TimeFrame OneMinute = new("1m", TimeSpan.FromMinutes(1));
    /// <summary>3-minute timeframe (<c>3m</c>).</summary>
    public static readonly TimeFrame ThreeMinutes = new("3m", TimeSpan.FromMinutes(3));
    /// <summary>5-minute timeframe (<c>5m</c>).</summary>
    public static readonly TimeFrame FiveMinutes = new("5m", TimeSpan.FromMinutes(5));
    /// <summary>15-minute timeframe (<c>15m</c>).</summary>
    public static readonly TimeFrame FifteenMinutes = new("15m", TimeSpan.FromMinutes(15));
    /// <summary>30-minute timeframe (<c>30m</c>).</summary>
    public static readonly TimeFrame ThirtyMinutes = new("30m", TimeSpan.FromMinutes(30));
    /// <summary>1-hour timeframe (<c>1h</c>).</summary>
    public static readonly TimeFrame OneHour = new("1h", TimeSpan.FromHours(1));
    /// <summary>2-hour timeframe (<c>2h</c>).</summary>
    public static readonly TimeFrame TwoHours = new("2h", TimeSpan.FromHours(2));
    /// <summary>4-hour timeframe (<c>4h</c>).</summary>
    public static readonly TimeFrame FourHours = new("4h", TimeSpan.FromHours(4));
    /// <summary>6-hour timeframe (<c>6h</c>).</summary>
    public static readonly TimeFrame SixHours = new("6h", TimeSpan.FromHours(6));
    /// <summary>12-hour timeframe (<c>12h</c>).</summary>
    public static readonly TimeFrame TwelveHours = new("12h", TimeSpan.FromHours(12));
    /// <summary>1-day timeframe (<c>1d</c>).</summary>
    public static readonly TimeFrame OneDay = new("1d", TimeSpan.FromDays(1));
    /// <summary>1-week timeframe (<c>1w</c>).</summary>
    public static readonly TimeFrame OneWeek = new("1w", TimeSpan.FromDays(7));

    /// <summary>Normalized lowercase timeframe code (e.g., <c>15m</c>, <c>4h</c>, <c>1d</c>).</summary>
    public string Code { get; }

    /// <summary>Exact duration of a single candle bar in this timeframe.</summary>
    public TimeSpan Duration { get; }

    /// <summary>Duration of a single candle bar in milliseconds.</summary>
    public long DurationMs => (long)Duration.TotalMilliseconds;

    /// <summary>
    /// Initializes a new <see cref="TimeFrame"/> with the specified code and positive duration.
    /// </summary>
    public TimeFrame(string code, TimeSpan duration)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        if (duration <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(duration), "Duration must be positive.");

        Code = code.Trim().ToLowerInvariant();
        Duration = duration;
    }

    /// <summary>
    /// Parses a timeframe code (standard or custom such as <c>45m</c>, <c>3d</c>, <c>30s</c>) into a <see cref="TimeFrame"/>.
    /// </summary>
    public static TimeFrame FromCode(string code)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        return code.Trim().ToLowerInvariant() switch
        {
            "1m" => OneMinute,
            "3m" => ThreeMinutes,
            "5m" => FiveMinutes,
            "15m" => FifteenMinutes,
            "30m" => ThirtyMinutes,
            "1h" => OneHour,
            "2h" => TwoHours,
            "4h" => FourHours,
            "6h" => SixHours,
            "12h" => TwelveHours,
            "1d" => OneDay,
            "1w" => OneWeek,
            _ => ParseCustomCode(code)
        };
    }

    private static TimeFrame ParseCustomCode(string code)
    {
        string trimmed = code.Trim().ToLowerInvariant();
        if (trimmed.Length < 2)
            throw new FormatException($"Invalid timeframe code '{code}'.");

        char unit = trimmed[^1];
        if (!int.TryParse(trimmed[..^1], out int value) || value <= 0)
            throw new FormatException($"Invalid timeframe duration in '{code}'.");

        TimeSpan duration = unit switch
        {
            's' => TimeSpan.FromSeconds(value),
            'm' => TimeSpan.FromMinutes(value),
            'h' => TimeSpan.FromHours(value),
            'd' => TimeSpan.FromDays(value),
            'w' => TimeSpan.FromDays(value * 7),
            _ => throw new FormatException($"Unsupported timeframe unit '{unit}'.")
        };

        return new TimeFrame(trimmed, duration);
    }

    /// <summary>Compares this timeframe to another by <see cref="Duration"/>.</summary>
    public int CompareTo(TimeFrame other) => Duration.CompareTo(other.Duration);

    /// <summary>Determines whether the left timeframe has a shorter duration than the right.</summary>
    public static bool operator <(TimeFrame left, TimeFrame right) => left.CompareTo(right) < 0;
    /// <summary>Determines whether the left timeframe has a longer duration than the right.</summary>
    public static bool operator >(TimeFrame left, TimeFrame right) => left.CompareTo(right) > 0;
    /// <summary>Determines whether the left timeframe has a shorter or equal duration than the right.</summary>
    public static bool operator <=(TimeFrame left, TimeFrame right) => left.CompareTo(right) <= 0;
    /// <summary>Determines whether the left timeframe has a longer or equal duration than the right.</summary>
    public static bool operator >=(TimeFrame left, TimeFrame right) => left.CompareTo(right) >= 0;

    /// <summary>Returns the normalized timeframe <see cref="Code"/>.</summary>
    public override string ToString() => Code;
}
