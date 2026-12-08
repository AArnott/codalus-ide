using Avalonia.Headless.XUnit;
using Avalonia.Input;
using AvaloniaEdit;
using AvaloniaEdit.Rendering;

namespace Codalus.Shell.Tests;

/// <summary>
/// The caret on the line before a CodeLens row: the row is drawn as the end of that line's visual line (under its text),
/// so the caret commands that go to "the end of the line" must stop at the line's text, not at the row's end (issue 693).
/// </summary>
public sealed class CodeLensCaretTests
{
    private const string Source = """
        namespace Contoso;

        public interface IWorker
        {
            /// <summary>
            /// Do something
            /// </summary>
            Task DoSomethingAsync();
        }

        """;

    [AvaloniaFact]
    public async Task End_on_the_line_before_a_CodeLens_row_stops_at_its_text()
    {
        await using var f = ShellFixture.Create();
        var (editor, summary) = await OpenAsync(f);
        var line = editor.Model.Text.GetLineByNumber(summary);

        // End, from the middle of "/// </summary>": after its '>', drawn on the line's own row.
        editor.Editor.CaretOffset = line.Offset + line.Length / 2;
        f.Press(Key.End);
        AssertAtEnd(editor, summary);

        // Shift+End selects to the same place, and End again stays there.
        editor.Editor.CaretOffset = line.Offset + line.Length / 2;
        f.Press(Key.End, RawInputModifiers.Shift);
        Assert.Equal(line.EndOffset, editor.Editor.SelectionStart + editor.Editor.SelectionLength);
        AssertAtEnd(editor, summary);
        editor.Editor.TextArea.ClearSelection();
        f.Press(Key.End);
        AssertAtEnd(editor, summary);

        // The keyboard schemes' Cursor to Line End command (Emacs's Ctrl+E) moves the same way.
        editor.Editor.CaretOffset = line.Offset;
        editor.MoveCaret(Editor.CaretMove.LineEnd);
        AssertAtEnd(editor, summary);

        // Right from the end goes on to the next line's start, Left comes back to the end.
        f.Press(Key.Right);
        Assert.Equal(summary + 1, editor.Editor.TextArea.Caret.Line);
        Assert.Equal(1, editor.Editor.TextArea.Caret.Column);
        f.Press(Key.Left);
        AssertAtEnd(editor, summary);
    }

    private static async Task<(Editor.CodeEditorController Editor, int Summary)> OpenAsync(ShellFixture f)
    {
        var path = Path.Combine(f.UserData, "IWorker.cs");
        await File.WriteAllTextAsync(path, Source.ReplaceLineEndings("\n"), TestContext.Current.CancellationToken);
        var document = await f.Shell.OpenFileAsync(path, preview: false, null);
        await ShellFixture.PumpUntil(() => document?.Controller is not null);
        var editor = document!.Controller!;
        const int Summary = 7; // "/// </summary>", the line before the method's
        await ShellFixture.PumpUntil(() => editor.Insights.LensRowAbove(Summary + 1) is not null, seconds: 60, describe: () => editor.Insights.DescribeLenses());
        var view = editor.Editor.TextArea.TextView;
        await ShellFixture.PumpUntil(() =>
        {
            view.EnsureVisualLines();
            return view.GetVisualLine(Summary) is { TextLines.Count: > 1 };
        }, describe: () => $"lines {view.GetVisualLine(Summary)?.TextLines.Count}");
        editor.Editor.Focus();
        ShellFixture.Pump();
        return (editor, Summary);
    }

    /// <summary>The caret is at the end of <paramref name="number"/>'s text, and drawn on its first row (not the CodeLens row).</summary>
    private static void AssertAtEnd(Editor.CodeEditorController editor, int number)
    {
        var area = editor.Editor.TextArea;
        var line = editor.Model.Text.GetLineByNumber(number);
        Assert.Equal(line.EndOffset, area.Caret.Offset);
        var view = area.TextView;
        view.EnsureVisualLines();
        var visual = view.GetVisualLine(number)!;
        var position = area.Caret.Position;
        Assert.Same(visual.TextLines[0], visual.GetTextLine(position.VisualColumn, position.IsAtEndOfLine));
        var drawn = view.GetVisualPosition(position, VisualYPosition.LineTop);
        Assert.Equal(visual.VisualTop, drawn.Y, 3);
        Assert.Equal(visual.GetVisualPosition(visual.GetVisualColumn(line.Length), VisualYPosition.LineTop).X, drawn.X, 3);
    }
}
