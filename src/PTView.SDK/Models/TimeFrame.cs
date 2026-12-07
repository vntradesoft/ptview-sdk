namespace PTView.SDK.Models;

/// <summary>
/// Categorizes a <see cref="TimeFrame"/> by its base interval unit.
/// Designed to extend cleanly to trade-driven categories (e.g., ticks, ranges, volume) in future phases.
/// </summary>
public enum TimeFrameCategory
{
    /// <summary>Sub-minute second-based intervals (e.g., <c>5s</c>, <c>15s</c>).</summary>
    Seconds = 0,

    /// <summary>Minute-based intervals (e.g., <c>1m</c>, <c>15m</c>, <c>45m</c>).</summary>
    Minutes = 1,

    /// <summary>Hour-based intervals (e.g., <c>1h</c>, <c>3h</c>, <c>8h</c>).</summary>
    Hours = 2,

    /// <summary>Day-based intervals (e.g., <c>1d</c>, <c>3d</c>).</summary>
    Days = 3,

    /// <summary>Week-based intervals (e.g., <c>1w</c>, <c>2w</c>).</summary>
    Weeks = 4,

    /// <summary>Calendar month-based intervals (e.g., <c>1mo</c> displayed as <c>1M</c>, <c>3mo</c> displayed as <c>3M</c>).</summary>
    Months = 5
}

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
    /// <summary>8-hour timeframe (<c>8h</c>).</summary>
    public static readonly TimeFrame EightHours = new("8h", TimeSpan.FromHours(8));
    /// <summary>12-hour timeframe (<c>12h</c>).</summary>
    public static readonly TimeFrame TwelveHours = new("12h", TimeSpan.FromHours(12));
    /// <summary>1-day timeframe (<c>1d</c>).</summary>
    public static readonly TimeFrame OneDay = new("1d", TimeSpan.FromDays(1));
    /// <summary>3-day timeframe (<c>3d</c>).</summary>
    public static readonly TimeFrame ThreeDays = new("3d", TimeSpan.FromDays(3));
    /// <summary>1-week timeframe (<c>1w</c>).</summary>
    public static readonly TimeFrame OneWeek = new("1w", TimeSpan.FromDays(7));
    /// <summary>1-month calendar timeframe (<c>1mo</c>, displayed as <c>1M</c>).</summary>
    public static readonly TimeFrame OneMonth = new("1mo", TimeSpan.FromDays(30));

    /// <summary>
    /// Normalized lowercase timeframe code (e.g., <c>15m</c>, <c>4h</c>, <c>1d</c>, <c>1mo</c>).
    /// Monthly intervals use the <c>mo</c> suffix so case-insensitive lookups never collide with minutes (<c>m</c>).
    /// </summary>
    public string Code { get; }

    /// <summary>
    /// Compact UI display code (e.g., <c>1M</c> for <c>1mo</c>, <c>3M</c> for <c>3mo</c>, <c>2h</c> for <c>2h</c>).
    /// </summary>
    public string DisplayCode => IsCalendarMonth ? $"{MonthCount}M" : Code;

    /// <summary>Exact or nominal duration of a single candle bar in this timeframe.</summary>
    public TimeSpan Duration { get; }

    /// <summary>Duration of a single candle bar in milliseconds.</summary>
    public long DurationMs => (long)Duration.TotalMilliseconds;

    /// <summary>Gets whether this timeframe represents calendar month buckets (e.g., <c>1mo</c>, <c>3mo</c>).</summary>
    public bool IsCalendarMonth => Code is not null && Code.EndsWith("mo", StringComparison.Ordinal);

    /// <summary>Gets the number of calendar months when <see cref="IsCalendarMonth"/> is true; otherwise 0.</summary>
    public int MonthCount =>
        IsCalendarMonth && Code.Length > 2 && int.TryParse(Code.AsSpan(0, Code.Length - 2), out int months) && months > 0
            ? months
            : 0;

    /// <summary>Gets the unit category for grouping and formatting.</summary>
    public TimeFrameCategory Category
    {
        get
        {
            if (string.IsNullOrEmpty(Code))
                return TimeFrameCategory.Minutes;
            if (Code.EndsWith("mo", StringComparison.Ordinal))
                return TimeFrameCategory.Months;

            return Code[^1] switch
            {
                's' => TimeFrameCategory.Seconds,
                'm' => TimeFrameCategory.Minutes,
                'h' => TimeFrameCategory.Hours,
                'd' => TimeFrameCategory.Days,
                'w' => TimeFrameCategory.Weeks,
                _ => TimeFrameCategory.Minutes
            };
        }
    }

    /// <summary>Gets the numeric multiplier for this timeframe (e.g., <c>45</c> for <c>45m</c>, <c>3</c> for <c>3mo</c>).</summary>
    public int UnitValue
    {
        get
        {
            if (string.IsNullOrEmpty(Code))
                return 0;

            ReadOnlySpan<char> numericSpan = Code.EndsWith("mo", StringComparison.Ordinal)
                ? Code.AsSpan(0, Code.Length - 2)
                : Code.AsSpan(0, Code.Length - 1);

            return int.TryParse(numericSpan, out int value) && value > 0 ? value : 0;
        }
    }

    /// <summary>
    /// Initializes a new <see cref="TimeFrame"/> with the specified code and positive duration.
    /// </summary>
    public TimeFrame(string code, TimeSpan duration)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        if (duration <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(duration), "Duration must be positive.");

        string trimmed = code.Trim();
        if (trimmed.Length >= 2 && trimmed[^1] == 'M' && int.TryParse(trimmed.AsSpan(0, trimmed.Length - 1), out int monthValue) && monthValue > 0)
        {
            Code = $"{monthValue}mo";
        }
        else
        {
            Code = trimmed.ToLowerInvariant();
        }

        Duration = duration;
    }

    /// <summary>
    /// Parses a timeframe code (standard or custom such as <c>45m</c>, <c>3h</c>, <c>3d</c>, <c>1M</c>, <c>1mo</c>, <c>30s</c>)
    /// into a <see cref="TimeFrame"/>.
    /// </summary>
    public static TimeFrame FromCode(string code)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        if (TryFromCode(code, out var tf))
            return tf;

        throw new FormatException($"Invalid timeframe code '{code}'.");
    }

    /// <summary>
    /// Attempts to parse a timeframe code without throwing exceptions.
    /// Exact uppercase <c>M</c> suffix (e.g., <c>1M</c>, <c>3M</c>) and case-insensitive <c>mo</c> suffix resolve to calendar months,
    /// while lowercase <c>m</c> resolves to minutes.
    /// </summary>
    public static bool TryFromCode(string? code, out TimeFrame timeFrame)
    {
        timeFrame = default;
        if (string.IsNullOrWhiteSpace(code))
            return false;

        string trimmed = code.Trim();
        if (trimmed.Length < 2)
            return false;

        // Preserve exact uppercase 'M' as calendar months before lowercasing (e.g. "1M" -> "1mo", "3M" -> "3mo")
        if (trimmed[^1] == 'M' && int.TryParse(trimmed.AsSpan(0, trimmed.Length - 1), out int upperMonths) && upperMonths is > 0 and <= 120)
        {
            timeFrame = upperMonths == 1 ? OneMonth : new TimeFrame($"{upperMonths}mo", TimeSpan.FromDays(upperMonths * 30));
            return true;
        }

        string lower = trimmed.ToLowerInvariant();
        switch (lower)
        {
            case "1m": timeFrame = OneMinute; return true;
            case "3m": timeFrame = ThreeMinutes; return true;
            case "5m": timeFrame = FiveMinutes; return true;
            case "15m": timeFrame = FifteenMinutes; return true;
            case "30m": timeFrame = ThirtyMinutes; return true;
            case "1h": timeFrame = OneHour; return true;
            case "2h": timeFrame = TwoHours; return true;
            case "4h": timeFrame = FourHours; return true;
            case "6h": timeFrame = SixHours; return true;
            case "8h": timeFrame = EightHours; return true;
            case "12h": timeFrame = TwelveHours; return true;
            case "1d": timeFrame = OneDay; return true;
            case "3d": timeFrame = ThreeDays; return true;
            case "1w": timeFrame = OneWeek; return true;
            case "1mo": timeFrame = OneMonth; return true;
        }

        if (lower.EndsWith("mo", StringComparison.Ordinal))
        {
            if (lower.Length <= 2 || !int.TryParse(lower.AsSpan(0, lower.Length - 2), out int months) || months is <= 0 or > 120)
                return false;

            timeFrame = new TimeFrame($"{months}mo", TimeSpan.FromDays(months * 30));
            return true;
        }

        char unit = lower[^1];
        if (!int.TryParse(lower.AsSpan(0, lower.Length - 1), out int value) || value <= 0)
            return false;

        TimeSpan duration;
        switch (unit)
        {
            case 's':
                if (value > 86_400) return false;
                duration = TimeSpan.FromSeconds(value);
                break;
            case 'm':
                if (value > 43_200) return false;
                duration = TimeSpan.FromMinutes(value);
                break;
            case 'h':
                if (value > 720) return false;
                duration = TimeSpan.FromHours(value);
                break;
            case 'd':
                if (value > 365) return false;
                duration = TimeSpan.FromDays(value);
                break;
            case 'w':
                if (value > 104) return false;
                duration = TimeSpan.FromDays(value * 7);
                break;
            default:
                return false;
        }

        timeFrame = new TimeFrame($"{value}{unit}", duration);
        return true;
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
