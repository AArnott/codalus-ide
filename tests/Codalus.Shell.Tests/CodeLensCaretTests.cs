using Avalonia.Headless.XUnit;
using AvaloniaEdit.Rendering;
using Codalus.Shell.Editor;

namespace Codalus.Shell.Tests;

/// <summary>
/// The caret and the CodeLens row above a member (drawn after the end of the line before, under its text): the caret is
/// never on the row. Up onto an empty line above a property put it after the row's titles, where <c>///</c> then went to
/// the line's first column (issue 694); End on a documentation comment's last line put it after them too (issue 693); Up
/// and Down step over the row in one press. The rows here are the estimated ones, from the file's first frame.
/// </summary>
public sealed class CodeLensCaretTests
{
    private const string Code = """
        namespace Contoso;

        public class MyClass
        {

            public bool IsExecuting { get; set; }

            /// <summary>Runs the job.</summary>
            public void Run() { }
        }

        """;

    private static async Task<CodeEditorController> OpenAsync(ShellFixture f)
    {
        var path = Path.Combine(f.UserData, "MyClass.cs");
        await File.WriteAllTextAsync(path, Code, TestContext.Current.CancellationToken);
        var document = await f.Shell.OpenFileAsync(path, preview: false, null);
        Assert.NotNull(document);
        await ShellFixture.PumpUntil(() => document.Controller is not null);
        var editor = document.Controller!;
        editor.Editor.TextArea.Focus();
        await ShellFixture.PumpUntil(() => editor.Insights.LensRowAbove(Line("IsExecuting")) is not null && editor.Insights.LensRowAbove(Line("void Run")) is not null,
            seconds: 30, describe: () => editor.Insights.DescribeLenses());
        return editor;
    }

    /// <summary>The one-based line holding <paramref name="marker"/>.</summary>
    private static int Line(string marker) => Code[..Code.IndexOf(marker, StringComparison.Ordinal)].Count(c => c == '\n') + 1;

    /// <summary>Which of its visual line's text lines the caret is drawn on: 0 is the line's own text, the CodeLens row is after it.</summary>
    private static int CaretRow(CodeEditorController editor)
    {
        var caret = editor.Editor.TextArea.Caret.Position;
        var visualLine = editor.Editor.TextArea.TextView.GetOrConstructVisualLine(editor.Model.Text.GetLineByNumber(caret.Line));
        return visualLine.TextLines.IndexOf(visualLine.GetTextLine(caret.VisualColumn, caret.IsAtEndOfLine));
    }

    private static string Describe(CodeEditorController editor)
    {
        var caret = editor.Editor.TextArea.Caret.Position;
        var visualLine = editor.Editor.TextArea.TextView.GetOrConstructVisualLine(editor.Model.Text.GetLineByNumber(caret.Line));
        return $"caret line {caret.Line}, column {caret.Column}, visual column {caret.VisualColumn} of {visualLine.VisualLength}, row {CaretRow(editor)} of {visualLine.TextLines.Count}";
    }

    [AvaloniaFact]
    public async Task Up_onto_an_empty_line_above_a_property_puts_the_caret_before_its_CodeLens_row()
    {
        await using var f = ShellFixture.Create();
        var editor = await OpenAsync(f);
        var property = Line("IsExecuting");
        editor.Editor.CaretOffset = Code.IndexOf("set; }", StringComparison.Ordinal) + "set;".Length;

        editor.MoveCaret(CaretMove.Up);
        ShellFixture.Pump();
        Assert.True(editor.Editor.TextArea.Caret.Line == property - 1 && editor.Editor.TextArea.Caret.VisualColumn == 0 && CaretRow(editor) == 0, Describe(editor));

        // Down from it goes to the property in one press (not to the row, and back to the empty line's end).
        editor.MoveCaret(CaretMove.Down);
        Assert.True(editor.Editor.TextArea.Caret.Line == property, Describe(editor));
        editor.MoveCaret(CaretMove.Up);
        editor.MoveCaret(CaretMove.Up);
        Assert.True(editor.Editor.TextArea.Caret.Line == property - 2, Describe(editor));
    }

    [AvaloniaFact]
    public async Task End_on_a_documentation_comments_last_line_stays_on_it_and_Down_keeps_the_column()
    {
        await using var f = ShellFixture.Create();
        var editor = await OpenAsync(f);
        var run = Line("void Run");
        var comment = editor.Model.Text.GetLineByNumber(run - 1);
        editor.Editor.CaretOffset = comment.Offset + 8;

        editor.MoveCaret(CaretMove.LineEnd);
        ShellFixture.Pump();
        var caret = editor.Editor.TextArea.Caret;
        Assert.True(caret.Offset == comment.EndOffset && caret.VisualColumn == comment.Length && CaretRow(editor) == 0, Describe(editor));

        // Down and Up keep the column they started from, past the row in one press each way.
        editor.Editor.CaretOffset = comment.Offset + 6;
        editor.MoveCaret(CaretMove.Down);
        Assert.True(caret.Line == run && caret.Column == 7, Describe(editor));
        editor.MoveCaret(CaretMove.Up);
        Assert.True(caret.Line == run - 1 && caret.Column == 7, Describe(editor));

        // Shift+Down selects to the same column on the member's line.
        editor.SetMark();
        editor.MoveCaret(CaretMove.Down);
        var member = editor.Model.Text.GetLineByNumber(run);
        Assert.Equal(editor.Model.Text.GetText(comment.Offset + 6, member.Offset + 6 - (comment.Offset + 6)), editor.Editor.SelectedText);
        editor.CancelMark();
    }
}
