// InputColumn.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace EnigmaWin.Sources.Features.Shared.Layout;

/// <summary>
/// Gives the panes of the main window (sidebar, input pane, detail pane) a good initial width for the screen that is
/// opened in them, while people can always change that width with the splitters. Mirrors InputColumnWidth in the
/// Apple version.
/// <para>A pane in a Grid column is marked with <c>InputColumn.FitsInputRows="True"</c> and gets a
/// <c>InputColumn.FitKey</c> that changes when another screen is opened in it. Input rows (date, time, location, ...)
/// are marked with <c>InputColumn.IsInputRow="True"</c>; a pane needs at least the width of its widest row. A pane
/// that also has <c>InputColumn.MeasuresContent="True"</c> measures the natural width of the screen it shows, up to
/// <see cref="MaxContentWidth"/>, so all information of an input screen is visible when it is opened.</para>
/// <para>When a screen is opened, its pane is sized to that width; a detail pane with input rows keeps room for those
/// rows. This happens during a short period after opening, while the screen is being built, and stops as soon as
/// people drag a splitter. No minimum is kept: people can always make a pane narrower or wider.</para>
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

    /// <summary>Identifies the screen shown in a pane, e.g. its view model. A new value fits the pane again.</summary>
    public static readonly DependencyProperty FitKeyProperty = DependencyProperty.RegisterAttached(
        "FitKey", typeof(object), typeof(InputColumn), new PropertyMetadata(null, OnFitKeyChanged));

    public static object? GetFitKey(DependencyObject element) => element.GetValue(FitKeyProperty);
    public static void SetFitKey(DependencyObject element, object? value) => element.SetValue(FitKeyProperty, value);

    /// <summary>Largest width a pane is given for the natural width of its screen (the same as the Apple version).</summary>
    public const double MaxContentWidth = 520;

    /// <summary>A natural width below this value does not describe the screen (e.g. a drawing that takes any width).</summary>
    private const double MinMeaningfulWidth = 100;

    /// <summary>Smallest width left for a pane when another pane is sized.</summary>
    private const double MinimumPaneWidth = 120;

    /// <summary>How long after opening a screen its pane follows the width the screen needs, while it is being built.</summary>
    private static readonly TimeSpan FitPeriod = TimeSpan.FromSeconds(1);

    // The fitter of a pane, and the fitter a row is registered with.
    private static readonly DependencyProperty FitterProperty = DependencyProperty.RegisterAttached(
        "Fitter", typeof(PaneFitter), typeof(InputColumn), new PropertyMetadata(null));

    // The coordinator of a Grid that contains fitted panes.
    private static readonly DependencyProperty CoordinatorProperty = DependencyProperty.RegisterAttached(
        "Coordinator", typeof(GridCoordinator), typeof(InputColumn), new PropertyMetadata(null));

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

    private static void OnFitKeyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d.GetValue(FitterProperty) is PaneFitter fitter) fitter.Restart();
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

    // ---------------------------------------------------------------- pane fitter

    /// <summary>Space kept to the right of the widest input row: padding of the screen and a vertical scroller.</summary>
    private static double TrailingMargin => 16 + SystemParameters.VerticalScrollBarWidth;

    /// <summary>Knows the width a pane needs and whether the pane is still being fitted to a newly opened screen.</summary>
    private sealed class PaneFitter
    {
        public FrameworkElement Pane { get; }
        private readonly HashSet<FrameworkElement> _rows = [];
        // Set when a screen is opened; the fitting period starts at the next layout pass.
        private bool _pending = true;
        private DateTime _fitUntil = DateTime.MinValue;
        // Natural width of the screen, including the pane insets; measured once per opened screen.
        private bool _contentMeasured;
        private double _contentWidth;
        // Width of a fixed-width column, kept while the pane is hidden.
        private GridLength? _hiddenWidth;
        private double _hiddenMinWidth;
        // LayoutUpdated holds its handlers weakly; keep the delegate alive as long as the fitter.
        private readonly EventHandler _onLayoutUpdated;

        public PaneFitter(FrameworkElement pane)
        {
            Pane = pane;
            _onLayoutUpdated = OnLayoutUpdated;
            Pane.LayoutUpdated += _onLayoutUpdated;
            Pane.IsVisibleChanged += OnIsVisibleChanged;
        }

        public void Detach()
        {
            Pane.LayoutUpdated -= _onLayoutUpdated;
            Pane.IsVisibleChanged -= OnIsVisibleChanged;
        }

        /// <summary>A new screen is opened in the pane.</summary>
        public void Restart()
        {
            _pending = true;
            _contentMeasured = false;
            _contentWidth = 0;
            Pane.InvalidateMeasure();
        }

        /// <summary>People dragged a splitter: keep the widths they chose.</summary>
        public void StopFitting()
        {
            _pending = false;
            _fitUntil = DateTime.MinValue;
        }

        public bool IsFitting(DateTime now) => now < _fitUntil;

        // Rows are loaded after the layout pass that placed them; ask for another pass so they are taken into account.
        public void Add(FrameworkElement row)
        {
            _rows.Add(row);
            Pane.InvalidateMeasure();
        }

        public void Remove(FrameworkElement row)
        {
            _rows.Remove(row);
            Pane.InvalidateMeasure();
        }

        public Grid? Grid => VisualTreeHelper.GetParent(Pane) as Grid;

        public ColumnDefinition? Column
        {
            get
            {
                if (Grid is not { } grid) return null;
                var index = System.Windows.Controls.Grid.GetColumn(Pane);
                return index < grid.ColumnDefinitions.Count ? grid.ColumnDefinitions[index] : null;
            }
        }

        private void OnLayoutUpdated(object? sender, EventArgs e)
        {
            if (Grid is not { } grid) return;
            if (grid.GetValue(CoordinatorProperty) is not GridCoordinator coordinator)
            {
                coordinator = new GridCoordinator(grid);
                grid.SetValue(CoordinatorProperty, coordinator);
            }
            coordinator.Add(this);
            coordinator.Update();
        }

        /// <summary>Starts the fitting period of a newly opened screen, and measures the screen once.</summary>
        public void Prepare(DateTime now)
        {
            if (_pending)
            {
                _pending = false;
                _fitUntil = now + FitPeriod;
            }
            if (IsFitting(now) && GetMeasuresContent(Pane) && !_contentMeasured) MeasureContent();
        }

        /// <summary>The width the pane needs: its widest input row and, for a measuring pane, its screen.</summary>
        public double RequiredWidth() => Math.Max(RowsWidth(), _contentWidth);

        /// <summary>Measures the natural width of the screen in the pane. The screen is measured without a width limit,
        /// and then measured again by the next layout pass with its real width.</summary>
        private void MeasureContent()
        {
            var host = FindContentControl(Pane);
            if (host?.Content is null || !host.IsLoaded) return;

            double natural;
            // Widths set for horizontal scrolling would hide the natural width.
            using (AdaptiveScroll.SuspendWidths(host))
            {
                host.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                natural = host.DesiredSize.Width;
            }
            host.InvalidateMeasure();
            if (natural <= 0) return;   // not built yet; try again after the next layout pass

            _contentMeasured = true;
            if (natural < MinMeaningfulWidth) return;
            var leading = Pane.Margin.Left + (Pane is Border b ? b.Padding.Left + b.BorderThickness.Left : 0);
            var trailing = Pane is Border border ? border.Padding.Right + border.BorderThickness.Right : 0;
            _contentWidth = Math.Ceiling(leading + Math.Min(natural, MaxContentWidth) + TrailingMargin + trailing
                                         + Pane.Margin.Right);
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

        private double RowsWidth()
        {
            double rowsRight = 0;
            foreach (var row in _rows)
            {
                if (!row.IsVisible || !row.IsDescendantOf(Pane)) continue;
                var x = row.TransformToAncestor(Pane).Transform(new Point(0, 0)).X;
                rowsRight = Math.Max(rowsRight, Math.Max(x, 0) + NaturalWidth(row) + row.Margin.Right);
            }
            if (rowsRight == 0) return 0;

            var trailing = Pane is Border border
                ? border.Padding.Right + border.BorderThickness.Right
                : 0;
            return Math.Ceiling(Pane.Margin.Left + rowsRight + TrailingMargin + trailing + Pane.Margin.Right);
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

        /// <summary>A hidden pane in a fixed-width column (the sidebar) gives up its column; it gets it back when it
        /// is shown again.</summary>
        private void OnIsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (Column is not { } column || column.Width.IsStar) return;
            if (!(bool)e.NewValue)
            {
                if (_hiddenWidth is not null) return;
                _hiddenWidth = column.Width;
                _hiddenMinWidth = column.MinWidth;
                column.MinWidth = 0;
                column.Width = GridLength.Auto;
            }
            else if (_hiddenWidth is { } width)
            {
                column.MinWidth = _hiddenMinWidth;
                column.Width = width;
                _hiddenWidth = null;
            }
        }
    }

    // ---------------------------------------------------------------- grid coordinator

    /// <summary>Sizes the fitted panes of one Grid together, so a pane that is sized does not take the room another
    /// pane needs for its input rows.</summary>
    private sealed class GridCoordinator
    {
        private readonly Grid _grid;
        private readonly List<PaneFitter> _panes = [];

        public GridCoordinator(Grid grid)
        {
            _grid = grid;
            // People dragging a splitter decide the widths from then on, until another screen is opened.
            _grid.AddHandler(Thumb.DragStartedEvent, new DragStartedEventHandler(OnDragStarted), true);
        }

        public void Add(PaneFitter fitter)
        {
            if (!_panes.Contains(fitter)) _panes.Add(fitter);
        }

        private void OnDragStarted(object sender, DragStartedEventArgs e)
        {
            if (e.OriginalSource is not GridSplitter) return;
            foreach (var pane in _panes) pane.StopFitting();
        }

        // Runs after every layout pass; widths are only changed when they differ, so this settles.
        public void Update()
        {
            if (_grid.ActualWidth <= 0) return;
            var now = DateTime.UtcNow;
            var panes = _panes
                .Where(p => p.Pane.IsVisible && ReferenceEquals(p.Grid, _grid) && p.Column is not null
                            && Grid.GetColumnSpan(p.Pane) == 1)
                .ToList();
            foreach (var pane in panes) pane.Prepare(now);

            // A fixed-width column (the sidebar) gets the width of its pane.
            foreach (var pane in panes.Where(p => !p.Column!.Width.IsStar && p.IsFitting(now)))
            {
                var required = pane.RequiredWidth();
                if (required <= 0) continue;
                var target = Math.Floor(Math.Min(required, _grid.ActualWidth / 2));
                var column = pane.Column!;
                if (Math.Abs(column.ActualWidth - target) >= 1) column.Width = new GridLength(target);
            }

            // Two star columns (input pane and detail pane) divide the remaining width.
            var stars = panes.Where(p => p.Column!.Width.IsStar).OrderBy(p => Grid.GetColumn(p.Pane)).ToList();
            if (stars.Count != 2) return;
            var (first, second) = (stars[0], stars[1]);
            var firstFitting = first.IsFitting(now);
            if (!firstFitting && !second.IsFitting(now)) return;

            var firstColumn = first.Column!;
            var secondColumn = second.Column!;
            var total = firstColumn.ActualWidth + secondColumn.ActualWidth;
            if (total < 2 * MinimumPaneWidth) return;

            var width = firstColumn.ActualWidth;
            var firstRequired = first.RequiredWidth();
            if (firstFitting && firstRequired > 0) width = firstRequired;
            // The detail pane keeps room for its input rows.
            var secondRequired = second.RequiredWidth();
            if (secondRequired > 0 && total - width < secondRequired) width = total - secondRequired;
            width = Math.Floor(Math.Clamp(width, MinimumPaneWidth, total - MinimumPaneWidth));
            if (Math.Abs(width - firstColumn.ActualWidth) < 1) return;

            firstColumn.Width = new GridLength(width, GridUnitType.Star);
            secondColumn.Width = new GridLength(total - width, GridUnitType.Star);
        }
    }
}
