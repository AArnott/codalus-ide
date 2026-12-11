using Avalonia;
using Avalonia.Controls;

namespace Codalus.Shell.Controls;

/// <summary>
/// A row of columns whose widths are shared by every row and the header (the References window, 0.6; every table since
/// 1.4 through <see cref="TableHeader"/>): set <see cref="WidthsProperty"/> once on the list and each row's panel inherits
/// it. The fill column, the one whose width is <see cref="double.NaN"/> (else the first), takes the width the others
/// leave (down to <see cref="MinFirstWidth"/>); the others are the widths given, in pixels, so dragging a header's
/// splitter resizes a column in every row at once. A child sits in <see cref="ColumnProperty"/> and spans
/// <see cref="ColumnSpanProperty"/> columns.
/// </summary>
public sealed class ColumnsPanel : Panel
{
    /// <summary>The narrowest the fill column gets.</summary>
    public const double MinFirstWidth = 120;

    public static readonly AttachedProperty<IReadOnlyList<double>?> WidthsProperty =
        AvaloniaProperty.RegisterAttached<ColumnsPanel, Control, IReadOnlyList<double>?>("Widths", inherits: true);

    /// <summary>The columns that keep their width when a row is too narrow for them all (an icon's, a check box's).</summary>
    public static readonly AttachedProperty<IReadOnlyList<bool>?> FixedProperty =
        AvaloniaProperty.RegisterAttached<ColumnsPanel, Control, IReadOnlyList<bool>?>("Fixed", inherits: true);

    public static readonly AttachedProperty<int> ColumnProperty =
        AvaloniaProperty.RegisterAttached<ColumnsPanel, Control, int>("Column");

    public static readonly AttachedProperty<int> ColumnSpanProperty =
        AvaloniaProperty.RegisterAttached<ColumnsPanel, Control, int>("ColumnSpan", 1);

    static ColumnsPanel()
    {
        AffectsMeasure<ColumnsPanel>(WidthsProperty, FixedProperty);
        AffectsParentMeasure<ColumnsPanel>(ColumnProperty, ColumnSpanProperty);
    }

    public static IReadOnlyList<double>? GetWidths(Control control) => control.GetValue(WidthsProperty);

    public static void SetWidths(Control control, IReadOnlyList<double>? value) => control.SetValue(WidthsProperty, value);

    public static IReadOnlyList<bool>? GetFixed(Control control) => control.GetValue(FixedProperty);

    public static void SetFixed(Control control, IReadOnlyList<bool>? value) => control.SetValue(FixedProperty, value);

    public static int GetColumn(Control control) => control.GetValue(ColumnProperty);

    public static void SetColumn(Control control, int value) => control.SetValue(ColumnProperty, value);

    public static int GetColumnSpan(Control control) => control.GetValue(ColumnSpanProperty);

    public static void SetColumnSpan(Control control, int value) => control.SetValue(ColumnSpanProperty, value);

    /// <summary>The column that takes the width the others leave: the first whose width is NaN, else the first.</summary>
    public static int FillColumn(IReadOnlyList<double> widths)
    {
        for (var i = 0; i < widths.Count; i++)
        {
            if (double.IsNaN(widths[i]))
            {
                return i;
            }
        }

        return 0;
    }

    /// <summary>
    /// The columns' left edges and widths for a row <paramref name="width"/> wide; the <paramref name="fixedColumns"/>
    /// keep their widths when the others shrink.
    /// </summary>
    public static (double Left, double Width)[] Layout(IReadOnlyList<double> widths, double width, IReadOnlyList<bool>? fixedColumns = null)
    {
        var columns = new (double Left, double Width)[widths.Count];
        var fill = FillColumn(widths);
        bool IsFixed(int i) => fixedColumns is not null && i < fixedColumns.Count && fixedColumns[i];
        var others = 0.0;
        var fixedWidth = 0.0;
        for (var i = 0; i < widths.Count; i++)
        {
            if (i != fill && !double.IsNaN(widths[i]))
            {
                if (IsFixed(i))
                {
                    fixedWidth += widths[i];
                }
                else
                {
                    others += widths[i];
                }
            }
        }

        var own = widths.Count > 0 && !double.IsNaN(widths[fill]) ? widths[fill] : 0;
        var first = double.IsInfinity(width) ? Math.Max(MinFirstWidth, own) : Math.Max(MinFirstWidth, width - others - fixedWidth);

        // Too narrow for every column: the fill column keeps its minimum (or 40% of a row narrower still), the fixed ones
        // their widths, and the others share the rest in proportion, as the classic IDE squeezes its columns, so none
        // runs past the row's edge.
        var scale = 1.0;
        if (!double.IsInfinity(width) && first + others + fixedWidth > width)
        {
            first = Math.Min(MinFirstWidth, width * 0.4);
            scale = others > 0 ? Math.Max(0, width - first - fixedWidth) / others : 0;
        }

        var left = 0.0;
        for (var i = 0; i < widths.Count; i++)
        {
            columns[i] = (left, i == fill ? first : double.IsNaN(widths[i]) ? 0 : IsFixed(i) ? widths[i] : widths[i] * scale);
            left += columns[i].Width;
        }

        return columns;
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var columns = Layout(GetWidths(this) ?? [availableSize.Width], availableSize.Width, GetFixed(this));
        var height = 0.0;
        foreach (var child in Children)
        {
            var (_, width) = Cell(columns, child);
            child.Measure(new Size(width, availableSize.Height));
            height = Math.Max(height, child.DesiredSize.Height);
        }

        var total = columns.Length == 0 ? 0 : columns[^1].Left + columns[^1].Width;
        return new Size(double.IsInfinity(availableSize.Width) ? total : Math.Min(total, availableSize.Width), height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var columns = Layout(GetWidths(this) ?? [finalSize.Width], finalSize.Width, GetFixed(this));
        foreach (var child in Children)
        {
            var (left, width) = Cell(columns, child);
            child.Arrange(new Rect(left, 0, width, finalSize.Height));
        }

        return finalSize;
    }

    private static (double Left, double Width) Cell((double Left, double Width)[] columns, Control child)
    {
        if (columns.Length == 0)
        {
            return (0, 0);
        }

        var column = Math.Clamp(GetColumn(child), 0, columns.Length - 1);
        var last = Math.Clamp(column + Math.Max(1, GetColumnSpan(child)) - 1, column, columns.Length - 1);
        return (columns[column].Left, columns[last].Left + columns[last].Width - columns[column].Left);
    }
}
