// SideBySidePanel.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Windows;
using System.Windows.Controls;

namespace EnigmaWin.Sources.Features.Shared.Layout;

/// <summary>
/// Places its children next to each other in columns of equal width, or below each other when a column would become
/// narrower than <see cref="MinItemWidth"/>. The choice depends on the available width only, not on the content.
/// </summary>
public sealed class SideBySidePanel : Panel
{
    public static readonly DependencyProperty MinItemWidthProperty = DependencyProperty.Register(
        nameof(MinItemWidth), typeof(double), typeof(SideBySidePanel),
        new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsMeasure));

    public static readonly DependencyProperty ColumnSpacingProperty = DependencyProperty.Register(
        nameof(ColumnSpacing), typeof(double), typeof(SideBySidePanel),
        new FrameworkPropertyMetadata(16.0, FrameworkPropertyMetadataOptions.AffectsMeasure));

    public static readonly DependencyProperty RowSpacingProperty = DependencyProperty.Register(
        nameof(RowSpacing), typeof(double), typeof(SideBySidePanel),
        new FrameworkPropertyMetadata(20.0, FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>Width that each child needs to be placed next to the others.</summary>
    public double MinItemWidth
    {
        get => (double)GetValue(MinItemWidthProperty);
        set => SetValue(MinItemWidthProperty, value);
    }

    /// <summary>Horizontal space between children that are next to each other.</summary>
    public double ColumnSpacing
    {
        get => (double)GetValue(ColumnSpacingProperty);
        set => SetValue(ColumnSpacingProperty, value);
    }

    /// <summary>Vertical space between children that are below each other.</summary>
    public double RowSpacing
    {
        get => (double)GetValue(RowSpacingProperty);
        set => SetValue(RowSpacingProperty, value);
    }

    private int Count => InternalChildren.Count;

    private bool IsSideBySide(double width) => width >= Count * MinItemWidth + (Count - 1) * ColumnSpacing;

    private double ColumnWidth(double width) => Math.Max(0, (width - (Count - 1) * ColumnSpacing) / Count);

    protected override Size MeasureOverride(Size availableSize)
    {
        if (Count == 0) return new Size();

        var sideBySide = IsSideBySide(availableSize.Width);
        var childWidth = sideBySide ? ColumnWidth(availableSize.Width) : availableSize.Width;
        double widest = 0, highest = 0, total = 0;
        foreach (UIElement child in InternalChildren)
        {
            child.Measure(new Size(childWidth, double.PositiveInfinity));
            widest  = Math.Max(widest, child.DesiredSize.Width);
            highest = Math.Max(highest, child.DesiredSize.Height);
            total  += child.DesiredSize.Height;
        }

        return sideBySide
            ? new Size(widest * Count + (Count - 1) * ColumnSpacing, highest)
            : new Size(widest, total + (Count - 1) * RowSpacing);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (Count == 0) return finalSize;

        var sideBySide  = IsSideBySide(finalSize.Width);
        var columnWidth = ColumnWidth(finalSize.Width);
        double x = 0, y = 0;
        foreach (UIElement child in InternalChildren)
        {
            if (sideBySide)
            {
                child.Arrange(new Rect(x, 0, columnWidth, finalSize.Height));
                x += columnWidth + ColumnSpacing;
            }
            else
            {
                child.Arrange(new Rect(0, y, finalSize.Width, child.DesiredSize.Height));
                y += child.DesiredSize.Height + RowSpacing;
            }
        }
        return finalSize;
    }
}
