using System.Globalization;
using System.Text;
using System.Text.Json.Serialization;
using PTView.SDK.Indicators;

namespace PTView.SDK.Metadata;

/// <summary>
/// Declarative parameter migration step applied when upgrading saved presets or bot states from an older <see cref="ParameterSchema.SchemaVersion"/>.
/// </summary>
/// <param name="TargetSchemaVersion">Schema version that introduced this migration step.</param>
/// <param name="OldKey">Legacy parameter key being renamed or transformed.</param>
/// <param name="NewKey">New canonical parameter key.</param>
/// <param name="DefaultValueIfMissing">Optional default value to inject when <paramref name="NewKey"/> is absent.</param>
public sealed record ParameterMigrationRule(
    int TargetSchemaVersion,
    string? OldKey = null,
    string? NewKey = null,
    string? DefaultValueIfMissing = null)
{
    /// <summary>Optional custom converter applied to the migrated raw value.</summary>
    [JsonIgnore]
    public Func<string, string>? ValueConverter { get; init; }
}

/// <summary>
/// Immutable, JSON/IPC-serializable runtime parameter value container.
/// Values are stored in normalized invariant string form for deterministic hashing, cross-process IPC, and schema evolution.
/// </summary>
public sealed class ParameterValueBag
{
    /// <summary>Shared empty parameter bag at schema version 1.</summary>
    public static ParameterValueBag Empty { get; } = new(1, new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase));

    /// <summary>Schema version under which these parameter values were authored.</summary>
    public int SchemaVersion { get; init; } = 1;

    /// <summary>Case-insensitive read-only map of raw invariant parameter values keyed by parameter key.</summary>
    public IReadOnlyDictionary<string, string> Values { get; init; }

    /// <summary>Initializes a new <see cref="ParameterValueBag"/> with the specified schema version and raw values.</summary>
    [JsonConstructor]
    public ParameterValueBag(int schemaVersion, IReadOnlyDictionary<string, string>? values)
    {
        SchemaVersion = Math.Max(1, schemaVersion);
        var copy = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (values is not null)
        {
            foreach (var kvp in values)
            {
                if (!string.IsNullOrWhiteSpace(kvp.Key))
                {
                    copy[kvp.Key.Trim()] = kvp.Value ?? string.Empty;
                }
            }
        }

        Values = copy;
    }

    /// <summary>Creates a <see cref="ParameterValueBag"/> from a raw string dictionary.</summary>
    public static ParameterValueBag FromDictionary(IReadOnlyDictionary<string, string>? rawValues, int schemaVersion = 1) =>
        rawValues is null || rawValues.Count == 0
            ? (schemaVersion == 1 ? Empty : new ParameterValueBag(schemaVersion, null))
            : new ParameterValueBag(schemaVersion, rawValues);

    /// <summary>Creates a <see cref="ParameterValueBag"/> from inline key-value tuples formatted with invariant culture.</summary>
    public static ParameterValueBag FromPairs(params (string Key, object? Value)[] pairs)
    {
        if (pairs is null || pairs.Length == 0)
            return Empty;

        var dict = new Dictionary<string, string>(pairs.Length, StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < pairs.Length; i++)
        {
            var (key, val) = pairs[i];
            if (string.IsNullOrWhiteSpace(key))
                continue;

            dict[key.Trim()] = val switch
            {
                null => string.Empty,
                bool b => b ? "true" : "false",
                IFormattable fmt => fmt.ToString(null, CultureInfo.InvariantCulture),
                _ => val.ToString() ?? string.Empty
            };
        }

        return new ParameterValueBag(1, dict);
    }

    /// <summary>Attempts to retrieve the raw string value for the specified parameter key.</summary>
    public bool TryGetRaw(string key, out string value)
    {
        if (!string.IsNullOrWhiteSpace(key) && Values.TryGetValue(key, out string? found) && found is not null)
        {
            value = found;
            return true;
        }

        value = string.Empty;
        return false;
    }

    /// <summary>Reads an integer parameter value, returning <paramref name="defaultValue"/> if missing or unparseable.</summary>
    public int GetInt(string key, int defaultValue = 0)
    {
        if (!TryGetRaw(key, out string raw))
            return defaultValue;

        if (int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int i))
            return i;

        if (double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out double d) && double.IsFinite(d))
            return (int)Math.Round(d);

        return defaultValue;
    }

    /// <summary>Reads a double-precision parameter value, returning <paramref name="defaultValue"/> if missing or invalid.</summary>
    public double GetDouble(string key, double defaultValue = 0.0)
    {
        if (!TryGetRaw(key, out string raw))
            return defaultValue;

        return double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out double d) && double.IsFinite(d)
            ? d
            : defaultValue;
    }

    /// <summary>Reads a decimal parameter value, returning <paramref name="defaultValue"/> if missing or invalid.</summary>
    public decimal GetDecimal(string key, decimal defaultValue = 0m)
    {
        if (!TryGetRaw(key, out string raw))
            return defaultValue;

        return decimal.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out decimal dec)
            ? dec
            : defaultValue;
    }

    /// <summary>Reads a boolean parameter value (supporting <c>true</c>/<c>false</c>/<c>1</c>/<c>0</c>).</summary>
    public bool GetBool(string key, bool defaultValue = false)
    {
        if (!TryGetRaw(key, out string raw))
            return defaultValue;

        if (bool.TryParse(raw, out bool b))
            return b;
        if (raw == "1")
            return true;
        if (raw == "0")
            return false;

        return defaultValue;
    }

    /// <summary>Reads a string parameter value, returning <paramref name="defaultValue"/> if missing.</summary>
    public string GetString(string key, string defaultValue = "") =>
        TryGetRaw(key, out string raw) ? raw : defaultValue;

    /// <summary>Reads an enum parameter value case-insensitively, returning <paramref name="defaultValue"/> if missing or invalid.</summary>
    public TEnum GetEnum<TEnum>(string key, TEnum defaultValue = default)
        where TEnum : struct, Enum
    {
        if (!TryGetRaw(key, out string raw))
            return defaultValue;

        return Enum.TryParse<TEnum>(raw, ignoreCase: true, out var parsed)
            ? parsed
            : defaultValue;
    }

    /// <summary>Reads a parameter value converted to <typeparamref name="T"/>, returning <paramref name="defaultValue"/> if missing or invalid.</summary>
    public T Get<T>(string key, T defaultValue = default!)
    {
        if (!TryGetRaw(key, out string raw))
            return defaultValue;

        Type target = Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T);
        if (target == typeof(int))
            return (T)(object)GetInt(key, defaultValue is int di ? di : 0);
        if (target == typeof(double))
            return (T)(object)GetDouble(key, defaultValue is double dd ? dd : 0.0);
        if (target == typeof(decimal))
            return (T)(object)GetDecimal(key, defaultValue is decimal dm ? dm : 0m);
        if (target == typeof(bool))
            return (T)(object)GetBool(key, defaultValue is bool db && db);
        if (target == typeof(string))
            return (T)(object)raw;
        if (target.IsEnum && Enum.TryParse(target, raw, ignoreCase: true, out object? enumObj))
            return (T)enumObj;

        try
        {
            return (T)Convert.ChangeType(raw, target, CultureInfo.InvariantCulture);
        }
        catch
        {
            return defaultValue;
        }
    }

    /// <summary>Returns a new <see cref="ParameterValueBag"/> with the specified parameter key overridden.</summary>
    public ParameterValueBag WithOverride(string key, object? value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        var next = new Dictionary<string, string>(Values, StringComparer.OrdinalIgnoreCase)
        {
            [key.Trim()] = value switch
            {
                null => string.Empty,
                bool b => b ? "true" : "false",
                IFormattable fmt => fmt.ToString(null, CultureInfo.InvariantCulture),
                _ => value.ToString() ?? string.Empty
            }
        };

        return new ParameterValueBag(SchemaVersion, next);
    }

    /// <summary>
    /// Builds a deterministic, sorted canonical parameter string suitable for caching and SHA-256 snapshot hashing.
    /// Secrets (<see cref="ParameterValueKind.SecretRef"/>) only emit their vault reference name, never secret material.
    /// </summary>
    public string ToCanonicalString()
    {
        if (Values.Count == 0)
            return $"v{SchemaVersion}:";

        var keys = Values.Keys.OrderBy(k => k, StringComparer.OrdinalIgnoreCase).ToArray();
        var sb = new StringBuilder();
        sb.Append('v').Append(SchemaVersion).Append(':');
        for (int i = 0; i < keys.Length; i++)
        {
            if (i > 0) sb.Append('&');
            string k = keys[i];
            sb.Append(k.ToUpperInvariant());
            sb.Append('=');
            sb.Append(Values[k]);
        }

        return sb.ToString();
    }
}

