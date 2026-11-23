// InputColumn.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace EnigmaWin.Sources.Features.Shared.Layout;

/// <summary>
/// Makes a pane of the main window at least as wide as its widest input row. Mirrors InputColumnWidth in the
/// Apple version.
/// <para>Input rows (date, time, location, ...) are marked with <c>InputColumn.IsInputRow="True"</c>. A pane in a
/// Grid column is marked with <c>InputColumn.FitsInputRows="True"</c>; it uses the widest row as the minimum width
/// of its column. When a screen with wider input is opened, the splitter moves automatically. People can still drag
/// the splitter, down to that minimum. When the screen is closed the minimum is removed, but the splitter stays.</para>
/// <para>A pane that also has <c>InputColumn.MeasuresContent="True"</c> (the input pane) measures the natural width of
/// each screen that is opened in it, up to <see cref="MaxContentWidth"/>, so all information of an input screen is
/// visible when it is opened.</para>
/// </summary>
public static class InputColumn
{
    // ---------------------------------------------------------------- input row

    public static readonly DependencyProperty IsInputRowProperty = DependencyProperty.RegisterAttached(
        "IsInputRow", typeof(bool), typeof(InputColumn), new PropertyMetadata(false, OnIsInputRowChanged));

    public static bool GetIsInputRow(DependencyObject element) => (bool)element.GetValue(IsInputRowProperty);
    public static void SetIsInputRow(DependencyObject element, bool value) => element.SetValue(IsInputRowProperty, value);

    // ---------------------------------------------------------------- pane

    public static readonly DependencyProperty FitsInputRowsProperty = DependencyProperty.RegisterAttached(
        "FitsInputRows", typeof(bool), typeof(InputColumn), new PropertyMetadata(false, OnFitsInputRowsChanged));

    public static bool GetFitsInputRows(DependencyObject element) => (bool)element.GetValue(FitsInputRowsProperty);
    public static void SetFitsInputRows(DependencyObject element, bool value) => element.SetValue(FitsInputRowsProperty, value);

    public static readonly DependencyProperty MeasuresContentProperty = DependencyProperty.RegisterAttached(
        "MeasuresContent", typeof(bool), typeof(InputColumn), new PropertyMetadata(false));

    public static bool GetMeasuresContent(DependencyObject element) => (bool)element.GetValue(MeasuresContentProperty);
    public static void SetMeasuresContent(DependencyObject element, bool value) => element.SetValue(MeasuresContentProperty, value);

    /// <summary>Largest width a pane is widened to for the natural width of its screen (the same as the Apple version).</summary>
    public const double MaxContentWidth = 520;

    // The fitter of a pane, and the fitter a row is registered with.
    private static readonly DependencyProperty FitterProperty = DependencyProperty.RegisterAttached(
        "Fitter", typeof(PaneFitter), typeof(InputColumn), new PropertyMetadata(null));

