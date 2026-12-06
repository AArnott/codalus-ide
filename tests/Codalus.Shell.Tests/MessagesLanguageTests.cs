using Avalonia.Headless.XUnit;
using Codalus.LanguageServices.Protocol;
using Codalus.Workbench.Localization;

namespace Codalus.Shell.Tests;

/// <summary>
/// The language of code messages (#688): the setting <c>languageServices.messagesLanguage</c>, the language the hosts and
/// builds get from it, and the shell's reading of code actions by kind rather than by their (translated) titles.
/// </summary>
public sealed class MessagesLanguageTests
{
    private static readonly string[] s_values = ["display", "en"];

    [Fact]
    public void A_build_gets_the_language_of_code_messages_unless_its_english_or_a_pseudo_language()
    {
        Assert.Null(ShellHost.BuildProperties(runAnalyzers: true, "en"));
        Assert.Null(ShellHost.BuildProperties(runAnalyzers: true, Localizer.PseudoLocale));
        Assert.Equal(new Dictionary<string, string> { ["PreferredUILang"] = "it" }, ShellHost.BuildProperties(runAnalyzers: true, "it"));
        Assert.Equal(new Dictionary<string, string> { ["RunAnalyzersDuringBuild"] = "false" }, ShellHost.BuildProperties(runAnalyzers: false, "en"));
        Assert.Equal(
            new Dictionary<string, string> { ["RunAnalyzersDuringBuild"] = "false", ["PreferredUILang"] = "de" },
            ShellHost.BuildProperties(runAnalyzers: false, "de"));
    }

    [Theory]
    [InlineData("quickfix", true)]
    [InlineData("quickfix.configure", true)]
    [InlineData("quickfix.other", true)]
    [InlineData("quickfixes", false)]
    [InlineData("refactor", false)]
    [InlineData("refactor.extract", false)]
    [InlineData(null, false)]
    public void A_quick_fix_is_its_kind_or_one_below_it(string? kind, bool quickFix) =>
        Assert.Equal(quickFix, CodeActionKind.IsQuickFix(kind));

    [AvaloniaFact]
    public async Task Code_messages_follow_the_display_language_unless_the_setting_says_english()
    {
        await using var f = ShellFixture.Create();
        var setting = Assert.Single(f.Shell.Workbench.Settings.Descriptors, d => d.Key == ShellHost.MessagesLanguageSetting);
        Assert.Equal(s_values, setting.Enum);
        Assert.Equal(Localizer.Locale, f.Shell.MessagesLocale);

        await f.Shell.Workbench.Settings.SetAsync(ShellHost.MessagesLanguageSetting, "en", Workbench.Settings.SettingScope.User, CancellationToken.None);
        Assert.Equal("en", f.Shell.MessagesLocale);
    }
}