/// <summary>
/// Versioned collection of <see cref="ParameterDescriptor"/> entries with validation, clamping, legacy bridging, and schema migration.
/// </summary>
public sealed class ParameterSchema
{
    /// <summary>Shared empty parameter schema at version 1.</summary>
    public static ParameterSchema Empty { get; } = new(1, []);

    /// <summary>Monotonically increasing schema version used to drive migrations.</summary>
    public int SchemaVersion { get; }

    /// <summary>Ordered list of immutable parameter definitions.</summary>
    public IReadOnlyList<ParameterDescriptor> Parameters { get; }

    /// <summary>Optional ordered list of schema migration rules for older saved presets.</summary>
    [JsonIgnore]
    public IReadOnlyList<ParameterMigrationRule> Migrations { get; }

    private readonly Dictionary<string, ParameterDescriptor> _byKey;

    /// <summary>Initializes a new <see cref="ParameterSchema"/> with version, parameter descriptors, and optional migration rules.</summary>
    [JsonConstructor]
    public ParameterSchema(
        int schemaVersion,
        IReadOnlyList<ParameterDescriptor>? parameters,
        IReadOnlyList<ParameterMigrationRule>? migrations = null)
    {
        SchemaVersion = Math.Max(1, schemaVersion);
        Parameters = parameters ?? [];
        Migrations = migrations ?? [];

        _byKey = new Dictionary<string, ParameterDescriptor>(Parameters.Count, StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < Parameters.Count; i++)
        {
            var p = Parameters[i];
            _byKey[p.Key] = p;
        }
    }

