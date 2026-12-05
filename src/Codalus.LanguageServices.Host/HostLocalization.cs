using System.Globalization;
using System.Text.Json;

namespace Codalus.Workbench.Localization.Internal;

/// <summary>
/// The language of a language host's messages (#688): its own text (code action titles, its diagnostics, hovers and
/// completion descriptions), from its catalogues <c>Localization/&lt;locale&gt;.json</c> through <see cref="Localizer"/>,
/// and the UI culture Roslyn's messages are looked up in (its satellite assemblies). The shell sends it as the server
/// setting <see cref="SettingName"/>, at initialize and when it changes; until then, and for a locale .NET doesn't know,
/// it is English: the operating system's language is never picked on its own (#620). A pseudo-language translates the
/// host's own text only, Roslyn's staying English. Log lines stay English. codalus-lshost and codalus-markuphost compile
/// this file in.
/// </summary>
internal static class HostLocalization
{
    /// <summary>The server setting that carries the language: a BCP 47 name (<c>en</c>, <c>it</c>) or a pseudo-language.</summary>
    public const string SettingName = "messagesLanguage";

    private static readonly Lock s_gate = new();

    /// <summary>The language the host's messages are in.</summary>
    public static string Locale => Localizer.Locale;

    /// <summary>The culture Roslyn's messages are looked up in: invariant (English) unless the language has one.</summary>
    public static CultureInfo Culture { get; private set; } = CultureInfo.InvariantCulture;

    /// <summary>
    /// Appended to whatever keeps messages made in one language (the background pass's results, and the next session's),
    /// so another language makes them again; empty for English, so those kept before #688 stay valid.
    /// </summary>
    public static string CacheSuffix => Locale == "en" ? string.Empty : "|" + Locale;

    /// <summary>English, whatever the operating system's language: the host's start, before the settings arrive.</summary>
    public static void UseEnglish()
    {
        Apply("en");
    }

    /// <summary>The language in a settings object (initialization options, <c>workspace/didChangeConfiguration</c>), if it names one; whether it changed.</summary>
    public static bool Apply(JsonElement settings) =>
        settings.ValueKind == JsonValueKind.Object && settings.TryGetProperty(SettingName, out var value) && value.ValueKind == JsonValueKind.String
        && Apply(value.GetString());

    /// <summary>Uses <paramref name="locale"/> (empty: English); whether it changed.</summary>
    public static bool Apply(string? locale)
    {
        locale = string.IsNullOrWhiteSpace(locale) ? "en" : locale.Trim();
        lock (s_gate)
        {
            if (string.Equals(locale, Localizer.Locale, StringComparison.OrdinalIgnoreCase) && CultureInfo.DefaultThreadCurrentUICulture is not null)
            {
                return false;
            }

            Localizer.Load(locale, Catalog);
            Culture = CultureOf(locale);

            // Every thread that hasn't set its own: Roslyn's resources (titles, Quick Info, messages made where no culture is passed).
            CultureInfo.DefaultThreadCurrentUICulture = Culture;
            CultureInfo.CurrentUICulture = Culture;
            return true;
        }
    }

    /// <summary>The culture of <paramref name="locale"/>: invariant for English, a pseudo-language and a name .NET doesn't know.</summary>
    internal static CultureInfo CultureOf(string locale)
    {
        if (locale.Equals("en", StringComparison.OrdinalIgnoreCase) || locale.StartsWith("qps-", StringComparison.OrdinalIgnoreCase))
        {
            return CultureInfo.InvariantCulture;
        }

        try
        {
            return CultureInfo.GetCultureInfo(locale, predefinedOnly: true);
        }
        catch (CultureNotFoundException)
        {
            return CultureInfo.InvariantCulture;
        }
    }

    private static Stream? Catalog(string locale) =>
        typeof(HostLocalization).Assembly.GetManifestResourceStream("Localization." + locale + ".json");
}
