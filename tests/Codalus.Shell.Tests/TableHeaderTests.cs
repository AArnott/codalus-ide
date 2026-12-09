using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Codalus.LanguageServices.Protocol;
using Codalus.Shell.Controls;
using Codalus.Shell.ViewModels;
using Codalus.Shell.Views;
using Range = Codalus.LanguageServices.Protocol.Range;

namespace Codalus.Shell.Tests;

/// <summary>
/// Tables' column headers (1.4): splitters resize a column in the header and every row, a title sorts by its column and
/// again the other way, and the widths and sort are kept for the next window of that kind.
/// </summary>
[Collection(TableStatesSerial.Name)]
public sealed class TableHeaderTests
{
    [Fact]
    public void Natural_order_compares_numbers_in_text_by_value_and_puts_empty_values_last()
    {
        Assert.True(TableSort.Natural("Item2", "Item10") < 0);
        Assert.True(TableSort.Natural("cs0103", "CS0104") < 0);
        Assert.True(TableSort.Compare(9, 10) < 0);
        string[] rows = ["b", "", "A10", "a2"];
        Assert.Equal(["a2", "A10", "b", ""], TableSort.Apply(rows, "x", false, (r, _) => r));
        Assert.Equal(["b", "A10", "a2", ""], TableSort.Apply(rows, "x", true, (r, _) => r));
        Assert.Equal(rows, TableSort.Apply(rows, null, false, (r, _) => r));
    }

    [Fact]
    public void The_fill_column_takes_what_the_others_leave_wherever_it_is()
    {
        double[] widths = [28, 90, double.NaN, 140];
        Assert.Equal(2, ColumnsPanel.FillColumn(widths));
        var columns = ColumnsPanel.Layout(widths, 1000);
        Assert.Equal((118.0, 1000 - 28 - 90 - 140.0), columns[2]);
        Assert.Equal(1000 - 140.0, columns[3].Left);
        Assert.Equal(0, ColumnsPanel.FillColumn([0, 140, 48])); // the References window's: the first

        // Too narrow: a fixed column (an icon's) keeps its width, the others shrink.
        var narrow = ColumnsPanel.Layout(widths, 300, [true, false, false, false]);
        Assert.Equal(28, narrow[0].Width);
        Assert.Equal(300, narrow[^1].Left + narrow[^1].Width, 3);
        Assert.Equal(90.0 / 140, narrow[1].Width / narrow[3].Width, 3);
    }

    [AvaloniaFact]
    public void Headers_of_one_kind_take_each_others_widths_as_a_splitter_moves()
    {
        TableStates.Restore(null);
        TableHeader Header(string id) => new() { Id = id, Columns = { new TableColumn { Header = "Name" }, new TableColumn { Header = "Size", Width = 60 } } };
        var (one, two, other) = (Header("test.shared"), Header("test.shared"), Header("test.other"));
        var window = new Window { Content = new StackPanel { Children = { one, two, other } } };
        window.Show();

        one.Resize(1, 40);
        Assert.Equal(100, two.Widths[1]);
        Assert.Equal(60, other.Widths[1]); // another kind's keeps its own
        two.SetWidth(1, 10);
        Assert.Equal(24, one.Widths[1]); // down to the column's minimum
        window.Close();
        TableStates.Restore(null);
    }