    /// <summary>Projects a legacy <see cref="IndicatorParameter"/> collection into a versioned <see cref="ParameterSchema"/>.</summary>
    public static ParameterSchema FromLegacyParameters(IReadOnlyList<IndicatorParameter>? legacyParameters, int schemaVersion = 1)
    {
        if (legacyParameters is null || legacyParameters.Count == 0)
            return schemaVersion == 1 ? Empty : new ParameterSchema(schemaVersion, []);

        var descriptors = new ParameterDescriptor[legacyParameters.Count];
        for (int i = 0; i < legacyParameters.Count; i++)
        {
            descriptors[i] = ParameterDescriptor.FromLegacy(legacyParameters[i], displayOrder: i);
        }

        return new ParameterSchema(schemaVersion, descriptors);
    }

    /// <summary>Attempts to find a <see cref="ParameterDescriptor"/> by canonical key or display name.</summary>
    public bool TryGetDescriptor(string keyOrDisplayName, out ParameterDescriptor? descriptor)
    {
        if (string.IsNullOrWhiteSpace(keyOrDisplayName))
        {
            descriptor = null;
            return false;
        }

        string trimmed = keyOrDisplayName.Trim();
        if (_byKey.TryGetValue(trimmed, out descriptor))
            return true;

        for (int i = 0; i < Parameters.Count; i++)
        {
            if (string.Equals(Parameters[i].DisplayName, trimmed, StringComparison.OrdinalIgnoreCase))
            {
                descriptor = Parameters[i];
                return true;
            }
        }

        descriptor = null;
        return false;
    }

    /// <summary>Creates a <see cref="ParameterValueBag"/> populated with every parameter's default value.</summary>
    public ParameterValueBag CreateDefaultBag()
    {
        if (Parameters.Count == 0)
            return SchemaVersion == 1 ? ParameterValueBag.Empty : new ParameterValueBag(SchemaVersion, null);

        var dict = new Dictionary<string, string>(Parameters.Count, StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < Parameters.Count; i++)
        {
            dict[Parameters[i].Key] = Parameters[i].DefaultRawValue;
        }

        return new ParameterValueBag(SchemaVersion, dict);
    }

