// AdaptiveScroll.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;

namespace EnigmaWin.Sources.Features.Shared.Layout;

/// <summary>
/// Makes a vertical ScrollViewer also scroll horizontally when its content does not fit in the width. Mirrors
/// AdaptiveScrollView in the Apple version.
/// <para>The content gets the width of the viewport, as with <c>HorizontalScrollBarVisibility="Disabled"</c>, so text
/// wraps, WrapPanels wrap and star columns fill the width. When parts of the content need more width (fixed table
/// columns, fixed widths), the content gets the width it needs and a horizontal scroll bar is shown.</para>
/// <para>Usage: <c>layout:AdaptiveScroll.IsEnabled="True"</c> on a ScrollViewer.</para>
/// </summary>
public static class AdaptiveScroll
{
    public static readonly DependencyProperty IsEnabledProperty = DependencyProperty.RegisterAttached(
        "IsEnabled", typeof(bool), typeof(AdaptiveScroll), new PropertyMetadata(false, OnIsEnabledChanged));

    public static bool GetIsEnabled(DependencyObject element) => (bool)element.GetValue(IsEnabledProperty);
    public static void SetIsEnabled(DependencyObject element, bool value) => element.SetValue(IsEnabledProperty, value);

    private static readonly DependencyProperty FitterProperty = DependencyProperty.RegisterAttached(
        "Fitter", typeof(WidthFitter), typeof(AdaptiveScroll), new PropertyMetadata(null));

    // Contents whose width is set by a fitter, so the natural width of a screen can be measured without it.
    private static readonly DependencyProperty AppliedWidthProperty = DependencyProperty.RegisterAttached(
        "AppliedWidth", typeof(bool), typeof(AdaptiveScroll), new PropertyMetadata(false));