    [AvaloniaFact]
    public async Task The_error_list_resizes_its_columns_and_sorts_by_a_title()
    {
        TableStates.Restore(null);
        await using var f = ShellFixture.Create();
        var root = Path.Combine(Path.GetTempPath(), "codalus-table-" + Guid.NewGuid().ToString("N"));
        static Diagnostic At(int line, int severity, string code) => new(new Range(new Position(line, 0), new Position(line, 1)), severity, code, "csharp", code + " message");
        f.Shell.Languages.Diagnostics.Set(Path.Combine(root, "B.cs"), "csharp", null, [At(0, DiagnosticSeverity.Error, "CS0103"), At(4, DiagnosticSeverity.Warning, "CA1822")]);
        f.Shell.Languages.Diagnostics.Set(Path.Combine(root, "A.cs"), "csharp", null, [At(2, DiagnosticSeverity.Warning, "IDE0005")]);
        var list = f.Shell.ErrorList;
        await ShellFixture.PumpUntil(() => list.Rows.Count == 3);
        Assert.Equal(["CS0103", "IDE0005", "CA1822"], list.Rows.Select(r => r.Code)); // errors first, then by file

        f.Shell.Layout.ShowToolWindow(ErrorListViewModel.ToolWindowId, focus: true);
        await ShellFixture.PumpUntil(() => f.Window.GetVisualDescendants().OfType<ErrorListView>().Any(v => v.IsEffectivelyVisible));
        var view = f.Window.GetVisualDescendants().OfType<ErrorListView>().First();
        var header = view.GetVisualDescendants().OfType<TableHeader>().Single();
        await ShellFixture.PumpUntil(() => view.GetVisualDescendants().OfType<ListBoxItem>().Count() == 3);

        // Every title but the icon's has a splitter; the description fills.
        Assert.Equal(5, header.GetVisualDescendants().OfType<Thumb>().Count());
        Assert.True(double.IsNaN(header.Widths[2]));

        // Dragging Project's splitter widens Project in the header and in every row.
        header.Resize(3, 60);
        ShellFixture.Pump();
        Assert.Equal(200, header.Widths[3]);
        var rowPanel = view.GetVisualDescendants().OfType<ListBoxItem>().First().GetVisualDescendants().OfType<ColumnsPanel>().First();
        Assert.Equal(header.Widths, ColumnsPanel.GetWidths(rowPanel));
        var project = rowPanel.Children.Single(c => ColumnsPanel.GetColumn(c) == 3);
        Assert.Equal(200, project.Bounds.Width + project.Margin.Left + project.Margin.Right, 1);
        // The description's splitter narrows Project again (the description takes the rest); none goes under its minimum.
        header.Resize(2, 500);
        Assert.Equal(24, header.Widths[3]);

        // A title sorts by its column, and again the other way, with ▲ and ▼ after it.
        var code = header.GetVisualDescendants().OfType<Button>().Single(b => Avalonia.Automation.AutomationProperties.GetName(b) == "Code");
        code.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Assert.Equal(("code", false), (list.SortKey, list.SortDescending));
        await ShellFixture.PumpUntil(() => list.Rows.Select(r => r.Code).SequenceEqual(["CA1822", "CS0103", "IDE0005"]));
        Assert.Contains(code.GetVisualDescendants().OfType<TextBlock>(), t => t.Text == "▲");
        code.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await ShellFixture.PumpUntil(() => list.Rows.Select(r => r.Code).SequenceEqual(["IDE0005", "CS0103", "CA1822"]));
        Assert.Contains(code.GetVisualDescendants().OfType<TextBlock>(), t => t.Text == "▼");

        // By file: by name, then line.
        header.SortBy("file");
        await ShellFixture.PumpUntil(() => list.Rows.Select(r => r.Location).SequenceEqual(["A.cs(3,1)", "B.cs(1,1)", "B.cs(5,1)"]));

        // Both are kept for the next Error List.
        header.Resize(1, 10);
        var splitter = header.GetVisualDescendants().OfType<Thumb>().First();
        splitter.RaiseEvent(new Avalonia.Input.VectorEventArgs { RoutedEvent = Thumb.DragCompletedEvent, Source = splitter }); // letting go saves
        var saved = TableStates.Get("errorList");
        Assert.NotNull(saved);
        Assert.Equal(("file", false, 100.0, 24.0), (saved.Sort, saved.Descending, saved.Widths![1], saved.Widths[3]));
        var restored = new TableHeader { Id = "errorList", Columns = { new TableColumn { Width = 28, IsFixed = true }, new TableColumn { Width = 90, SortKey = "code" }, new TableColumn { SortKey = "description" }, new TableColumn { Width = 140 }, new TableColumn { Width = 200, SortKey = "file" }, new TableColumn { Width = 130 } } };
        var window = new Window { Content = restored };
        window.Show();
        Assert.Equal([28, 100, double.NaN, 24, 200, 130], restored.Widths);
        Assert.Equal("file", restored.SortKey);
        window.Close();
        TableStates.Restore(null);
    }

    private sealed record Row(string Name, int Size) : ISortableRow
    {
        public object? SortValue(string key) => key switch { "name" => Name, "size" => Size, _ => null };
    }

    [AvaloniaFact]
    public void A_header_with_the_rows_sorts_them_itself_and_follows_their_changes()
    {
        TableStates.Restore(null);
        var rows = new System.Collections.ObjectModel.ObservableCollection<Row> { new("b", 2), new("a", 10), new("c", 1) };
        var list = new ListBox();
        var header = new TableHeader { Id = "test.sorted", Target = list, ItemsSource = rows, Columns = { new TableColumn { Header = "Name", SortKey = "name" }, new TableColumn { Header = "Size", Width = 60, SortKey = "size" } } };
        var window = new Window { Content = new DockPanel { Children = { header, list } } };
        DockPanel.SetDock(header, Avalonia.Controls.Dock.Top);
        window.Show();

        Assert.Same(rows, list.ItemsSource); // no sort: the rows as they are
        header.SortBy("size");
        Assert.Equal(["c", "b", "a"], list.ItemsSource!.Cast<Row>().Select(r => r.Name));
        rows.Add(new Row("d", 5));
        Assert.Equal(["c", "b", "d", "a"], list.ItemsSource!.Cast<Row>().Select(r => r.Name));
        list.SelectedItem = rows[0];
        header.SortBy("size");
        Assert.Equal(["a", "d", "b", "c"], list.ItemsSource!.Cast<Row>().Select(r => r.Name));
        Assert.Same(rows[0], list.SelectedItem); // the selection stays

        header.Reset();
        Assert.Same(rows, list.ItemsSource);
        window.Close();
        TableStates.Restore(null);
    }
}

/// <summary>Tests that change <see cref="TableStates"/>, which is the process's, run one at a time.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class TableStatesSerial
{
    public const string Name = "TableStates";
}
