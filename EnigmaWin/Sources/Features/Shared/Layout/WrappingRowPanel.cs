// WrappingRowPanel.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Windows;
using System.Windows.Controls;

namespace EnigmaWin.Sources.Features.Shared.Layout;

/// <summary>
/// Lays out two children as columns of a table row: the first gets the remaining width,
/// the second a fixed width (<see cref="SecondWidth"/>). When the available width is smaller than
/// <see cref="FirstMinWidth"/> + <see cref="SecondWidth"/>, the second child moves below the first,
/// so the row breaks instead of being clipped.
/// </summary>
public sealed class WrappingRowPanel : Panel
{
    public static readonly DependencyProperty FirstMinWidthProperty = DependencyProperty.Register(
        nameof(FirstMinWidth), typeof(double), typeof(WrappingRowPanel),
        new FrameworkPropertyMetadata(120.0, FrameworkPropertyMetadataOptions.AffectsMeasure));

    public static readonly DependencyProperty SecondWidthProperty = DependencyProperty.Register(
        nameof(SecondWidth), typeof(double), typeof(WrappingRowPanel),
        new FrameworkPropertyMetadata(110.0, FrameworkPropertyMetadataOptions.AffectsMeasure));

    public double FirstMinWidth
    {
        get => (double)GetValue(FirstMinWidthProperty);
        set => SetValue(FirstMinWidthProperty, value);
    }

    public double SecondWidth
    {
        get => (double)GetValue(SecondWidthProperty);
        set => SetValue(SecondWidthProperty, value);
    }

    private bool SideBySide(double availableWidth) =>
        double.IsInfinity(availableWidth) || availableWidth >= FirstMinWidth + SecondWidth;

    protected override Size MeasureOverride(Size availableSize)
    {
        var first  = InternalChildren.Count > 0 ? InternalChildren[0] : null;
        var second = InternalChildren.Count > 1 ? InternalChildren[1] : null;
        var width  = availableSize.Width;

        if (SideBySide(width))
        {
            var firstWidth = double.IsInfinity(width) ? double.PositiveInfinity : width - SecondWidth;
            first?.Measure(new Size(firstWidth, double.PositiveInfinity));
            second?.Measure(new Size(SecondWidth, double.PositiveInfinity));
            var desiredWidth = double.IsInfinity(width) ? (first?.DesiredSize.Width ?? 0) + SecondWidth : width;
            return new Size(desiredWidth,
                Math.Max(first?.DesiredSize.Height ?? 0, second?.DesiredSize.Height ?? 0));
        }

        first?.Measure(new Size(width, double.PositiveInfinity));
        second?.Measure(new Size(width, double.PositiveInfinity));
        return new Size(width, (first?.DesiredSize.Height ?? 0) + (second?.DesiredSize.Height ?? 0));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var first  = InternalChildren.Count > 0 ? InternalChildren[0] : null;
        var second = InternalChildren.Count > 1 ? InternalChildren[1] : null;
        var width  = finalSize.Width;

        if (SideBySide(width))
        {
            var firstWidth = Math.Max(0, width - SecondWidth);
            first?.Arrange(new Rect(0, 0, firstWidth, finalSize.Height));
            second?.Arrange(new Rect(firstWidth, 0, SecondWidth, finalSize.Height));
        }
        else
        {
            var firstHeight = first?.DesiredSize.Height ?? 0;
            first?.Arrange(new Rect(0, 0, width, firstHeight));
            second?.Arrange(new Rect(0, firstHeight, second.DesiredSize.Width, second.DesiredSize.Height));
        }
        return finalSize;
    }
}