    private static void OnFitsInputRowsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement pane) return;
        if ((bool)e.NewValue)
        {
            if (pane.GetValue(FitterProperty) is null) pane.SetValue(FitterProperty, new PaneFitter(pane));
        }
        else if (pane.GetValue(FitterProperty) is PaneFitter fitter)
        {
            fitter.Detach();
            pane.ClearValue(FitterProperty);
        }
    }

    private static void OnIsInputRowChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement row) return;
        row.Loaded   -= OnRowLoaded;
        row.Unloaded -= OnRowUnloaded;
        if (!(bool)e.NewValue)
        {
            Unregister(row);
            return;
        }
        row.Loaded   += OnRowLoaded;
        row.Unloaded += OnRowUnloaded;
        if (row.IsLoaded) Register(row);
    }

    private static void OnRowLoaded(object sender, RoutedEventArgs e)   => Register((FrameworkElement)sender);
    private static void OnRowUnloaded(object sender, RoutedEventArgs e) => Unregister((FrameworkElement)sender);

    private static void Register(FrameworkElement row)
    {
        Unregister(row);
        for (DependencyObject? current = VisualTreeHelper.GetParent(row); current is not null;
             current = VisualTreeHelper.GetParent(current))
        {
            if (current.GetValue(FitterProperty) is not PaneFitter fitter) continue;
            fitter.Add(row);
            row.SetValue(FitterProperty, fitter);
            return;
        }
    }

    private static void Unregister(FrameworkElement row)
    {
        if (row.GetValue(FitterProperty) is not PaneFitter fitter) return;
        fitter.Remove(row);
        row.ClearValue(FitterProperty);
    }

    // ---------------------------------------------------------------- fitting

    /// <summary>Space kept to the right of the widest input row: padding of the screen and a vertical scroller.</summary>
    private static double TrailingMargin => 16 + SystemParameters.VerticalScrollBarWidth;

    private sealed class PaneFitter
    {
        private readonly FrameworkElement _pane;
        private readonly HashSet<FrameworkElement> _rows = [];
        private double _appliedMinimum;
        // The screen (view model) whose natural width was measured last, and that width including the pane insets.
        private object? _measuredContent;
        private double _contentWidth;
        // LayoutUpdated holds its handlers weakly; keep the delegate alive as long as the fitter.
        private readonly EventHandler _onLayoutUpdated;

        public PaneFitter(FrameworkElement pane)
        {
            _pane = pane;
            _onLayoutUpdated = OnLayoutUpdated;
            _pane.LayoutUpdated += _onLayoutUpdated;
        }

        public void Detach() => _pane.LayoutUpdated -= _onLayoutUpdated;

        // Rows are loaded after the layout pass that placed them; ask for another pass so they are taken into account.
        public void Add(FrameworkElement row)
        {
            _rows.Add(row);
            _pane.InvalidateMeasure();
        }

        public void Remove(FrameworkElement row)
        {
            _rows.Remove(row);
            _pane.InvalidateMeasure();
        }

        // Runs after every layout pass; changes only take effect when the required width changes, so this settles.
        private void OnLayoutUpdated(object? sender, EventArgs e)
        {
            var measuresContent = GetMeasuresContent(_pane);
            if (!measuresContent && _rows.Count == 0 && _appliedMinimum == 0) return;
            if (VisualTreeHelper.GetParent(_pane) is not Grid grid) return;

            var column = Grid.GetColumn(_pane);
            if (column >= grid.ColumnDefinitions.Count) return;
            if (measuresContent) MeasureContentIfChanged();
            // A pane spanning several columns (no detail pane) has no splitter to move.
            var required = Grid.GetColumnSpan(_pane) > 1 ? 0 : Math.Max(RequiredColumnWidth(), _contentWidth);
            Apply(grid, grid.ColumnDefinitions[column], required);
        }

        /// <summary>Measures the natural width of the screen in the pane, once per opened screen. The screen is
        /// measured without a width limit, and then measured again by the next layout pass with its real width.</summary>
        private void MeasureContentIfChanged()
        {
            var host = FindContentControl(_pane);
            var content = host?.Content;
            if (host is null || content is null)
            {
                _measuredContent = null;
                _contentWidth = 0;
                return;
            }
            if (ReferenceEquals(content, _measuredContent) || !host.IsLoaded) return;

            double natural;
            // Widths set for horizontal scrolling would hide the natural width.
            using (AdaptiveScroll.SuspendWidths(host))
            {
                host.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                natural = host.DesiredSize.Width;
            }
            host.InvalidateMeasure();
            if (natural <= 0) return;   // not built yet; try again after the next layout pass

            _measuredContent = content;
            var leading = _pane.Margin.Left + (_pane is Border b ? b.Padding.Left + b.BorderThickness.Left : 0);
            var trailing = _pane is Border border ? border.Padding.Right + border.BorderThickness.Right : 0;
            _contentWidth = Math.Ceiling(leading + Math.Min(natural, MaxContentWidth) + TrailingMargin + trailing
                                         + _pane.Margin.Right);
        }

        private static ContentControl? FindContentControl(DependencyObject parent)
        {
            for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is ContentControl control) return control;
                if (FindContentControl(child) is { } found) return found;
            }
            return null;
        }

        private double RequiredColumnWidth()
        {
            double rowsRight = 0;
            foreach (var row in _rows)
            {
                if (!row.IsVisible || !row.IsDescendantOf(_pane)) continue;
                var x = row.TransformToAncestor(_pane).Transform(new Point(0, 0)).X;
                rowsRight = Math.Max(rowsRight, Math.Max(x, 0) + NaturalWidth(row) + row.Margin.Right);
            }
            if (rowsRight == 0) return 0;

            var trailing = _pane is Border border
                ? border.Padding.Right + border.BorderThickness.Right
                : 0;
            return Math.Ceiling(_pane.Margin.Left + rowsRight + TrailingMargin + trailing + _pane.Margin.Right);
        }

        /// <summary>The width a row needs to show all its content, also when its column is narrower.</summary>
        private static double NaturalWidth(FrameworkElement row) => row switch
        {
            // A horizontal StackPanel measures its children without a width limit.
            StackPanel { Orientation: Orientation.Horizontal } panel => panel.Children
                .OfType<UIElement>()
                .Where(child => child.Visibility != Visibility.Collapsed)
                .Sum(child => child.DesiredSize.Width),
            // Fixed and auto columns are not shrunk when the grid is too narrow.
            Grid { ColumnDefinitions.Count: > 0 } grid => grid.ColumnDefinitions.Sum(c => c.ActualWidth),
            _ => row.DesiredSize.Width
        };

        /// <summary>Smallest width left for each other pane when a column is widened.</summary>
        private const double MinimumOtherPaneWidth = 120;

        private void Apply(Grid grid, ColumnDefinition column, double required)
        {
            if (grid.ActualWidth <= 0) return;

            // Never ask for more than the star columns together can give, so the layout always settles,
            // also when the window is narrow or an input row is very wide.
            if (required > 0)
            {
                var others = OtherStarColumns(grid, column);
                var available = column.ActualWidth + others.Sum(c => c.ActualWidth) - others.Count * MinimumOtherPaneWidth;
                required = Math.Floor(Math.Min(required, Math.Max(available, column.ActualWidth)));
            }

            if (Math.Abs(column.MinWidth - required) >= 1) column.MinWidth = required;
            _appliedMinimum = required;
            if (required == 0 || column.ActualWidth + 1 >= required) return;
            MoveSplitter(grid, column, required);
        }

        private static List<ColumnDefinition> OtherStarColumns(Grid grid, ColumnDefinition column) =>
            grid.ColumnDefinitions.Where(c => c != column && c.Width.IsStar && c.ActualWidth > 0).ToList();

        /// <summary>Widens the column by taking space from the other star columns. The new widths are stored as star
        /// values, so the splitter stays where it is when the minimum is removed later on.</summary>
        private static void MoveSplitter(Grid grid, ColumnDefinition column, double required)
        {
            if (!column.Width.IsStar) return;
            var others = OtherStarColumns(grid, column);
            var othersWidth = others.Sum(c => c.ActualWidth);
            var extra = required - column.ActualWidth;
            if (othersWidth <= 0 || extra <= 0) return;

            var factor = (othersWidth - extra) / othersWidth;
            if (factor <= 0) return;
            foreach (var other in others)
                other.Width = new GridLength(other.ActualWidth * factor, GridUnitType.Star);
            column.Width = new GridLength(required, GridUnitType.Star);
        }
    }
}