    /// <summary>
    /// Migrates, validates, and clamps an input parameter bag or raw override dictionary against this schema.
    /// </summary>
    public ParameterValueBag NormalizeAndValidate(
        IReadOnlyDictionary<string, string>? rawOverrides,
        int sourceSchemaVersion,
        out IReadOnlyList<string> warnings)
    {
        var warningList = new List<string>();
        var working = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        if (rawOverrides is not null)
        {
            foreach (var kvp in rawOverrides)
            {
                if (!string.IsNullOrWhiteSpace(kvp.Key))
                {
                    working[kvp.Key.Trim()] = kvp.Value ?? string.Empty;
                }
            }
        }

        // Apply ordered schema migrations when upgrading from an older version
        if (sourceSchemaVersion < SchemaVersion && Migrations.Count > 0)
        {
            foreach (var rule in Migrations
                         .Where(m => m.TargetSchemaVersion > sourceSchemaVersion && m.TargetSchemaVersion <= SchemaVersion)
                         .OrderBy(m => m.TargetSchemaVersion))
            {
                if (!string.IsNullOrWhiteSpace(rule.OldKey) &&
                    !string.IsNullOrWhiteSpace(rule.NewKey) &&
                    working.Remove(rule.OldKey, out string? migratedVal))
                {
                    working[rule.NewKey] = rule.ValueConverter is not null
                        ? rule.ValueConverter(migratedVal)
                        : migratedVal;
                }
                else if (!string.IsNullOrWhiteSpace(rule.NewKey) &&
                         rule.DefaultValueIfMissing is not null &&
                         !working.ContainsKey(rule.NewKey))
                {
                    working[rule.NewKey] = rule.DefaultValueIfMissing;
                }
            }
        }

        var normalized = new Dictionary<string, string>(Parameters.Count, StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i < Parameters.Count; i++)
        {
            var desc = Parameters[i];
            if (!TryLookupOverride(working, desc.Key, desc.DisplayName, out string? candidate) ||
                string.IsNullOrWhiteSpace(candidate))
            {
                normalized[desc.Key] = desc.DefaultRawValue;
                continue;
            }

            normalized[desc.Key] = CoerceAndClamp(desc, candidate, warningList);
        }

        warnings = warningList;
        return new ParameterValueBag(SchemaVersion, normalized);
    }

    /// <summary>Migrates, validates, and clamps an input <see cref="ParameterValueBag"/> against this schema.</summary>
    public ParameterValueBag NormalizeAndValidate(
        ParameterValueBag? inputBag,
        out IReadOnlyList<string> warnings) =>
        NormalizeAndValidate(
            inputBag?.Values,
            inputBag?.SchemaVersion ?? SchemaVersion,
            out warnings);

    /// <summary>
    /// Materializes fresh, isolated <see cref="IndicatorParameter"/> instances (never sharing mutable references).
    /// </summary>
    public List<IndicatorParameter> ToLegacyParameters(ParameterValueBag? bag = null)
    {
        var effective = NormalizeAndValidate(bag, out _);
        var result = new List<IndicatorParameter>(Parameters.Count);
        for (int i = 0; i < Parameters.Count; i++)
        {
            var desc = Parameters[i];
            effective.TryGetRaw(desc.Key, out string raw);
            result.Add(desc.ToLegacyParameter(raw));
        }

        return result;
    }

    private static string CoerceAndClamp(ParameterDescriptor desc, string raw, List<string> warnings)
    {
        string trimmed = raw.Trim();
        switch (desc.Kind)
        {
            case ParameterValueKind.Int:
            case ParameterValueKind.Double:
            case ParameterValueKind.Decimal:
            case ParameterValueKind.Bool:
            {
                object? parsed = ParameterDescriptor.ParseToBoxedClrValue(trimmed, desc.Kind, desc.Min, desc.Max);
                if (parsed is null)
                {
                    warnings.Add($"Parameter '{desc.Key}' value '{raw}' is invalid for {desc.Kind}; falling back to default '{desc.DefaultRawValue}'.");
                    return desc.DefaultRawValue;
                }

                return ParameterDescriptor.FormatInvariant(parsed, desc.Kind);
            }

            case ParameterValueKind.Enum:
            {
                if (desc.Options is { Count: > 0 })
                {
                    for (int i = 0; i < desc.Options.Count; i++)
                    {
                        if (string.Equals(desc.Options[i].Value, trimmed, StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(desc.Options[i].DisplayName, trimmed, StringComparison.OrdinalIgnoreCase))
                        {
                            return desc.Options[i].Value;
                        }
                    }

                    warnings.Add($"Parameter '{desc.Key}' option '{raw}' is not in allowed options; falling back to '{desc.DefaultRawValue}'.");
                    return desc.DefaultRawValue;
                }

                return trimmed;
            }

            default:
                return trimmed;
        }
    }

    private static bool TryLookupOverride(
        Dictionary<string, string> overrides,
        string key,
        string displayName,
        out string? value)
    {
        if (overrides.TryGetValue(key, out value))
            return true;

        if (!string.IsNullOrWhiteSpace(displayName) && overrides.TryGetValue(displayName, out value))
            return true;

        value = null;
        return false;
    }
}
