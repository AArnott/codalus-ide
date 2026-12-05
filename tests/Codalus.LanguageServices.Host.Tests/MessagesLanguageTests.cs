using System.Globalization;
using System.Text.Json;
using Codalus.LanguageServices.Protocol;
using Microsoft.CodeAnalysis.CSharp;

namespace Codalus.LanguageServices.Host.Tests;

/// <summary>A language host of its own: the language of its messages is the whole process's.</summary>
public sealed class MessagesLanguageFixture : LanguageFixture;

/// <summary>
/// The language of code messages (#688), through the real build host and language host: Roslyn's messages and the host's
/// own lightbulb titles come in the language the shell names (<c>messagesLanguage</c>), and a change applies while the
/// host runs, the open document's diagnostics published again in it.
/// </summary>
public sealed class MessagesLanguageTests(MessagesLanguageFixture fixture) : IClassFixture<MessagesLanguageFixture>
{
    private const string Code = "internal static class Unused\n{\n    public static void Run()\n    {\n        int unused;\n    }\n}\n";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private Task ConfigureAsync(string locale) =>
        fixture.Languages.ConfigureAsync(JsonSerializer.SerializeToElement(new Dictionary<string, string> { ["messagesLanguage"] = locale }));

    /// <summary>Roslyn's CS0168 for <see cref="Code"/> in <paramref name="culture"/>, made here as the host makes it.</summary>
    private static string Cs0168(CultureInfo culture) =>
        CSharpCompilation.Create("Unused", [CSharpSyntaxTree.ParseText(Code)])
            .GetDiagnostics(Ct).Single(d => d.Id == "CS0168").GetMessage(culture);

    /// <summary>The host's own text in <paramref name="locale"/>, from its catalogue.</summary>
    private static string Catalogue(string locale, string key) =>
        JsonElement.Parse(File.ReadAllText(Path.Combine(RepoPaths.Root, "src", "Codalus.LanguageServices.Host", "Localization", locale + ".json"))).GetProperty(key).GetString()!;

    [Fact]
    public async Task Messages_come_in_the_language_the_shell_names_and_follow_a_change_while_the_host_runs()
    {
        var english = Cs0168(CultureInfo.InvariantCulture);
        var italian = Cs0168(CultureInfo.GetCultureInfo("it"));
        Assert.NotEqual(english, italian); // Roslyn's Italian is next to the test, as it is next to the host

        var path = fixture.File("src", "App", "Unused.cs");
        await File.WriteAllTextAsync(path, Code, Ct);
        await ConfigureAsync("it");
        await fixture.OpenAsync(path);
        try
        {
            await LanguageFixture.WaitUntilAsync(() => fixture.Languages.Diagnostics.For(path).Any(d => d.Code == "CS0168" && d.Message == italian), TimeSpan.FromSeconds(60),
                () => string.Join("; ", fixture.Languages.Diagnostics.For(path).Select(d => $"{d.Code} {d.Message}")));
            await ActionsAsync(Catalogue("it", "codeAction.suppressPragma").Replace("{0}", "CS0168", StringComparison.Ordinal));

            // Back to English while the host runs: the open document's diagnostics come again, and the lightbulb follows.
            await ConfigureAsync("en");
            await LanguageFixture.WaitUntilAsync(() => fixture.Languages.Diagnostics.For(path).Any(d => d.Code == "CS0168" && d.Message == english), TimeSpan.FromSeconds(60),
                () => string.Join("; ", fixture.Languages.Diagnostics.For(path).Select(d => $"{d.Code} {d.Message}")));
            await ActionsAsync("Suppress CS0168: in source (#pragma)");
        }
        finally
        {
            await fixture.Languages.CloseAsync(path);
            await ConfigureAsync("en");
        }

        async Task ActionsAsync(string suppress)
        {
            var at = fixture.At(path, "unused;", 1);
            var diagnostics = fixture.Languages.Diagnostics.For(path).Where(d => d.Code == "CS0168").ToArray();
            var actions = await fixture.Client.CodeActionsAsync(DocumentUris.FromPath(path), new Protocol.Range(at, at), diagnostics, Ct);
            var action = Assert.Single(actions, a => a.Title == suppress);
            Assert.Equal(CodeActionKind.Configure, action.Kind);
            Assert.True(CodeActionKind.IsQuickFix(action.Kind));
        }
    }

    [Theory]
    [InlineData("en", "")]
    [InlineData("qps-ploc", "")]
    [InlineData("it", "it")]
    [InlineData("not-a-language-at-all", "")]
    public void Roslyn_takes_a_culture_only_for_a_real_language(string locale, string culture) =>
        Assert.Equal(culture, Workbench.Localization.Internal.HostLocalization.CultureOf(locale).Name);
}