    private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ScrollViewer viewer) return;
        if ((bool)e.NewValue)
        {
            viewer.HorizontalScrollBarVisibility = ScrollBarVisibility.Auto;
            if (viewer.GetValue(FitterProperty) is null) viewer.SetValue(FitterProperty, new WidthFitter(viewer));
        }
        else if (viewer.GetValue(FitterProperty) is WidthFitter fitter)
        {
            fitter.Detach();
            viewer.ClearValue(FitterProperty);
        }
    }

    /// <summary>Temporarily removes the widths set by fitters below <paramref name="root"/>, e.g. to measure the
    /// natural width of a screen. The widths are restored when the result is disposed.</summary>
    public static IDisposable SuspendWidths(DependencyObject root)
    {
        var suspended = new List<(FrameworkElement Element, double Limit)>();
        Collect(root, suspended);
        foreach (var (element, _) in suspended) SetLimit(element, double.NaN);
        return new Restorer(suspended);
    }

    private static void Collect(DependencyObject parent, List<(FrameworkElement, double)> found)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is FrameworkElement element && (bool)element.GetValue(AppliedWidthProperty))
                found.Add((element, GetLimit(element)));
            Collect(child, found);
        }
    }

    private sealed class Restorer(List<(FrameworkElement Element, double Limit)> suspended) : IDisposable
    {
        public void Dispose()
        {
            foreach (var (element, limit) in suspended) SetLimit(element, limit);
        }
    }

    // MaxWidth of the content as set in XAML, kept while the fitter changes it.
    private static readonly DependencyProperty OriginalMaxWidthProperty = DependencyProperty.RegisterAttached(
        "OriginalMaxWidth", typeof(double), typeof(AdaptiveScroll), new PropertyMetadata(double.NaN));

    /// <summary>Stretched content gets the limit as its width; content aligned left, right or centered keeps its
    /// own width, up to the limit (and never more than its own MaxWidth).</summary>
    private static void SetLimit(FrameworkElement content, double limit)
    {
        content.SetValue(AppliedWidthProperty, true);
        if (content.HorizontalAlignment == HorizontalAlignment.Stretch)
        {
            if (double.IsNaN(limit)) content.ClearValue(FrameworkElement.WidthProperty);
            else if (Math.Abs(content.Width - limit) >= 1 || double.IsNaN(content.Width)) content.Width = limit;
            return;
        }
        if (double.IsNaN((double)content.GetValue(OriginalMaxWidthProperty)))
            content.SetValue(OriginalMaxWidthProperty, content.MaxWidth);
        var original = (double)content.GetValue(OriginalMaxWidthProperty);
        var maxWidth = double.IsNaN(limit) ? original : Math.Min(original, limit);
        if (Math.Abs(content.MaxWidth - maxWidth) >= 1 || double.IsInfinity(content.MaxWidth) != double.IsInfinity(maxWidth))
            content.MaxWidth = maxWidth;
    }

    /// <summary>The limit set by <see cref="SetLimit"/>, or NaN when none is set.</summary>
    private static double GetLimit(FrameworkElement content)
    {
        if (!(bool)content.GetValue(AppliedWidthProperty)) return double.NaN;
        if (content.HorizontalAlignment == HorizontalAlignment.Stretch) return content.Width;
        var original = (double)content.GetValue(OriginalMaxWidthProperty);
        return double.IsNaN(original) || content.MaxWidth >= original ? double.NaN : content.MaxWidth;
    }

    private sealed class WidthFitter
    {
        /// <summary>Rows of an items control are alike; only the first ones are inspected.</summary>
        private const int InspectedItems = 5;

        private readonly ScrollViewer _viewer;
        // LayoutUpdated holds its handlers weakly; keep the delegate alive as long as the fitter.
        private readonly EventHandler _onLayoutUpdated;
        private bool _scheduled;
        private FrameworkElement? _content;
        private object? _dataContext;
        // Width the content needs because parts of it do not fit; 0 when everything fits in the viewport.
        private double _minimum;

        public WidthFitter(ScrollViewer viewer)
        {
            _viewer = viewer;
            _onLayoutUpdated = OnLayoutUpdated;
            _viewer.LayoutUpdated += _onLayoutUpdated;
        }

        public void Detach() => _viewer.LayoutUpdated -= _onLayoutUpdated;

        // Checked after layout, at background priority, so a burst of layout passes leads to one check.
        private void OnLayoutUpdated(object? sender, EventArgs e)
        {
            if (_scheduled || !_viewer.IsVisible) return;
            _scheduled = true;
            _viewer.Dispatcher.BeginInvoke(Update, DispatcherPriority.Background);
        }

        private void Update()
        {
            _scheduled = false;
            if (_viewer.Content is not FrameworkElement content || !_viewer.IsVisible) return;
            var viewport = _viewer.ViewportWidth;
            if (viewport <= 0 || double.IsInfinity(viewport)) return;

            var available = Math.Max(0, viewport - content.Margin.Left - content.Margin.Right);

            // Another screen or other data: start again from the viewport width. Without a limit the content was laid
            // out at its natural width (as if nothing wraps), so it is inspected after the next layout pass.
            var limit = GetLimit(content);
            if (!ReferenceEquals(content, _content) || !ReferenceEquals(content.DataContext, _dataContext)
                || double.IsNaN(limit))
            {
                _content = content;
                _dataContext = content.DataContext;
                _minimum = 0;
                SetLimit(content, Math.Floor(available));
                return;
            }

            // Parts that stick out beyond the content need more width.
            var required = RequiredWidth(content);
            if (required > content.ActualWidth + 1) _minimum = Math.Max(_minimum, Math.Ceiling(required));

            SetLimit(content, Math.Max(Math.Floor(available), _minimum));
        }

        /// <summary>The right edge of the widest part of the content. Parts that do not fit are arranged at their
        /// own size and cut off, so their right edge shows how much width they need.</summary>
        private static double RequiredWidth(FrameworkElement content)
        {
            double right = 0;
            Inspect(content, content, ref right);
            return right;
        }

        private static void Inspect(FrameworkElement content, DependencyObject parent, ref double right)
        {
            var count = VisualTreeHelper.GetChildrenCount(parent);
            if (parent is Panel { IsItemsHost: true }) count = Math.Min(count, InspectedItems);
            for (var i = 0; i < count; i++)
            {
                if (VisualTreeHelper.GetChild(parent, i) is not FrameworkElement child) continue;
                if (child.Visibility != Visibility.Visible || child.ActualWidth <= 0 || child is Popup) continue;
                try
                {
                    var bounds = child.TransformToAncestor(content)
                        .TransformBounds(new Rect(0, 0, child.ActualWidth, child.ActualHeight));
                    right = Math.Max(right, bounds.Right + child.Margin.Right);
                }
                catch (InvalidOperationException)
                {
                    continue;   // not (yet) connected to the content
                }
                // Nested scroll viewers scroll their own content; drawings place their parts freely.
                if (child is ScrollViewer or Canvas) continue;
                Inspect(content, child, ref right);
            }
        }
    }
}
