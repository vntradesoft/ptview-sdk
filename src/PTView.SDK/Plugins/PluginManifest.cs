using System.Text.Json.Serialization;

namespace PTView.SDK.Plugins;

/// <summary>
/// Declares the component IDs contributed by a plugin without requiring assembly load (Zero-Load Discovery).
/// </summary>
public sealed record PluginContributesManifest
{
    /// <summary>Indicator component IDs contributed by the plugin.</summary>
    [JsonPropertyName("indicators")]
    public IReadOnlyList<string> Indicators { get; init; } = [];

    /// <summary>Trading strategy component IDs contributed by the plugin.</summary>
    [JsonPropertyName("strategies")]
    public IReadOnlyList<string> Strategies { get; init; } = [];

    /// <summary>Composable signal source block IDs contributed by the plugin.</summary>
    [JsonPropertyName("signalSources")]
    public IReadOnlyList<string> SignalSources { get; init; } = [];

    /// <summary>Composable position sizing model IDs contributed by the plugin.</summary>
    [JsonPropertyName("sizingModels")]
    public IReadOnlyList<string> SizingModels { get; init; } = [];

    /// <summary>Composable risk &amp; bracket model IDs contributed by the plugin.</summary>
    [JsonPropertyName("bracketModels")]
    public IReadOnlyList<string> BracketModels { get; init; } = [];

    /// <summary>Composable market regime / session filter IDs contributed by the plugin.</summary>
    [JsonPropertyName("regimeFilters")]
    public IReadOnlyList<string> RegimeFilters { get; init; } = [];

    /// <summary>Signal webhook payload formatter IDs contributed by the plugin.</summary>
    [JsonPropertyName("webhookFormatters")]
    public IReadOnlyList<string> WebhookFormatters { get; init; } = [];
}

/// <summary>
/// Declares runtime sandbox permissions and headless worker compatibility for a plugin.
/// </summary>
public sealed record PluginPermissionsManifest
{
    /// <summary>Whether the plugin requires outbound network access.</summary>
    [JsonPropertyName("requiresNetwork")]
    public bool RequiresNetwork { get; init; }

    /// <summary>Whether the plugin requires read access to local files outside its plugin directory.</summary>
    [JsonPropertyName("requiresFileRead")]
    public bool RequiresFileRead { get; init; }

    /// <summary>Whether the plugin can run inside the headless 24/7 execution worker process.</summary>
    [JsonPropertyName("supportsHeadlessWorker")]
    public bool SupportsHeadlessWorker { get; init; } = true;
}

/// <summary>
/// Plugin manifest loaded from <c>plugin.json</c> defining identity, version, compatibility constraints,
/// contributed components, and sandbox permissions (100% backward-compatible with v1 manifests).
/// </summary>
public sealed record PluginManifest
{
    /// <summary>Manifest schema version (<c>1</c> for legacy indicator manifests, <c>2</c> for full component &amp; permission metadata).</summary>
    [JsonPropertyName("schemaVersion")]
    public int SchemaVersion { get; init; } = 1;

    /// <summary>Unique reverse-domain or slug identifier of the plugin.</summary>
    [JsonPropertyName("id")]
    public string Id { get; init; } = string.Empty;

    /// <summary>Human-readable display name of the plugin.</summary>
    [JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;

    /// <summary>Semantic version string of the plugin (e.g., <c>1.0.0</c>).</summary>
    [JsonPropertyName("version")]
    public string Version { get; init; } = string.Empty;

    /// <summary>Optional minimum compatible <c>PTView.SDK</c> version required to load this plugin.</summary>
    [JsonPropertyName("minSdkVersion")]
    public string MinSdkVersion { get; init; } = string.Empty;

    /// <summary>Short summary describing the plugin's functionality.</summary>
    [JsonPropertyName("description")]
    public string Description { get; init; } = string.Empty;

    /// <summary>Author or organization name.</summary>
    [JsonPropertyName("author")]
    public string Author { get; init; } = string.Empty;

    /// <summary>Optional documentation or project homepage URL.</summary>
    [JsonPropertyName("homepageUrl")]
    public string? HomepageUrl { get; init; }

    /// <summary>Optional searchable tags describing the plugin's domain or strategy style.</summary>
    [JsonPropertyName("tags")]
    public IReadOnlyList<string> Tags { get; init; } = [];

    /// <summary>File name of the entry-point assembly DLL relative to the plugin directory.</summary>
    [JsonPropertyName("entryPointDll")]
    public string EntryPointDll { get; init; } = string.Empty;

    /// <summary>Optional fully qualified class name implementing <see cref="IPTViewPlugin"/>.</summary>
    [JsonPropertyName("entryPointClass")]
    public string? EntryPointClass { get; init; }

    /// <summary>Optional list of other plugin IDs required by this plugin.</summary>
    [JsonPropertyName("dependencies")]
    public IReadOnlyList<string> Dependencies { get; init; } = [];

    /// <summary>Optional declaration of component IDs contributed by this plugin (schema v2).</summary>
    [JsonPropertyName("contributes")]
    public PluginContributesManifest? Contributes { get; init; }

    /// <summary>Optional runtime sandbox permission declarations (schema v2).</summary>
    [JsonPropertyName("permissions")]
    public PluginPermissionsManifest? Permissions { get; init; }

    /// <summary>Optional local path to the plugin's C# project file (<c>.csproj</c>) or source folder for 1-click IDE editing and rebuilds.</summary>
    [JsonPropertyName("sourceProjectPath")]
    public string? SourceProjectPath { get; init; }

    /// <summary>
    /// Validates the manifest against SDK version and structural rules.
    /// </summary>
    public (bool IsValid, IReadOnlyList<string> Errors) Validate(Version currentSdkVersion)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(Id))
            errors.Add("Plugin 'id' is required.");

        if (string.IsNullOrWhiteSpace(Name))
            errors.Add("Plugin 'name' is required.");

        if (string.IsNullOrWhiteSpace(Version) || !System.Version.TryParse(Version, out _))
            errors.Add($"Plugin 'version' ('{Version}') is invalid or not in semantic version format.");

        if (string.IsNullOrWhiteSpace(EntryPointDll))
            errors.Add("Plugin 'entryPointDll' is required.");

        if (!string.IsNullOrWhiteSpace(MinSdkVersion))
        {
            if (!System.Version.TryParse(MinSdkVersion, out var parsedMinSdk))
            {
                errors.Add($"Plugin 'minSdkVersion' ('{MinSdkVersion}') is not a valid version string.");
            }
            else if (currentSdkVersion < parsedMinSdk)
            {
                errors.Add($"Plugin requires SDK version {MinSdkVersion} but current runtime is {currentSdkVersion}.");
            }
        }

        return (errors.Count == 0, errors);
    }
}
